using UnityEngine;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Placeholder character setup for the intro cutscene: picks the animation (a state to play,
    /// and/or a float parameter such as the player's SwimBlend: 0 = float, 1 = swim) and can tint the
    /// model so the placeholder crew read apart (they all use the player model for now).
    /// </summary>
    public class StandInPose : MonoBehaviour
    {
        [SerializeField] private string _state;
        [SerializeField] private string _floatParam;
        [SerializeField] private float _floatValue;
        [Tooltip("A bool parameter to switch on (e.g. Sirena's \"Swimming\"), if the animator has it.")]
        [SerializeField] private string _boolParam;
        [SerializeField] private float _speed = 1f;
        [SerializeField] private bool _tint;
        [SerializeField] private Color _tintColor = Color.white;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        // Applied on enable and again on Start: a child Animator may not be ready yet in OnEnable.
        private void OnEnable() => Apply();
        private void Start() => Apply();

        private void Apply()
        {
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                anim.speed = _speed;
                if (!string.IsNullOrEmpty(_floatParam)) anim.SetFloat(_floatParam, _floatValue);
                if (!string.IsNullOrEmpty(_boolParam))
                    foreach (AnimatorControllerParameter p in anim.parameters)
                        if (p.name == _boolParam && p.type == AnimatorControllerParameterType.Bool) anim.SetBool(_boolParam, true);
                if (!string.IsNullOrEmpty(_state)) anim.Play(_state, 0, Random.value);
            }
            if (_tint)
            {
                var block = new MaterialPropertyBlock();
                foreach (Renderer r in GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, _tintColor);
                    block.SetColor(ColorId, _tintColor);
                    r.SetPropertyBlock(block);
                }
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(string state, string floatParam, float floatValue, bool tint, Color tintColor, float speed = 1f, string boolParam = null)
        {
            _state = state; _floatParam = floatParam; _floatValue = floatValue; _boolParam = boolParam;
            _tint = tint; _tintColor = tintColor; _speed = speed;
        }
#endif
    }
}
