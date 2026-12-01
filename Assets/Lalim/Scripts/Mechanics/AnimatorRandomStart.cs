using UnityEngine;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Starts this creature's looping animation at a random point and a slightly different speed, so a
    /// crowd of the same model (the Realm of Maguayan's sirenas, a few stingrays) doesn't move in step.
    /// Put it next to the Animator.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class AnimatorRandomStart : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.5f)] private float _speedVariation = 0.12f;

        private void Start()
        {
            var anim = GetComponent<Animator>();
            if (anim.runtimeAnimatorController == null) return;
            anim.Play(anim.GetCurrentAnimatorStateInfo(0).shortNameHash, 0, Random.value);
            anim.speed = 1f + Random.Range(-_speedVariation, _speedVariation);
        }
    }
}
