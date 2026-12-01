using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Core;
using Lalim.Mechanics;
using Lalim.Mechanics.Quest;
using Lalim.UI;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// The bowl's edge (Level 3, Zone 2, 2026-12-01). The first time the diver comes within reach of Hinatuan's bowl,
    /// before she has talked to Tambanokano, she stops at the rim and watches (<see cref="Level3DialogueScripts.TambanokanoArrival"/>):
    /// Lola opens the place; he lies at rest by the Oracle; an aftershock rings a gong lying on the cave floor and he
    /// gets up and walks over to look; she sees the gong, the others scattered further off, and the six empty hooks on
    /// the Oracle's columns; he gives up and lies down again; she decides to go and ask him. Once per save.
    ///
    /// Shots (CinemaShots, one per line through <see cref="Level3DialogueScripts.ArrivalShot"/>, each held at least
    /// <see cref="_shotHold"/> s). The water only shows about 40 m (Mindanao's fog), and his rest is 90 m from the rim,
    /// so every camera stands within ~40 m of what it films rather than at her eye: a 24 mm drift over her shoulder as
    /// the rim falls away into the murk; a 20 mm wide of the Oracle's ring from just outside it, drifting in; a 32 mm
    /// three-quarter on him from the bowl floor, the camera turning to keep him as he moves; a 28 mm side-on as he
    /// walks to the sound; a low 50 mm push-in on the gong that rang; a 32 mm look up an empty chain; a 40 mm on her
    /// at the rim with the bowl beyond.
    ///
    /// Also a talk prelude: if he is still walking back when she taps Talk, he is set at his rest first, so the
    /// conversation's framing finds him where it expects.
    /// </summary>
    public class HinatuanArrival : MonoBehaviour, ITalkPrelude
    {
        public const string SeenFlag = "mindanao_z2_bowl_arrival";

        [SerializeField] private StatueDialogueRouter _statue;
        [SerializeField] private TambanokanoWalker _walker;
        [SerializeField] private List<SunkenGong> _gongs = new List<SunkenGong>();
        [SerializeField] private List<GongChain> _chains = new List<GongChain>();
        [SerializeField] private Vector3 _oracleCentre = new Vector3(1700f, -80f, 400.5f);
        [Tooltip("The scene plays the first time she comes this close to the Oracle (across the floor): about the bowl's rim.")]
        [SerializeField, Min(10f)] private float _triggerRadius = 185f;

        [Header("Shots")]
        [SerializeField, Min(0.5f)] private float _shotHold = 4f;
        [SerializeField, Range(14f, 135f)] private float _bowlLens = 24f;
        [SerializeField, Range(14f, 135f)] private float _columnsLens = 20f;
        [Tooltip("No camera stands further than this from what it films (the water shows about 40 m).")]
        [SerializeField, Min(5f)] private float _murkReach = 36f;
        [SerializeField, Range(14f, 135f)] private float _himLens = 32f;
        [SerializeField, Range(14f, 135f)] private float _turnLens = 28f;
        [SerializeField, Range(14f, 135f)] private float _gongLens = 50f;
        [SerializeField, Range(14f, 135f)] private float _chainsLens = 32f;
        [SerializeField, Range(14f, 135f)] private float _herLens = 40f;

        [Header("Him")]
        [Tooltip("He walks toward the gong this long at most, then stands looking from there.")]
        [SerializeField, Min(1f)] private float _walkSeconds = 7f;
        [Tooltip("...and looks until the line where he goes back to his rest (this long at most).")]
        [SerializeField, Min(0f)] private float _lookSeconds = 90f;

        private bool _running, _done;
        private CinemaShots _shots;
        private SunkenGong _rang;
        private Bounds _diverBody;
        private Vector3 _rim;            // where she stopped, looking in
        private List<DialogueLine> _lines;

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        private void Update()
        {
            if (_running || _done) return;
            SaveData save = Save;
            if (save != null && save.tutorialFlags.Contains(SeenFlag)) { _done = true; return; }
            if (_statue == null) return;
            if (_statue.QuestDone) { _done = true; return; }
            if (!_statue.HasPendingQuest) return;                     // Zone 2 isn't the current zone yet
            PlayerController pc = PlayerController.Instance;
            if (pc == null || DialogueManager.Instance == null || DialogueManager.Instance.IsOpen) return;
            if (Flat(pc.transform.position - _oracleCentre).magnitude > _triggerRadius) return;
            StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            _running = true;
            PlayerController pc = PlayerController.Instance;
            _rim = pc.transform.position;
            _diverBody = CinemaShots.Relative(pc.transform);
            CinemaShots.TurnPlayer(Quaternion.LookRotation(Flat(_oracleCentre - _rim).normalized));
            _rang = GongToRing(_rim);
            _lines = Level3DialogueScripts.TambanokanoArrival();
            _shots ??= new CinemaShots(transform);

            DialogueManager dm = DialogueManager.Instance;
            var director = new LineDirector(this, _shots, Level3DialogueScripts.ArrivalShot, PlayShot) { MinHold = _shotHold };
            director.Begin(dm);
            dm.LineStarted += OnLine;
            bool over = false;
            dm.StartDialogue(_lines, () => over = true);
            while (!over) yield return null;
            dm.LineStarted -= OnLine;
            director.End();

            SaveData save = Save;
            if (save != null && !save.tutorialFlags.Contains(SeenFlag)) save.tutorialFlags.Add(SeenFlag);
            SaveManager.Instance?.AutoSave();
            _running = false;
            _done = true;
        }

        /// <summary>The story's beats on their lines: the aftershock rings the gong; he gives up and goes back.</summary>
        private void OnLine(int index)
        {
            if (index == Level3DialogueScripts.ArrivalQuakeLine)
            {
                CameraController.Instance?.Shake(0.3f, 1.4f);
                if (_rang != null)
                {
                    _rang.Ring(1f, false);
                    _walker?.Summon(_rang.transform.position, _lookSeconds, true, _walkSeconds);
                }
            }
            else if (index == Level3DialogueScripts.ArrivalSettleLine && _walker != null
                     && _walker.Current != TambanokanoWalker.Mode.Home && _walker.Current != TambanokanoWalker.Mode.GoingHome)
            {
                _walker.GoHome();
            }
        }

        /// <summary>The lying gong nearest her (not one shut in a clam): the one the aftershock rings and she looks at.</summary>
        private SunkenGong GongToRing(Vector3 from)
        {
            SunkenGong best = null;
            float bestD = float.MaxValue;
            var inClams = new HashSet<SunkenGong>();
            foreach (GiantClam c in FindObjectsByType<GiantClam>(FindObjectsSortMode.None)) if (c.Gong != null) inClams.Add(c.Gong);
            foreach (SunkenGong g in _gongs)
            {
                if (g == null || g.Current != SunkenGong.State.Lying || inClams.Contains(g)) continue;
                float d = (g.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = g; }
            }
            return best;
        }

        // ───────────────────────── Shots ─────────────────────────

        private IEnumerator PlayShot(string kind)
        {
            PlayerController pc = PlayerController.Instance;
            Vector3 diver = pc != null ? pc.transform.position + _diverBody.center : _rim;
            Vector3 ahead = Flat(_oracleCentre - diver).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            switch (kind)
            {
                case "bowl":
                {
                    // Behind and above her right shoulder, down over the rim into the murk, drifting forward.
                    Vector3 from = CinemaShots.Clear(diver, diver - ahead * 5f + side * 1.4f + Vector3.up * 2.6f);
                    Vector3 look = diver + ahead * 40f + Vector3.down * 16f;
                    yield return _shots.Move(from, from + ahead * 2.5f, look, look, _bowlLens, 10f);
                    yield break;
                }
                case "columns":
                {
                    // The ring from just outside it on her side, a little above its floor, drifting in.
                    Vector3 toHer = Flat(diver - _oracleCentre);
                    Vector3 dir = Quaternion.Euler(0f, 20f, 0f) * (toHer.sqrMagnitude > 0.01f ? toHer.normalized : -ahead);
                    Vector3 look = _oracleCentre + Vector3.up * 14f;
                    Vector3 from = CinemaShots.Clear(look, _oracleCentre + dir * (_murkReach + 4f) + Vector3.up * 10f);
                    yield return _shots.Move(from, Vector3.Lerp(from, look, 0.1f), look, look, _columnsLens, 10f);
                    yield break;
                }
                case "him":
                case "turn":
                {
                    if (_walker == null) yield break;
                    Vector3 him = HisMiddle();
                    // From her side of him, three-quarter (or side-on to his walk to the sound), low, looking up a little.
                    Vector3 toHer = Flat(diver - him).normalized;
                    Vector3 dir;
                    float dist, mm;
                    if (kind == "turn" && _rang != null)
                    {
                        Vector3 walk = Flat(_rang.transform.position - him).normalized;
                        dir = Vector3.Cross(Vector3.up, walk);
                        if (Vector3.Dot(dir, toHer) < 0f) dir = -dir;
                        dir = (dir - walk * 0.35f).normalized;            // a little ahead of him, so he walks into frame
                        dist = Mathf.Min(_walker.Width * 1.0f, _murkReach - 9f); mm = _turnLens;
                    }
                    else
                    {
                        dir = Quaternion.Euler(0f, 28f, 0f) * toHer;
                        dist = Mathf.Min(_walker.Width * 1.3f, _murkReach - 2f); mm = _himLens;
                    }
                    // Of a few angles round that one, the one with the fewest rocks and corals between (they have no colliders).
                    Vector3 cam = default;
                    int fewest = int.MaxValue;
                    foreach (float turn in new[] { 0f, 25f, -25f, 50f, -50f })
                    {
                        Vector3 way = Quaternion.Euler(0f, turn, 0f) * dir;
                        // The rock check starts outside his body: from his middle it hit his own colliders (TamCollider).
                        Vector3 c = CinemaShots.Clear(him + way * (_walker.Width * 0.6f), him + way * dist + Vector3.up * (_walker.Width * 0.12f));
                        int blockers = CinemaShots.Blockers(c, him, mm, _walker.transform, pc != null ? pc.transform : null);
                        if (blockers < fewest) { fewest = blockers; cam = c; }
                        if (blockers == 0) break;
                    }
                    Vector3 lift = Vector3.down * (_walker.Width * 0.12f);   // aimed under him, so he sits above the dialogue box
                    _shots.Cut(cam, him + lift, mm);
                    // Locked off: the camera only turns to keep him in frame as he gets up and walks.
                    while (true)
                    {
                        Vector3 now = HisMiddle() + lift;
                        Quaternion want = Quaternion.LookRotation(now - _shots.Rig.position, Vector3.up);
                        _shots.Rig.rotation = Quaternion.Slerp(_shots.Rig.rotation, want, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
                        yield return null;
                    }
                }
                case "gong":
                {
                    if (_rang == null) yield break;
                    Vector3 g = _rang.transform.position;
                    Vector3 toHer = Flat(diver - g);
                    Vector3 dir = Quaternion.Euler(0f, -30f, 0f) * (toHer.sqrMagnitude > 0.01f ? toHer.normalized : -ahead);
                    // Far enough back to hold the whole gong, aimed under it so it sits above the dialogue box.
                    Vector3 from = CinemaShots.Clear(g, g + dir * 4.8f + Vector3.up * 1.6f);
                    Vector3 to = Vector3.Lerp(from, g + Vector3.up * 0.4f, 0.2f);
                    Vector3 aim = g + Vector3.down * 0.55f;
                    yield return _shots.Move(from, to, aim, aim, _gongLens, 7f);
                    yield break;
                }
                case "chains":
                {
                    // From inside the ring of columns on her side, low, looking up at the nearest empty hook.
                    Vector3 hook = NearestHook(diver);
                    Vector3 out_ = Flat(hook - _oracleCentre);
                    out_ = out_.sqrMagnitude > 0.01f ? out_.normalized : -ahead;
                    // Below and outside the hook, looking up the empty chain to the beam it hangs from.
                    Vector3 look = hook + Vector3.up * 2.5f;
                    Vector3 from = CinemaShots.Clear(look, hook + out_ * 10f + Quaternion.Euler(0f, 90f, 0f) * out_ * 3f + Vector3.down * 4f);
                    yield return _shots.Move(from, Vector3.Lerp(from, look, 0.12f), look, look, _chainsLens, 8f);
                    yield break;
                }
                case "her":
                {
                    // Beside her (away from the dugong), a little ahead, looking back across her at the bowl: she is
                    // left of frame, the bowl falling away on the right.
                    Vector3 cam = CinemaShots.Clear(diver, diver + side * 4f + ahead * 2f + Vector3.up * 0.5f);
                    Vector3 look = diver + ahead * 1.2f + Vector3.up * 0.1f;
                    _shots.Cut(cam, look, _herLens);
                    yield break;
                }
            }
        }

        private Vector3 HisMiddle() => _walker.transform.position + Vector3.up * (_walker.Width * 0.35f);

        private Vector3 NearestHook(Vector3 from)
        {
            Vector3 best = _oracleCentre + Vector3.up * 30f;
            float bestD = float.MaxValue;
            foreach (GongChain c in _chains)
            {
                if (c == null || c.Hook == null) continue;
                float d = Flat(c.Hook.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c.Hook.position; }
            }
            return best;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // ───────────────────────── Talk prelude ─────────────────────────

        public bool PlayBeforeTalk => _walker != null && _statue != null && _statue.HasPendingQuest
                                      && _walker.Current != TambanokanoWalker.Mode.Home;

        public IEnumerator Prelude(Transform talkPoint)
        {
            _walker.PlaceHome();
            yield return null;
        }

        public bool TryGetTalkFocus(out Vector3 focus)
        {
            focus = default;
            return false;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Play-test: forget the scene was seen, so it plays again at the rim.</summary>
        public void DebugReset()
        {
            Save?.tutorialFlags.Remove(SeenFlag);
            _done = false;
        }
#endif

#if UNITY_EDITOR
        public void EditorSetup(StatueDialogueRouter statue, TambanokanoWalker walker, List<SunkenGong> gongs, List<GongChain> chains, Vector3 oracleCentre)
        {
            _statue = statue;
            _walker = walker;
            _gongs = gongs;
            _chains = chains;
            _oracleCentre = oracleCentre;
        }
#endif
    }
}
