using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Lalim.Mechanics;
using Lalim.Mechanics.Quest;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Level 3 contact sheet: the same nine shots of 04_Mindanao each round (three columns, phone
    /// 16:9, post-processing on), so before and after can be compared side by side. Works in edit
    /// and play mode (in play the zone water, caustics and pollution are live).
    /// </summary>
    public static class MindanaoContactSheet
    {
        public const int Width = 640, Height = 360;

        private struct Shot { public string name; public Vector3 pos; public Vector3 look; public float fov; public string from; }

        private static List<Shot> Shots()
        {
            var shots = new List<Shot>();
            void Talk(string zone)
            {
                GameObject cam = GameObject.Find($"[LevelFlow]/{zone}/Guardian/TalkCamera");
                if (cam != null) shots.Add(new Shot { name = zone + " talk", pos = cam.transform.position, look = cam.transform.position + cam.transform.forward, fov = 40f });
            }
            Talk("Zone1");
            shots.Add(new Shot { name = "Zone1 river mouth", pos = new Vector3(300, -20, 400), look = new Vector3(420, -40, 400), fov = 60f });
            shots.Add(new Shot { name = "Zone1 guardian", from = "[LevelFlow]/Zone1/Guardian/Statue", pos = new Vector3(-30, 14, -30), fov = 55f });
            Talk("Zone2");
            shots.Add(new Shot { name = "Zone2 pool", pos = new Vector3(1760, -66, 495), look = new Vector3(1700, -80, 420), fov = 60f });
            shots.Add(new Shot { name = "Zone2 skylights", pos = new Vector3(1640, -72, 300), look = new Vector3(1700, -40, 410), fov = 62f });
            Talk("Zone3");
            shots.Add(new Shot { name = "Zone3 tide-gates", pos = new Vector3(2800, -200, 640), look = new Vector3(2900, -225, 480), fov = 55f });
            GameObject r0 = GameObject.Find("Level3_Mindanao/[Maze_mazeB]/MainRoute (editor reference)/R60");
            GameObject r1 = GameObject.Find("Level3_Mindanao/[Maze_mazeB]/MainRoute (editor reference)/R66");
            if (r0 != null && r1 != null) shots.Add(new Shot { name = "Maze B tube", pos = r0.transform.position, look = r1.transform.position, fov = 62f });
            return shots;
        }

        // ───────────────────────── Play mode ─────────────────────────

        /// <summary>Done or not, and what happened (play-mode sheets render over several seconds).</summary>
        public static string PlayStatus { get; private set; } = "idle";

        private static List<Shot> s_playShots;
        private static int s_playIndex;
        private static double s_waitUntil;
        private static string s_playPath;
        private static Texture2D s_playSheet;
        private static StringBuilder s_playLog;

        /// <summary>
        /// Play mode: for each shot the diver is moved just behind the camera (so the zone's water,
        /// the cave darkness and the caustics follow her there), the look is given a few seconds to
        /// blend, then the shot is rendered. <paramref name="cleansed"/> clears every zone's
        /// pollution first. Poll <see cref="PlayStatus"/> for "done".
        /// </summary>
        public static string RenderPlay(string path, bool cleansed)
        {
            if (!Application.isPlaying) return "not playing";
            if (PlayerController.Instance == null) return "no diver";
            s_playShots = Shots();
            s_playIndex = 0;
            s_playPath = path;
            s_playLog = new StringBuilder();
            const int cols = 3;
            int rows = (s_playShots.Count + cols - 1) / cols;
            s_playSheet = new Texture2D(Width * cols, Height * rows, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            if (cleansed && PollutionDirector.Instance != null && LevelFlowDirector.Instance != null)
                foreach (ZoneQuest z in LevelFlowDirector.Instance.Zones) if (z != null) PollutionDirector.Instance.MarkCleared(z.ZoneId);
            s_waitUntil = EditorApplication.timeSinceStartup + (cleansed ? 4.0 : 0.5);
            PlayStatus = "running";
            EditorApplication.update -= PlayStep;
            EditorApplication.update += PlayStep;
            return "started " + s_playShots.Count + " shots";
        }

        private static bool s_moved;

        private static void PlayStep()
        {
            if (!Application.isPlaying) { EditorApplication.update -= PlayStep; PlayStatus = "stopped: left play mode"; return; }
            if (EditorApplication.timeSinceStartup < s_waitUntil) return;
            Time.timeScale = 3f;   // talks and the maze runner put it back to 1
            if (s_playIndex >= s_playShots.Count)
            {
                EditorApplication.update -= PlayStep;
                s_playSheet.Apply();
                System.IO.File.WriteAllBytes(s_playPath, s_playSheet.EncodeToPNG());
                Object.DestroyImmediate(s_playSheet);
                PlayStatus = "done\n" + s_playLog;
                return;
            }
            Shot s = Resolve(s_playShots[s_playIndex]);
            if (!s_moved)
            {
                // Put her just behind the camera, and give the zone water and darkness time to follow.
                Vector3 back = (s.pos - s.look).normalized;
                PlayerController.Instance.SetPosition(s.pos + back * 2.5f);
                s_moved = true;
                s_waitUntil = EditorApplication.timeSinceStartup + 2.5;   // ~7.5 s of game time at ×3
                return;
            }
            s_moved = false;
            Texture2D tex = RenderOne(s, Camera.main != null ? Camera.main.farClipPlane : 600f);
            const int cols = 3;
            int rows = (s_playShots.Count + cols - 1) / cols;
            s_playSheet.SetPixels((s_playIndex % cols) * Width, (rows - 1 - s_playIndex / cols) * Height, Width, Height, tex.GetPixels());
            Object.DestroyImmediate(tex);
            s_playLog.AppendLine($"{s_playIndex + 1}. {s.name}: fog {RenderSettings.fogColor} density {RenderSettings.fogDensity:F3}, far {Camera.main?.farClipPlane:F0}");
            s_playIndex++;
        }

        private static Shot Resolve(Shot s)
        {
            if (s.from == null) return s;
            GameObject anchor = GameObject.Find(s.from);
            if (anchor == null) return s;
            s.look = anchor.transform.position + Vector3.up * 2f;
            s.pos = anchor.transform.position + s.pos;
            s.from = null;
            return s;
        }

        private static Texture2D RenderOne(Shot s, float far)
        {
            var go = new GameObject("[ContactSheetCam]") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = far;
            // The game's sky dome rides on the main camera; this one clears to the fog colour like it.
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.aspect = 16f / 9f;
            cam.fieldOfView = s.fov;
            go.transform.position = s.pos;
            go.transform.LookAt(s.look);
            var rt = new RenderTexture(Width, Height, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
            return tex;
        }

        // ───────────────────────── Edit mode ─────────────────────────

        /// <summary>Renders the sheet to <paramref name="path"/> (PNG) and returns the shot list.</summary>
        public static string Render(string path)
        {
            List<Shot> shots = Shots();
            const int cols = 3;
            int rows = (shots.Count + cols - 1) / cols;
            var sheet = new Texture2D(Width * cols, Height * rows, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            var go = new GameObject("[ContactSheetCam]") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = Camera.main != null && Application.isPlaying ? Camera.main.farClipPlane : 600f;
            cam.aspect = 16f / 9f;
            var rt = new RenderTexture(Width, Height, 24);
            cam.targetTexture = rt;
            var log = new StringBuilder();
            for (int i = 0; i < shots.Count; i++)
            {
                Shot s = shots[i];
                Vector3 pos = s.pos, look = s.look;
                if (s.from != null)
                {
                    GameObject anchor = GameObject.Find(s.from);
                    if (anchor == null) continue;
                    look = anchor.transform.position + Vector3.up * 2f;
                    pos = anchor.transform.position + s.pos;
                }
                go.transform.position = pos;
                go.transform.LookAt(look);
                cam.fieldOfView = s.fov;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                sheet.SetPixels((i % cols) * Width, (rows - 1 - i / cols) * Height, Width, Height, tex.GetPixels());
                Object.DestroyImmediate(tex);
                log.AppendLine($"{i + 1}. {s.name}");
            }
            sheet.Apply();
            System.IO.File.WriteAllBytes(path, sheet.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(sheet);
            return log.ToString();
        }
    }
}
