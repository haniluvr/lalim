using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Hides a set of renderers while the intro Timeline is inside a time range (the tug's deckhouse and hull pieces
    /// that would cut through the cabin set during the cabin shots: the cabin is bigger than the deckhouse, a film
    /// set's cheat). Reads the director's time, so it holds with the cutscene.
    /// </summary>
    public class CutsceneHide : MonoBehaviour
    {
        [SerializeField] private PlayableDirector _director;
        [SerializeField] private Renderer[] _renderers = new Renderer[0];
        [SerializeField] private Vector2 _range;

        private bool? _hidden;

        private void Update()
        {
            if (_director == null) return;
            float t = (float)_director.time;
            bool hide = t >= _range.x && t < _range.y;
            if (_hidden == hide) return;
            _hidden = hide;
            foreach (Renderer r in _renderers) if (r != null) r.enabled = !hide;
        }

        // The cabin set that carries this is switched off by its activation track when the cabin shots end: put the
        // hidden pieces back then, or they would stay hidden for the rest of the cutscene.
        private void OnDisable()
        {
            if (_hidden == true) foreach (Renderer r in _renderers) if (r != null) r.enabled = true;
            _hidden = null;
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, Renderer[] renderers, Vector2 range)
        {
            _director = director;
            _renderers = renderers;
            _range = range;
        }
#endif
    }
}
