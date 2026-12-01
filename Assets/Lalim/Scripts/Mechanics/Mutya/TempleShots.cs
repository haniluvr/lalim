using System.Collections;
using UnityEngine;

namespace Lalim.Mechanics.Mutya
{
    /// <summary>
    /// Shots of Maguayan's temple (with <see cref="CinemaShots"/>), for the temple talk
    /// (<see cref="MaguayanArrival"/>) and the offerings (<see cref="OfferingPedestal"/>):
    ///  - <see cref="Heart"/>: the Heart of the Sea over its pedestal, from inside the temple on the door's side
    ///    (past the vortex bowl), a little below it and looking up, pushing slowly in.
    ///  - <see cref="Backdrop"/>: what a two-shot in the temple has behind it (the Heart).
    /// </summary>
    public static class TempleShots
    {
        /// <summary>The Heart of the Sea's middle, or null when the scene has none.</summary>
        public static Vector3? Backdrop => HeartOfTheSea.Instance != null ? CinemaShots.Body(HeartOfTheSea.Instance.transform).center : (Vector3?)null;

        /// <summary>
        /// The Heart, framed with room round it (its crystals), from the door's side turned <paramref name="yaw"/>
        /// degrees, through a <paramref name="mm"/> lens, pushing in over <paramref name="seconds"/>. Null without a Heart.
        /// </summary>
        public static IEnumerator Heart(CinemaShots shots, float mm, float yaw, float seconds)
        {
            HeartOfTheSea heart = HeartOfTheSea.Instance;
            if (heart == null || shots == null) yield break;
            Bounds box = CinemaShots.Body(heart.transform);
            // the camera stands on the door's side: the vortex bowl is between the door and the Heart
            MaguayanPortal portal = Object.FindFirstObjectByType<MaguayanPortal>();
            Vector3 from = portal != null ? portal.transform.position : box.center + heart.transform.forward * 6f;
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * CinemaShots.Flat(box.center - from);
            float size = Mathf.Max(box.size.x, box.size.z);
            // close and wide (between it and anyone talking in front of it), low, looking up; the Heart high in
            // the frame, clear of the dialogue box
            CinemaShots.Frame(box.center, size, box.size.y, dir, mm, 1.1f, 0.45f, -1.6f, out Vector3 pos, out Vector3 target);
            pos = CinemaShots.Clear(box.center, pos);
            shots.Fill(0f);
            yield return shots.Move(pos, Vector3.Lerp(pos, box.center, 0.15f), target, target, mm, seconds);
        }
    }
}
