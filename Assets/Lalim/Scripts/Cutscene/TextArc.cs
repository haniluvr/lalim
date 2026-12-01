using TMPro;
using UnityEngine;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Bends a TextMeshPro line into a gentle arch: each glyph sits on a circle of <see cref="_radius"/> (canvas units),
    /// turned to follow it, the middle highest. Used for the intro's LALIM title card (about half the main menu's curve).
    /// Runs in edit mode too, so the arch shows in the scene; it only moves vertices, nothing is saved.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(TMP_Text))]
    public class TextArc : MonoBehaviour
    {
        [Tooltip("Radius of the arch, in canvas units: smaller = more curved.")]
        [SerializeField, Min(50f)] private float _radius = 1800f;

        private TMP_Text _text;

        private void OnEnable() { _text = GetComponent<TMP_Text>(); }

        private void LateUpdate()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
            if (_text == null || !_text.isActiveAndEnabled) return;
            _text.ForceMeshUpdate();
            TMP_TextInfo info = _text.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                Vector3[] verts = info.meshInfo[ch.materialReferenceIndex].vertices;
                int vi = ch.vertexIndex;
                var pivot = new Vector3((verts[vi].x + verts[vi + 2].x) * 0.5f, ch.baseLine, 0f);
                float angle = pivot.x / _radius;                                  // radians along the arch
                float drop = _radius * (1f - Mathf.Cos(angle));                   // the ends sit lower
                Matrix4x4 m = Matrix4x4.TRS(new Vector3(0f, -drop, 0f), Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg), Vector3.one);
                for (int j = 0; j < 4; j++) verts[vi + j] = m.MultiplyPoint3x4(verts[vi + j] - pivot) + pivot;
            }
            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

#if UNITY_EDITOR
        public void EditorSetup(float radius) => _radius = radius;
#endif
    }
}
