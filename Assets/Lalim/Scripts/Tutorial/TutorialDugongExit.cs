using System.Collections;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Mechanics;

namespace Lalim.Tutorial
{
    /// <summary>
    /// The tutorial's dugong leaves after the Tidebond lesson (TUTORIAL_IMPLEMENTATION_PLAN §4, beat
    /// 6): it stops being a companion, turns away from the player and the camera, swims off picking
    /// up speed, and is removed once it is well out of sight. Until then nothing else drives it.
    /// The teleport scene brings it back as the player's companion.
    /// </summary>
    public static class TutorialDugongExit
    {
        private const float SwimSpeed = 7f;
        private const float Acceleration = 4f;
        private const float TurnSpeed = 3f;
        private const float GoneAfter = 30f;      // metres from the player
        private const float GiveUpSeconds = 8f;   // removed by then, seen or not

        /// <summary>Swims <paramref name="dugong"/> away and destroys it; ends when it's gone.</summary>
        public static IEnumerator SwimAway(DugongCompanion dugong)
        {
            if (dugong == null) yield break;
            GameObject go = dugong.gameObject;
            Transform t = go.transform;

            // Its own model faces along a rotation offset; keep that while turning it.
            Quaternion offset = Quaternion.Inverse(Quaternion.LookRotation(Flat(t.forward))) * t.rotation;
            Animator animator = go.GetComponentInChildren<Animator>();
            dugong.enabled = false;   // no more following

            Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            Camera cam = Camera.main;
            Vector3 away = player != null ? Flat(t.position - player.position) : Flat(t.forward);
            if (cam != null) away = Flat(away + Flat(cam.transform.forward));   // into the screen, not past the lens
            away += Vector3.down * 0.15f;                                         // a gentle dive into the murk

            float speed = 0f, elapsed = 0f;
            while (go != null && elapsed < GiveUpSeconds &&
                   (player == null || (t.position - player.position).sqrMagnitude < GoneAfter * GoneAfter))
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                speed = Mathf.MoveTowards(speed, SwimSpeed, Acceleration * dt);
                Quaternion want = Quaternion.LookRotation(Flat(away)) * offset;
                t.rotation = Quaternion.Slerp(t.rotation, want, 1f - Mathf.Exp(-TurnSpeed * dt));
                t.position += away.normalized * speed * dt;
                if (animator != null) animator.speed = Mathf.Clamp(speed / 5f, 0.3f, 2f);
                yield return null;
            }

            if (go != null) Object.Destroy(go);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }
    }
}
