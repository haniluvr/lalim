using System;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// One of the Tubod's six glyph tiles (Light the Tubod, Level 3 Zone 1). It starts lost in the cavern,
    /// lying on the floor, half in the silt, wedged in junk or in bad water, glowing faintly. The diver
    /// picks it up (interact) and carries it to the standing stone with the same glyph; a heavy one only
    /// moves while she rides the dugong (Tidebond): until then its prompt is "Use Tidebond" (which calls the
    /// dugong), and the dugong circles it. Once the circle is lit, every tile rises back to its
    /// place floating round the crystal (its pose in the model).
    /// The step decides what a pick-up does; this moves and shows the tile.
    /// </summary>
    public class TubodTile : MonoBehaviour, IInteractable, IInteractionAnchor
    {
        public enum State { Lost, Carried, Set, Home }

        [SerializeField] private int _glyph;                // 0 KA … 5 KO
        [SerializeField] private bool _heavy;
        [Tooltip("Scale while lost on the floor or carried (the model's tiles are big).")]
        [SerializeField, Min(0.05f)] private float _smallScale = 0.35f;

        /// <summary>Set by the step: the diver wants to pick this up.</summary>
        public Func<TubodTile, bool> PickRequested;
        public Func<bool> Riding;
        public Func<bool> HandsFree;
        /// <summary>Set by the step: calls the dugong (Tidebond) for a heavy tile; true while it's on its way.</summary>
        public Action CallDugong;
        public Func<bool> DugongComing;

        public int Glyph => _glyph;
        public bool Heavy => _heavy;
        public State Current { get; private set; } = State.Home;

        private Vector3 _homePos, _lostPos;
        private Quaternion _homeRot, _lostRot;
        private Vector3 _homeScale;
        private Transform _homeParent;
        private bool _homeKnown;
        private Vector3 _flyFrom; private Quaternion _flyFromRot; private Vector3 _flyFromScale;
        private Vector3 _flyTo; private Quaternion _flyToRot; private Vector3 _flyToScale;
        private float _flyT = -1f, _flySeconds = 1f;
        private Collider _pick;
        private Hover _hover;

        public Vector3 PromptAnchor => transform.position + Vector3.up * 0.8f;

        private void Awake() => RememberHome();

        private void RememberHome()
        {
            if (_homeKnown) return;
            _homeKnown = true;
            _homeParent = transform.parent;
            _homePos = transform.localPosition;
            _homeRot = transform.localRotation;
            _homeScale = transform.localScale;
            _pick = GetComponent<Collider>();
            _hover = GetComponent<Hover>();
        }

        public void Configure(int glyph, bool heavy, Vector3 lostPos, Quaternion lostRot)
        {
            RememberHome();
            _glyph = glyph; _heavy = heavy; _lostPos = lostPos; _lostRot = lostRot;
        }

        public string GetInteractionPrompt()
        {
            if (Current != State.Lost || PickRequested == null) return null;
            if (HandsFree != null && !HandsFree()) return null;
            // Too heavy for her alone: "Use Tidebond" (the dugong circles it too, the step sends it); once she
            // rides the dugong it turns to "Pick up". Nothing while the dugong is still swimming over.
            if (_heavy && (Riding == null || !Riding()))
                return DugongComing != null && DugongComing() ? null : "Use Tidebond";
            return "Pick up";
        }

        public void Interact()
        {
            if (Current != State.Lost) return;
            if (_heavy && (Riding == null || !Riding())) { CallDugong?.Invoke(); return; }
            PickRequested?.Invoke(this);
        }

        // ───────────────────────── States ─────────────────────────

        /// <summary>Lost in the cavern (game start or a restart).</summary>
        public void Lose()
        {
            RememberHome();
            _flyT = -1f;
            Current = State.Lost;
            if (_hover != null) _hover.enabled = false;
            transform.SetParent(_homeParent, true);
            transform.SetPositionAndRotation(_lostPos, _lostRot);
            SetWorldScale(_smallScale);
            if (_pick != null) _pick.enabled = true;
        }

        public void Carry(Transform holder)
        {
            Current = State.Carried;
            if (_pick != null) _pick.enabled = false;
            transform.SetParent(holder, true);
            FlyLocalTo(new Vector3(0f, 0.9f, -0.9f), Quaternion.Euler(-20f, 0f, 0f), _smallScale, 0.35f);
        }

        /// <summary>Set at the foot of its standing stone, leaning on it.</summary>
        public void SetAt(Vector3 pos, Quaternion rot, float scale)
        {
            Current = State.Set;
            if (_pick != null) _pick.enabled = false;
            transform.SetParent(_homeParent, true);
            FlyWorldTo(pos, rot, scale, 0.6f);
        }

        /// <summary>Back afloat round the crystal (the circle is lit).</summary>
        public void GoHome(float seconds)
        {
            RememberHome();
            Current = State.Home;
            if (_pick != null) _pick.enabled = false;
            transform.SetParent(_homeParent, true);
            Vector3 pos = _homeParent != null ? _homeParent.TransformPoint(_homePos) : _homePos;
            Quaternion rot = _homeParent != null ? _homeParent.rotation * _homeRot : _homeRot;
            float s = _homeParent != null ? _homeScale.x * _homeParent.lossyScale.x : _homeScale.x;
            if (seconds <= 0f) { transform.localPosition = _homePos; transform.localRotation = _homeRot; transform.localScale = _homeScale; Settle(); return; }
            FlyWorldTo(pos, rot, s, seconds);
        }

        private void Settle()
        {
            if (Current == State.Home)
            {
                transform.localPosition = _homePos; transform.localRotation = _homeRot; transform.localScale = _homeScale;
                if (_hover != null) _hover.enabled = true;
            }
        }

        private void SetWorldScale(float world)
        {
            float p = transform.parent != null ? Mathf.Max(0.0001f, transform.parent.lossyScale.x) : 1f;
            transform.localScale = Vector3.one * (world / p) * WorldSizeFactor();
        }

        // The tile's world size on screen: <see cref="_smallScale"/> of its size afloat.
        private float WorldSizeFactor()
        {
            float p = _homeParent != null ? _homeParent.lossyScale.x : 1f;
            return _homeScale.x * p;
        }

        private void FlyLocalTo(Vector3 localPos, Quaternion localRot, float worldScale, float seconds)
        {
            _flyFrom = transform.localPosition; _flyFromRot = transform.localRotation; _flyFromScale = transform.localScale;
            _flyTo = localPos; _flyToRot = localRot;
            float p = transform.parent != null ? Mathf.Max(0.0001f, transform.parent.lossyScale.x) : 1f;
            _flyToScale = Vector3.one * worldScale * WorldSizeFactor() / p;
            _flySeconds = seconds; _flyT = 0f; _local = true;
        }

        private void FlyWorldTo(Vector3 pos, Quaternion rot, float worldScale, float seconds)
        {
            _flyFrom = transform.position; _flyFromRot = transform.rotation; _flyFromScale = transform.localScale;
            _flyTo = pos; _flyToRot = rot;
            float p = transform.parent != null ? Mathf.Max(0.0001f, transform.parent.lossyScale.x) : 1f;
            _flyToScale = Current == State.Home ? _homeScale : Vector3.one * worldScale * WorldSizeFactor() / p;
            _flySeconds = seconds; _flyT = 0f; _local = false;
        }

        private bool _local;

        private void Update()
        {
            if (_flyT < 0f) { if (Current == State.Lost) Glimmer(); return; }
            _flyT += Time.deltaTime / Mathf.Max(0.01f, _flySeconds);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_flyT));
            // An arc on the way (a little lift in the middle).
            Vector3 lift = Vector3.up * Mathf.Sin(k * Mathf.PI) * (_local ? 0.3f : 2f);
            if (_local)
            {
                transform.localPosition = Vector3.Lerp(_flyFrom, _flyTo, k) + lift;
                transform.localRotation = Quaternion.Slerp(_flyFromRot, _flyToRot, k);
            }
            else
            {
                transform.position = Vector3.Lerp(_flyFrom, _flyTo, k) + lift;
                transform.rotation = Quaternion.Slerp(_flyFromRot, _flyToRot, k);
            }
            transform.localScale = Vector3.Lerp(_flyFromScale, _flyToScale, k);
            if (_flyT >= 1f) { _flyT = -1f; Settle(); }
        }

        private void Glimmer()
        {
            // A slow breathing tilt, so a lost tile catches the eye.
            transform.rotation = _lostRot * Quaternion.Euler(Mathf.Sin(Time.time * 0.9f + _glyph) * 4f, 0f, 0f);
        }

        public float SmallScale => _smallScale;
        public bool Flying => _flyT >= 0f;

#if UNITY_EDITOR
        public void EditorSetup(int glyph, float smallScale) { _glyph = glyph; _smallScale = smallScale; }
#endif
    }
}
