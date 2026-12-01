using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Switches a cutscene character's animation at moments on the director's clock (walk in, open the door, walk out):
    /// crossfades into each cue's state as time passes it, and after a jump (a scrub, a skipped hold) starts the state
    /// where it would be by now, so it stays in step with the keyframed movement. While the Timeline waits on a line,
    /// a moving cue (walking, running) eases to its hold state, so nobody walks on the spot.
    /// </summary>
    public class CutsceneAnimCues : MonoBehaviour
    {
        [Serializable]
        public class Cue
        {
            public float time;
            public string state;
            [Tooltip("Animation speed for this cue (e.g. a walk matched to how fast the keyframes move her).")]
            public float speed = 1f;
            public float fade = 0.25f;
            [Tooltip("State to ease into while the Timeline is held during this cue; empty = keep playing.")]
            public string holdState;
        }

        [SerializeField] private PlayableDirector _director;
        [SerializeField] private List<Cue> _cues = new List<Cue>();

        private Animator _animator;
        private int _current = -1;
        private double _lastTime = double.NaN;
        private float _stalledFor;
        private bool _holding;

        private void OnEnable()
        {
            _current = -1;        // re-enabled by an activation track: the animator restarted, so start the cue afresh
            _lastTime = double.NaN;
            _holding = false;
            _stalledFor = 0f;
        }

        private void Update()
        {
            if (_director == null || _cues.Count == 0) return;
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            if (_animator == null || !_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null) return;

            double t = _director.time;
            int idx = 0;
            for (int i = 0; i < _cues.Count; i++) if (_cues[i].time <= t) idx = i;
            Cue cue = _cues[idx];
            bool jumped = double.IsNaN(_lastTime) || Math.Abs(t - _lastTime) > 0.5;
            _stalledFor = !double.IsNaN(_lastTime) && Math.Abs(t - _lastTime) < 1e-5 ? _stalledFor + Time.deltaTime : 0f;
            _lastTime = t;

            if (idx != _current)
            {
                _current = idx;
                _holding = false;
                _animator.speed = cue.speed;
                if (jumped)
                {
                    float into = Mathf.Max(0f, (float)(t - cue.time)) * cue.speed;
                    _animator.Play(cue.state, 0, 0f);
                    _animator.Update(0f);
                    float len = Mathf.Max(0.01f, _animator.GetCurrentAnimatorStateInfo(0).length);
                    bool loops = _animator.GetCurrentAnimatorStateInfo(0).loop;
                    float norm = loops ? Mathf.Repeat(into / len, 1f) : Mathf.Clamp01(into / len);
                    _animator.Play(cue.state, 0, norm);
                }
                else _animator.CrossFadeInFixedTime(cue.state, cue.fade);
                return;
            }

            // held on a line: stop walking on the spot
            if (!string.IsNullOrEmpty(cue.holdState))
            {
                if (!_holding && _stalledFor > 0.2f) { _holding = true; _animator.speed = 1f; _animator.CrossFadeInFixedTime(cue.holdState, 0.3f); }
                else if (_holding && _stalledFor == 0f) { _holding = false; _animator.speed = cue.speed; _animator.CrossFadeInFixedTime(cue.state, 0.2f); }
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, List<Cue> cues)
        {
            _director = director;
            _cues = cues;
            _cues.Sort((a, b) => a.time.CompareTo(b.time));
        }
#endif
    }
}
