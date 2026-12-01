using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Challenges.Mindanao;
using Lalim.DDA;
using Lalim.Mechanics;
using Lalim.Mechanics.Quest;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Level 3, Zone 2 (Hinatuan): the zone's games, laid out in the Hinatuan cave of 04_Mindanao, and
    /// the guardian Tambanokano's lines (the Level 3 rework, 2026-11-21: he roams here; Yúmud moved to Zone 3).
    ///   02a_SunkenGongs — (2026-11-27) six lost gongs (two in the whale skeletons, two in giant clams, two in the
    ///                     side caves) to hang on six chains under the Oracle's ring, while Tambanokano walks a
    ///                     loop round it (TambanokanoWalker on PF_Tambanokano).
    ///   02b_TheEclipse  — (2026-11-28) night falls, the full Moon fills the skylight over the Oracle and Tambanokano
    ///                     climbs the moonlight up the middle of the ring; ring the gong he faces to drive him home.
    ///   Spring Unblocker (retired) is removed from the zone; its builder
    ///   stays below, unused.
    /// Quiet Dive moved to Zone 3 (the Mati trench); its builder stays here, shared through
    /// <see cref="BuildQuietDiveIn"/>, and a Quiet Dive left in this zone is removed.
    /// Positions are (x, z); heights come from the floor. Safe to run again.
    /// </summary>
    public static class Zone2GamesBuilder
    {
        private const string ZonePath = "[LevelFlow]/Zone2";
        private const string MatDir = "Assets/Lalim/Materials/Mindanao";
        private const string ProfileDir = "Assets/Lalim/Data/Difficulty";

        // Spring Unblocker: vents on the ledge (about y −60) and where their rubble is dumped.
        private static readonly Vector2[] VentAt = { V(1402, 402), V(1586, 612), V(1990, 330) };
        private static readonly Vector2[] DumpAt = { V(1408, 360), V(1640, 606), V(1955, 305) };

        // Pile slots round the vent (local, metres): keystone first, then the two heavy-capable ones, then loose.
        private static readonly Vector3[] PileSlot =
        {
            new Vector3(0f, 0.8f, 0f), new Vector3(2.1f, 0.9f, 0.6f), new Vector3(-1.9f, 0.9f, 1.0f),
            new Vector3(0.4f, 0.8f, -2.1f), new Vector3(0.5f, 2.3f, 0.3f), new Vector3(-0.8f, 2.1f, -0.9f),
        };
        private static readonly Vector3[] PileSize =
        {
            new Vector3(2.6f, 1.6f, 2.6f), new Vector3(2.0f, 1.7f, 1.9f), new Vector3(1.9f, 1.6f, 2.0f),
            new Vector3(1.4f, 1.2f, 1.5f), new Vector3(1.3f, 1.1f, 1.4f), new Vector3(1.2f, 1.0f, 1.3f),
        };
        private static readonly Vector3[] FlankSlot = { new Vector3(6.6f, 0.7f, -2.6f), new Vector3(-6.3f, 0.7f, -3.2f) };

        private static Vector2 V(float x, float z) => new Vector2(x, z);

        [MenuItem("Tools/Lalim/Level 3/Build Zone 2 Games")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var report = new StringBuilder("[Zone2Games]\n");
            GameObject zoneGo = GameObject.Find(ZonePath);
            if (zoneGo == null) return "No " + ZonePath + " in the open scene (04_Mindanao).";
            var zone = zoneGo.GetComponent<ZoneQuest>();

            var m = new Mats
            {
                socket = Lit("M_PoolStake_Socket", new Color(0.15f, 0.3f, 0.35f), 0.5f, new Color(0.35f, 0.9f, 1f) * 2f),
                wood = Lit("M_PoolStake_Wood", new Color(0.45f, 0.33f, 0.2f), 0.2f, new Color(0.25f, 0.6f, 0.7f) * 0.6f),
                crust = Lit("M_PoolCrust", new Color(0.5f, 0.41f, 0.31f), 0.1f, Color.black),
                rim = Lit("M_PoolCrust_Rim", new Color(0.55f, 0.2f, 0.15f), 0.1f, new Color(0.9f, 0.25f, 0.18f) * 1.2f),
                beam = Beam("M_PoolStake_Beam", new Color(0.4f, 0.9f, 1f, 0.22f)),
                stone = Lit("M_Rubble_Stone", new Color(0.42f, 0.38f, 0.33f), 0.15f, Color.black),
                heavy = Lit("M_Rubble_Heavy", new Color(0.27f, 0.25f, 0.24f), 0.15f, Color.black),
                key = Lit("M_Rubble_Keystone", new Color(0.32f, 0.3f, 0.36f), 0.25f, Color.black),
                critter = Lit("M_Rubble_Critter", new Color(1f, 0.55f, 0.4f), 0.5f, new Color(1f, 0.5f, 0.35f) * 1.6f),
                hollow = Lit("M_SiltPit_Hollow", new Color(0.03f, 0.03f, 0.04f), 0f, Color.black),
                sense = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_SpiritSenseLine.mat"),
                streaks = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("46d35533f9e1943698eea79d84bf21fe")),
            };
            Transform murk = zoneGo.transform.Find("Murk");
            if (murk != null) m.murk = murk.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            if (m.sense == null) report.AppendLine("  ! no M_SpiritSenseLine (run Build Zone 1 Games first)");

            Transform oldQuiet = zoneGo.transform.Find("02a_QuietDive");
            if (oldQuiet != null) { Object.DestroyImmediate(oldQuiet.gameObject); report.AppendLine("  removed 02a_QuietDive (moved to Zone 3)"); }
            Transform oldSpring = zoneGo.transform.Find("02b_SpringUnblocker");
            if (oldSpring != null) { Object.DestroyImmediate(oldSpring.gameObject); report.AppendLine("  removed 02b_SpringUnblocker (retired 2026-11-27)"); }
            var gongs = BuildSunkenGongs(zoneGo.transform, report);
            var eclipse = BuildEclipse(zoneGo.transform, gongs, report);
            RewireSteps(zone, new List<QuestStep> { gongs, eclipse }, report);
            WriteDialogue(zoneGo, report);
            SetUpArrival(zoneGo, gongs, report);
            EditorSceneManager.MarkSceneDirty(zoneGo.scene);
            return report.ToString();
        }

        private class Mats { public Material beam, socket, wood, crust, rim, stone, heavy, key, critter, hollow, sense, streaks, murk; }

        // ───────────────────────── Helpers ─────────────────────────

        private static float Floor(Vector2 xz, StringBuilder report, string what)
        {
            bool prev = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            float f = float.NaN;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(xz.x, 80f, xz.y), Vector3.down, 600f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.name.StartsWith("Terrain_Mindanao_Floor")) f = float.IsNaN(f) ? h.point.y : Mathf.Max(f, h.point.y);
            Physics.queriesHitBackfaces = prev;
            if (float.IsNaN(f)) { report.AppendLine($"  ! no floor under {what} at {xz}"); return -60f; }
            return f;
        }

        /// <summary>Open water above a floor point (to the first solid thing overhead).</summary>
        private static float Headroom(Vector3 floor)
        {
            Transform zone = GameObject.Find(ZonePath).transform;
            float best = 200f;
            foreach (RaycastHit hit in Physics.RaycastAll(floor + Vector3.up * 0.5f, Vector3.up, 200f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(zone)) best = Mathf.Min(best, hit.distance + 0.5f);
            return best;
        }

        private static Vector3 Ground(Vector2 xz, StringBuilder r, string what) => new Vector3(xz.x, Floor(xz, r, what), xz.y);

        private static Material Lit(string name, Color colour, float smooth, Color emission)
        {
            string path = MatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BaseColor", colour);
            mat.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0f) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emission); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>A soft unlit see-through material for light beams.</summary>
        private static Material Beam(string name, Color colour)
        {
            string path = MatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetColor("_BaseColor", colour);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        private static GameObject Root(Transform zone, string name)
        {
            Transform old = zone.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(name);
            root.transform.SetParent(zone, false);
            return root;
        }

        private static TideCurrent Current(Transform parent, string name, IList<Vector3> nodes, float speed, float radius, Material streaks)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            for (int n = 0; n < nodes.Count; n++)
            {
                var node = new GameObject("Node_" + n);
                node.transform.SetParent(go.transform, false);
                node.transform.position = nodes[n];
            }
            var tc = go.AddComponent<TideCurrent>();
            tc.EditorSetup(speed, 0f, radius, streaks);
            var so = new SerializedObject(tc);
            so.FindProperty("_alwaysVisible").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return tc;
        }

        // ───────────────────────── 02a Quiet Dive ─────────────────────────

        /// <summary>
        /// Builds Quiet Dive as <c>02a_QuietDive</c> in any zone (Zone 3 since the rework): stake sockets,
        /// fragile crusts and the currents that nudge the diver, on that zone's floor.
        /// </summary>
        internal static QuietDiveStep BuildQuietDiveIn(Transform zone, string stepId, string objective,
            Vector2[] sockets, Vector2[] crusts, float[] crustRadius, Vector2[][] currents, StringBuilder report)
        {
            var m = new Mats
            {
                socket = Lit("M_PoolStake_Socket", new Color(0.15f, 0.3f, 0.35f), 0.5f, new Color(0.35f, 0.9f, 1f) * 2f),
                wood = Lit("M_PoolStake_Wood", new Color(0.45f, 0.33f, 0.2f), 0.2f, new Color(0.25f, 0.6f, 0.7f) * 0.6f),
                crust = Lit("M_PoolCrust", new Color(0.5f, 0.41f, 0.31f), 0.1f, Color.black),
                rim = Lit("M_PoolCrust_Rim", new Color(0.55f, 0.2f, 0.15f), 0.1f, new Color(0.9f, 0.25f, 0.18f) * 1.2f),
                beam = Beam("M_PoolStake_Beam", new Color(0.4f, 0.9f, 1f, 0.22f)),
                hollow = Lit("M_SiltPit_Hollow", new Color(0.03f, 0.03f, 0.04f), 0f, Color.black),
                sense = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_SpiritSenseLine.mat"),
                streaks = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("46d35533f9e1943698eea79d84bf21fe")),
            };
            Transform murk = zone.Find("Murk");
            if (murk != null) m.murk = murk.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            var profile = AssetDatabase.LoadAssetAtPath<MinigameDifficultyProfile>(ProfileDir + "/QuietDive.asset");
            return BuildQuietDive(zone, m, profile, stepId, objective, sockets, crusts, crustRadius, currents, report);
        }

        private static QuietDiveStep BuildQuietDive(Transform zone, Mats m, MinigameDifficultyProfile profile, string stepId, string objective,
            Vector2[] Sockets, Vector2[] Crusts, float[] CrustRadius, Vector2[][] Springs, StringBuilder report)
        {
            GameObject root = Root(zone, "02a_QuietDive");
            var step = root.AddComponent<QuietDiveStep>();
            step.EditorSetup(stepId, objective);

            var sockets = new List<StakeSocket>();
            var floors = new List<string>();
            for (int i = 0; i < Sockets.Length; i++)
            {
                Vector3 g = Ground(Sockets[i], report, "socket " + (i + 1));
                floors.Add(g.y.ToString("F0"));
                var s = new GameObject($"StakeSocket_{i + 1}");
                s.transform.SetParent(root.transform, false);
                s.transform.position = g + Vector3.up * 1.2f;
                var sphere = s.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 2.5f;
                GameObject ring = Prim(PrimitiveType.Cylinder, "Ring", s.transform, new Vector3(0f, -1.1f, 0f), new Vector3(3.4f, 0.08f, 3.4f), m.socket);
                GameObject beam = Prim(PrimitiveType.Cylinder, "Beacon", s.transform, new Vector3(0f, 5f, 0f), new Vector3(0.5f, 6f, 0.5f), m.beam);
                Prim(PrimitiveType.Cylinder, "Hole", s.transform, new Vector3(0f, -1.05f, 0f), new Vector3(0.8f, 0.08f, 0.8f), m.hollow);
                var stake = new GameObject("Stake").transform;
                stake.SetParent(s.transform, false);
                stake.localPosition = new Vector3(0f, -1.1f, 0f);
                Prim(PrimitiveType.Cylinder, "Pole", stake, new Vector3(0f, 1.3f, 0f), new Vector3(0.22f, 1.3f, 0.22f), m.wood);
                Prim(PrimitiveType.Cube, "Flag", stake, new Vector3(0.35f, 2.35f, 0f), new Vector3(0.6f, 0.35f, 0.04f), m.socket);
                var socket = s.AddComponent<StakeSocket>();
                socket.EditorSetup(ring.GetComponent<Renderer>(), stake, beam);
                sockets.Add(socket);
            }

            var crusts = new List<FragileCrust>();
            for (int i = 0; i < Crusts.Length; i++)
            {
                Vector3 g = Ground(Crusts[i], report, "crust " + (i + 1));
                var c = new GameObject($"Crust_{i + 1}");
                c.transform.SetParent(root.transform, false);
                c.transform.position = g + Vector3.up * 0.15f;
                float r = CrustRadius[i];
                Prim(PrimitiveType.Cylinder, "Skin", c.transform, Vector3.zero, new Vector3(r * 2f, 0.12f, r * 2f), m.crust);
                GameObject rim = Prim(PrimitiveType.Cylinder, "Rim", c.transform, new Vector3(0f, -0.02f, 0f), new Vector3(r * 2f + 0.6f, 0.1f, r * 2f + 0.6f), m.rim);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.3f + i;
                    Prim(PrimitiveType.Cube, "Crack_" + k, c.transform, new Vector3(Mathf.Cos(a) * r * 0.45f, 0.08f, Mathf.Sin(a) * r * 0.45f),
                         new Vector3(r * 0.7f, 0.03f, 0.08f), m.hollow).transform.localRotation = Quaternion.Euler(0f, a * 57f + 30f, 0f);
                }
                var crust = c.AddComponent<FragileCrust>();
                crust.EditorSetup(r, rim.GetComponent<Renderer>());
                crusts.Add(crust);
            }

            var springs = new List<TideCurrent>();
            for (int i = 0; i < Springs.Length; i++)
            {
                var nodes = new List<Vector3>();
                foreach (Vector2 p in Springs[i]) nodes.Add(Ground(p, report, "spring") + Vector3.up * 3f);
                springs.Add(Current(root.transform, $"SpringCurrent_{i + 1}", nodes, 2.6f, 6f, m.streaks));
            }

            step.EditorSetup(sockets, crusts, springs, m.sense, m.murk, profile);
            report.AppendLine($"  Quiet Dive: {sockets.Count} sockets (floor y {string.Join(", ", floors)}), {crusts.Count} crusts, {springs.Count} spring currents");
            return step;
        }

        // ───────────────────────── 02b Spring Unblocker ─────────────────────────

        private static SpringUnblockerStep BuildSpringUnblocker(Transform zone, Mats m, MinigameDifficultyProfile profile, StringBuilder report)
        {
            GameObject root = Root(zone, "02b_SpringUnblocker");
            var step = root.AddComponent<SpringUnblockerStep>();
            step.EditorSetup("mindanao_z2_springs", "Clear the rubble off the three springs that fill Tambanokano's tide-hole. Mind his feet, and the creatures in the stones.");

            var vents = new List<SpringUnblockerStep.Vent>();
            for (int i = 0; i < VentAt.Length; i++)
            {
                var v = new SpringUnblockerStep.Vent();
                Vector3 g = Ground(VentAt[i], report, "vent " + (i + 1));
                Vector3 dump = Ground(DumpAt[i], report, "dump " + (i + 1));
                Vector3 toDump = dump - g; toDump.y = 0f;

                var spot = new GameObject($"Vent_{i + 1}").transform;
                spot.SetParent(root.transform, false);
                spot.position = g;
                spot.rotation = Quaternion.LookRotation(toDump.normalized, Vector3.up);
                v.spot = spot;
                Prim(PrimitiveType.Cylinder, "Mouth", spot, new Vector3(0f, 0.05f, 0f), new Vector3(3.2f, 0.06f, 3.2f), m.hollow);
                v.spring = Bubbles(spot);

                for (int k = 0; k < PileSlot.Length; k++)
                {
                    Material mat = k == 0 ? m.key : k <= 2 ? m.heavy : m.stone;
                    v.pile.Add(Block(spot, $"Block_{k}{(k == 0 ? "_Keystone" : "")}", PileSlot[k], PileSize[k], mat, m, k * 37f + i * 11f, false));
                }
                for (int k = 0; k < FlankSlot.Length; k++)
                    v.flank.Add(Block(spot, $"Sheltered_{k}", FlankSlot[k], new Vector3(1.8f, 1.3f, 1.7f), m.stone, m, k * 71f + i * 5f, true));

                var hollow = new GameObject($"Dump_{i + 1}").transform;
                hollow.SetParent(root.transform, false);
                hollow.position = dump + Vector3.up * 0.1f;
                Prim(PrimitiveType.Cylinder, "Hollow", hollow, Vector3.zero, new Vector3(9f, 0.08f, 9f), m.hollow);
                for (int k = 0; k < 8; k++)
                {
                    float a = k / 8f * Mathf.PI * 2f;
                    Prim(PrimitiveType.Sphere, "Ring_" + k, hollow, new Vector3(Mathf.Cos(a) * 5f, 0.3f, Mathf.Sin(a) * 5f), new Vector3(1.6f, 0.9f, 1.4f), m.stone);
                }
                v.dump = hollow;

                // The passage: boulders either side of the middle of the tow line (the step sets the gap).
                float length = toDump.magnitude;
                var walls = new GameObject("Passage").transform;
                walls.SetParent(spot, false);
                walls.position = Vector3.Lerp(g, dump, 0.5f);
                walls.rotation = spot.rotation;
                // Two layers, so the passage is a channel about 5 m deep: tow through it, or haul the block up and over.
                for (float z = -length * 0.5f + 7f; z <= length * 0.5f - 6f; z += 3.2f)
                    for (int side = -1; side <= 1; side += 2)
                        for (int layer = 0; layer < 2; layer++)
                        {
                            float size = 2.6f + Mathf.Abs(Mathf.Sin(z * 1.7f + side + layer)) * 1.2f - layer * 0.4f;
                            GameObject b = Prim(PrimitiveType.Sphere, (side < 0 ? "L_" : "R_") + z.ToString("F0") + "_" + layer, walls,
                                                new Vector3(side * 3f, size * 0.35f + layer * 2.6f, z + layer * 1.6f), Vector3.one * size, m.stone, true);
                            b.transform.localRotation = Quaternion.Euler(z * 13f, z * 29f + layer * 40f, 0f);
                        }

                var lane = new List<Vector3> { g + Vector3.up * 3.5f + toDump.normalized * 4f, Vector3.Lerp(g, dump, 0.5f) + Vector3.up * 3f, dump + Vector3.up * 3f };
                v.lane = Current(root.transform, $"TalawahigLane_{i + 1}", lane, 7f, 3f, m.streaks);

                // Once it runs, the vent is clean water: no toxic drain inside, a place to rest.
                var clean = new GameObject("CleanWater");
                clean.transform.SetParent(spot, false);
                clean.transform.localPosition = new Vector3(0f, 3f, 0f);
                var sphere = clean.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 7f;
                clean.AddComponent<CleanWaterSpring>().EditorSetup(m.murk, 2f);
                clean.SetActive(false);
                v.clean = clean;
                vents.Add(v);

                report.AppendLine($"  vent {i + 1} at {g:F0} (headroom {Headroom(g):F0} m), dump {dump:F0} (headroom {Headroom(dump):F0} m), passage {length:F0} m{PathCheck(g, dump)}");
            }

            ParticleSystem pebbles = Pebbles(root.transform, m.stone);
            step.EditorSetup(vents, m.sense, pebbles, profile);
            report.AppendLine($"  Spring Unblocker: {vents.Count} vents");
            return step;
        }

        /// <summary>Whether a towed block (radius ~1.3) can pass from the vent to the hollow at swim height.</summary>
        private static string PathCheck(Vector3 a, Vector3 b)
        {
            Vector3 from = a + Vector3.up * 3.5f, to = b + Vector3.up * 3f;
            foreach (RaycastHit h in Physics.SphereCastAll(from, 1.3f, (to - from).normalized, (to - from).magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.name.EndsWith("_Barrier") || h.collider.transform.IsChildOf(GameObject.Find(ZonePath).transform)) continue;
                return $" — ! blocked by {h.collider.name} at {h.point:F0}";
            }
            return " — clear";
        }

        private static RubbleBlock Block(Transform vent, string name, Vector3 local, Vector3 size, Material mat, Mats m, float turn, bool sheltered)
        {
            var go = new GameObject(name);
            go.transform.SetParent(vent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(turn * 0.3f, turn, turn * 0.2f);
            GameObject body = Prim(PrimitiveType.Cube, "Body", go.transform, Vector3.zero, size, mat);
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            GameObject critters = null;
            if (sheltered)
            {
                critters = new GameObject("Critters");
                critters.transform.SetParent(go.transform, false);
                for (int k = 0; k < 4; k++)
                    Prim(PrimitiveType.Sphere, "Glow_" + k, critters.transform, new Vector3((k - 1.5f) * 0.45f, -size.y * 0.5f + 0.1f, size.z * 0.5f + 0.1f), Vector3.one * 0.18f, m.critter);
            }
            var block = go.AddComponent<RubbleBlock>();
            block.EditorSetup(body.GetComponent<Renderer>(), critters, Mathf.Max(size.x, size.z) * 0.55f);
            return block;
        }

        private static ParticleSystem Bubbles(Transform vent)
        {
            var go = new GameObject("SpringBubbles");
            go.transform.SetParent(vent, false);
            go.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.3f);
            main.startColor = new Color(0.85f, 0.97f, 1f, 0.85f);
            main.maxParticles = 300;
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 1.2f;
            GameObject murk = GameObject.Find("[LevelFlow]/Zone1/Murk");
            if (murk != null) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = murk.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            return ps;
        }

        private static ParticleSystem Pebbles(Transform parent, Material stone)
        {
            var go = new GameObject("Pebbles");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.gravityModifier = 0.6f;
            main.maxParticles = 120;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 2.5f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            r.sharedMaterial = stone;
            return ps;
        }

        // ───────────────────────── 02a Sunken Gongs (2026-11-27) ─────────────────────────

        private static readonly Vector3 OracleCentre = new Vector3(1700f, -80f, 400.5f);
        private const float RingChainRadius = 20f;       // middle of the ring's beam (17–23 m out)
        private const float ChainLength = 6.5f;
        private const float CrabScale = 3.6f;            // was 1.6 (11.5 m across)
        private const float LoopRadius = 80f;            // Tambanokano's loop round the Oracle: clear of the columns (~27 m) and the broken pillars strewn to ~70 m
        private static readonly Vector2 SkullA = V(1808, 276), SkullB = V(1513, 442);
        private static readonly Vector2 ClamA = V(1440, 408), ClamB = V(1819, 535);
        private static readonly Vector3 CaveWest = new Vector3(1366f, -36f, 405f), CaveEast = new Vector3(2031f, -36f, 424f);

        private static SunkenGongsStep BuildSunkenGongs(Transform zone, StringBuilder report)
        {
            GameObject root = Root(zone, "02a_SunkenGongs");
            var step = root.AddComponent<SunkenGongsStep>();
            step.EditorSetup("mindanao_z2_gongs", "Find the six lost gongs and place them on the Oracle's chains.");

            Material bronze = Lit("M_Gong_Bronze", new Color(0.5f, 0.33f, 0.14f), 0.62f, Color.black);
            bronze.SetFloat("_Metallic", 0.85f);
            bronze.SetFloat("_Cull", 0f);                                   // both sides of the thin rim show
            bronze.EnableKeyword("_EMISSION");                              // Spirit Sense glows it through a property block
            bronze.SetColor("_EmissionColor", NearBlack);                   // pure black strips the keyword (2026-11-28)
            bronze.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            Material silt = Lit("M_Clam_Silt", new Color(0.46f, 0.42f, 0.34f), 0.05f, Color.black);
            silt.EnableKeyword("_EMISSION");                                // Spirit Sense glows it through a property block
            silt.SetColor("_EmissionColor", NearBlack);
            silt.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(silt);
            Material hookGlow = AuraMaterial();
            RopeKit rope = Rope(report);
            Mesh gongMesh = GongMesh();

            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            Physics.SyncTransforms();
            var gongs = new List<SunkenGong>();
            var clams = new List<GiantClam>();
            try
            {
                // The whale skeletons: in the bones beside each skull, toward the bowl.
                foreach (Vector2 skull in new[] { SkullA, SkullB })
                {
                    Vector3 s0 = Ground(skull, report, "whale skull");
                    Vector3 toCentre = Flat(OracleCentre - s0).normalized;
                    Vector3 at = FloorBelow(s0 + toCentre * 4f + Vector3.up * 6f) + Vector3.up * 0.55f;
                    gongs.Add(Gong(root.transform, "Gong_" + (gongs.Count + 1) + "_Bones", at, Lying(toCentre, gongs.Count), gongMesh, bronze));
                    report.AppendLine($"  gong {gongs.Count} in the whale bones at {at:F0}");
                }
                // The giant clams (the map's clams are ~1 m; these are built for the game, ~5 m).
                foreach (Vector2 c in new[] { ClamA, ClamB })
                {
                    Vector3 g0 = Ground(c, report, "giant clam");
                    Vector3 toCentre = Flat(OracleCentre - g0).normalized;
                    var gong = Gong(root.transform, "Gong_" + (gongs.Count + 1) + "_Clam", g0 + Vector3.up * 1.2f, Quaternion.LookRotation(toCentre) * Quaternion.Euler(-80f, 0f, 0f), gongMesh, bronze);
                    gongs.Add(gong);
                    clams.Add(Clam(root.transform, "GiantClam_" + clams.Count, g0, toCentre, gong, silt, report));
                    report.AppendLine($"  gong {gongs.Count} in a giant clam at {g0:F0}");
                }
                // The side caves.
                foreach (Vector3 cave in new[] { CaveWest, CaveEast })
                {
                    Vector3 at = CaveSpot(cave, report) + Vector3.up * 0.55f;
                    Vector3 toCentre = Flat(OracleCentre - at).normalized;
                    gongs.Add(Gong(root.transform, "Gong_" + (gongs.Count + 1) + "_Cave", at, Lying(toCentre, gongs.Count), gongMesh, bronze));
                    report.AppendLine($"  gong {gongs.Count} in a side cave at {at:F0}{ReachCheck(at)}");
                }
            }
            finally { Physics.queriesHitBackfaces = backfaces; }

            // Six chains under the ring, one in the middle of each side (the sides face 30°, 90°, … from the centre).
            var chains = new List<GongChain>();
            var chainRoot = new GameObject("OracleChains").transform;
            chainRoot.SetParent(root.transform, false);
            for (int k = 0; k < 6; k++)
            {
                float a = (30f + 60f * k) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 under = OracleCentre + dir * RingChainRadius;
                float top = BeamUnderside(under, report);
                chains.Add(Chain(chainRoot, "Chain_" + (k + 1), new Vector3(under.x, top, under.z), dir, rope, hookGlow));
            }
            report.AppendLine($"  {chains.Count} chains under the Oracle's ring (beam underside ~{chains[0].transform.position.y:F1})");

            TambanokanoWalker walker = SetUpWalker(zone, report);
            MinigameDifficultyProfile profile = SunkenGongsProfile(report);
            step.EditorSetup(gongs, chains, clams, walker, profile);
            report.AppendLine($"  Sunken Gongs: {gongs.Count} gongs, {chains.Count} chains, {clams.Count} clams");
            return step;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>
        /// An emission too dark to see: URP's material check turns _EMISSION off when the colour is pure black, and
        /// then Spirit Sense's glow (set through a property block) never shows.
        /// </summary>
        private static readonly Color NearBlack = new Color(0.002f, 0.002f, 0.002f);

        /// <summary>A gong lying on the floor, propped a little, its face to the bowl.</summary>
        private static Quaternion Lying(Vector3 toCentre, int i) => Quaternion.LookRotation(toCentre) * Quaternion.Euler(-72f - i * 3f, 0f, i * 23f);   // face up, boss showing

        private static Vector3 FloorBelow(Vector3 from)
        {
            float best = float.NegativeInfinity;
            foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
                if (h.point.y > best) best = h.point.y;
            return float.IsNegativeInfinity(best) ? from - Vector3.up * 6f : new Vector3(from.x, best, from.z);
        }

        /// <summary>The floor deep in a side cave, a few metres in from its middle toward the basin, with room to swim.</summary>
        private static Vector3 CaveSpot(Vector3 cave, StringBuilder report)
        {
            Vector3 toCentre = Flat(OracleCentre - cave).normalized;
            foreach (float back in new[] { 0f, 8f, 16f, 24f, 32f, 40f })
            {
                Vector3 p = cave + toCentre * back;
                if (!Physics.Raycast(p, Vector3.down, out RaycastHit floor, 60f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 f = floor.point;
                if (Physics.CheckSphere(f + Vector3.up * 2.2f, 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                return f;
            }
            report.AppendLine($"  ! no clear floor in the cave at {cave:F0}; using its middle");
            return cave;
        }

        /// <summary>Whether open water joins the spot to the basin over the bowl (a swim-height sweep).</summary>
        private static string ReachCheck(Vector3 at)
        {
            Vector3 from = at + Vector3.up * 2f;
            Vector3 to = new Vector3(OracleCentre.x, -62f, OracleCentre.z);
            Vector3 d = to - from;
            return Physics.SphereCast(from, 0.9f, d.normalized, out RaycastHit hit, d.magnitude, ~0, QueryTriggerInteraction.Ignore)
                ? $" (straight line to the bowl blocked after {hit.distance:F0} m by {hit.collider.name}: a winding way)"
                : " (open water to the bowl)";
        }

        /// <summary>The underside of the Oracle's ring beam above a point (y), or ~−41.5.</summary>
        private static float BeamUnderside(Vector3 under, StringBuilder report)
        {
            Vector3 from = new Vector3(under.x, -70f, under.z);
            foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.up, 45f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.name.Contains("Oracle_Marble") && h.point.y > -47f && h.point.y < -36f) return h.point.y - 0.05f;
            report.AppendLine($"  ! no ring beam above {under:F0}; chain at −41.5");
            return -41.5f;
        }

        private static SunkenGong Gong(Transform parent, string name, Vector3 at, Quaternion rot, Mesh mesh, Material bronze)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, rot);
            var vis = new GameObject("Agung");
            vis.transform.SetParent(go.transform, false);
            vis.AddComponent<MeshFilter>().sharedMesh = mesh;
            vis.AddComponent<MeshRenderer>().sharedMaterial = bronze;
            var pick = go.AddComponent<SphereCollider>();
            pick.isTrigger = true;
            pick.radius = 1.5f;
            // The bronze itself, solid (2026-11-28: she and the dugong swam through hung gongs). Off while carried.
            var solid = new GameObject("Solid");
            solid.transform.SetParent(go.transform, false);
            var box = solid.AddComponent<BoxCollider>();   // a thin slab the size of the gong's face
            box.size = new Vector3(1.5f, 1.5f, 0.32f);
            box.center = new Vector3(0f, 0f, -0.05f);
            return go.AddComponent<SunkenGong>();
        }

        private static GiantClam Clam(Transform parent, string name, Vector3 at, Vector3 toCentre, SunkenGong gong, Material silt, StringBuilder report)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(toCentre));
            // The shell is the map's own clam mesh, made big; it opens by tilting back on a hinge at its rear.
            MeshFilter src = null;
            GameObject level = GameObject.Find("Level3_Mindanao/Mindanao_Level/Zone2_Hinatuan");
            if (level != null) foreach (Transform t in level.transform) if (t.name.StartsWith("Z2_Seabed_SM_Clam")) { src = t.GetComponentInChildren<MeshFilter>(); if (src != null) break; }
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(go.transform, false);
            hinge.localPosition = new Vector3(0f, 0.3f, -2.4f);
            var shell = new GameObject("Shell");
            shell.transform.SetParent(hinge, false);
            if (src != null)
            {
                shell.AddComponent<MeshFilter>().sharedMesh = src.sharedMesh;
                shell.AddComponent<MeshRenderer>().sharedMaterials = src.GetComponent<MeshRenderer>().sharedMaterials;
                Bounds b = src.sharedMesh.bounds;
                float k = 5.2f / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z) * src.transform.lossyScale.x);
                shell.transform.localScale = src.transform.lossyScale * k;
                shell.transform.localRotation = src.transform.rotation;
                shell.transform.localPosition = new Vector3(0f, -0.3f, 2.4f) - shell.transform.localRotation * Vector3.Scale(b.center, shell.transform.localScale);
            }
            else report.AppendLine("  ! no clam mesh in the map; giant clam left as its silt mound");
            var mound = Prim(PrimitiveType.Sphere, "Silt", go.transform, new Vector3(0f, 0.7f, 0f), new Vector3(7.2f, 2.2f, 7.2f), silt);
            ParticleSystem puff = SiltPuff(go.transform, silt);
            var clam = go.AddComponent<GiantClam>();
            clam.EditorSetup(hinge, mound, puff, gong);
            return clam;
        }

        private static ParticleSystem SiltPuff(Transform parent, Material silt)
        {
            var go = new GameObject("SiltPuff");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 1f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startColor = new Color(0.55f, 0.5f, 0.4f, 0.6f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 3f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            return ps;
        }

        private static GongChain Chain(Transform parent, string name, Vector3 top, Vector3 outward, RopeKit rope, Material auraMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(top, Quaternion.LookRotation(outward));
            // The rope (2026-11-28: the user's repeatable rope segment, stacked down from the ring; was iron links).
            if (rope != null)
            {
                var r = new GameObject("Rope");
                r.transform.SetParent(go.transform, false);
                var lod0 = new GameObject("Rope_LOD0");
                lod0.transform.SetParent(r.transform, false);
                lod0.AddComponent<MeshFilter>().sharedMesh = rope.lod0;
                var r0 = lod0.AddComponent<MeshRenderer>();
                r0.sharedMaterials = new[] { rope.rope, rope.bristles };
                var lod1 = new GameObject("Rope_LOD1");
                lod1.transform.SetParent(r.transform, false);
                lod1.AddComponent<MeshFilter>().sharedMesh = rope.lod1;
                var r1 = lod1.AddComponent<MeshRenderer>();
                r1.sharedMaterial = rope.rope;
                var group = r.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(0.2f, new Renderer[] { r0 }), new LOD(0.015f, new Renderer[] { r1 }) });
                group.RecalculateBounds();
            }
            var hook = new GameObject("Hook").transform;
            hook.SetParent(go.transform, false);
            hook.localPosition = new Vector3(0f, -ChainLength - 0.9f, 0f);   // the gong's middle; its rim meets the rope's end
            hook.localRotation = Quaternion.Euler(0f, 180f, 0f);             // its face to the inside of the ring (2026-11-28)
            var pick = new GameObject("Reach");
            pick.transform.SetParent(hook, false);
            var sphere = pick.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 2.4f;
            // A soft radial aura on the free hook while she carries a gong (2026-11-28: was a solid sphere).
            var glow = Prim(PrimitiveType.Quad, "HookAura", hook, Vector3.zero, Vector3.one * 4.2f, auraMat);
            glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.GetComponent<Renderer>().receiveShadows = false;
            glow.SetActive(false);
            var chain = go.AddComponent<GongChain>();
            chain.EditorSetup(hook, glow);
            return chain;
        }

        // ───────────────────────── The rope and the aura (2026-11-28) ─────────────────────────

        private const string RopeFbx = "Assets/Lalim/Models/Rope/Rope.fbx";
        private const float RopeDiameter = 0.14f;

        private class RopeKit { public Mesh lod0, lod1; public Material rope, bristles; }

        /// <summary>
        /// The ropes the gongs hang from: the repeatable segment ("corde polis", with bristles) stacked down the rope's
        /// length into one mesh, and its low poly segment ("corde neutre.003") for far away. Saved as assets; materials
        /// from the rope's own textures.
        /// </summary>
        private static RopeKit Rope(StringBuilder report)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(RopeFbx);
            if (fbx == null) { report.AppendLine("  ! no " + RopeFbx + "; ropes left out"); return null; }
            const string dir = "Assets/Lalim/Models/Rope";
            var normalImp = AssetImporter.GetAtPath(dir + "/T_Rope_Normal.png") as TextureImporter;
            if (normalImp != null && normalImp.textureType != TextureImporterType.NormalMap) { normalImp.textureType = TextureImporterType.NormalMap; normalImp.SaveAndReimport(); }
            var bristleImp = AssetImporter.GetAtPath(dir + "/T_Rope_Bristles.png") as TextureImporter;
            if (bristleImp != null && !bristleImp.alphaIsTransparency) { bristleImp.alphaIsTransparency = true; bristleImp.SaveAndReimport(); }

            var kit = new RopeKit();
            kit.rope = Lit("M_Gong_Rope", new Color(1f, 1f, 1f), 0.12f, Color.black);
            kit.rope.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/T_Rope_BaseColor.png"));
            kit.rope.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/T_Rope_Normal.png"));
            kit.rope.EnableKeyword("_NORMALMAP");
            // It hangs in the ring beam's shade in dim water and read as black: a faint glow of its own colour.
            kit.rope.EnableKeyword("_EMISSION");
            kit.rope.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/T_Rope_BaseColor.png"));
            kit.rope.SetColor("_EmissionColor", new Color(0.42f, 0.42f, 0.42f));
            kit.rope.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(kit.rope);
            kit.bristles = Lit("M_Gong_RopeBristles", new Color(0.62f, 0.5f, 0.36f), 0.05f, Color.black);
            kit.bristles.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/T_Rope_Bristles.png"));
            kit.bristles.SetFloat("_AlphaClip", 1f);
            kit.bristles.SetFloat("_Cutoff", 0.4f);
            kit.bristles.EnableKeyword("_ALPHATEST_ON");
            kit.bristles.SetFloat("_Cull", 0f);
            kit.bristles.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(kit.bristles);

            var inst = (GameObject)Object.Instantiate(fbx);
            try
            {
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                kit.lod0 = Stack(inst.transform, "corde polis", "Mesh_GongRope_LOD0", report);
                kit.lod1 = Stack(inst.transform, "corde neutre.003", "Mesh_GongRope_LOD1", report);
            }
            finally { Object.DestroyImmediate(inst); }
            if (kit.lod0 == null || kit.lod1 == null) return null;
            return kit;
        }

        /// <summary>One segment of the rope repeated down <see cref="ChainLength"/> from y 0, scaled to <see cref="RopeDiameter"/>.</summary>
        private static Mesh Stack(Transform root, string segment, string asset, StringBuilder report)
        {
            Transform seg = null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == segment) { seg = t; break; }
            var mf = seg != null ? seg.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) { report.AppendLine("  ! no rope segment " + segment); return null; }
            Mesh src = mf.sharedMesh;
            Matrix4x4 toRoot = root.worldToLocalMatrix * seg.localToWorldMatrix;
            // The core (first sub-mesh) sets the repeat length and the thickness; the bristles stick out past it.
            Vector3[] v = src.vertices;
            int[] core = src.GetTriangles(0);
            var b = new Bounds(toRoot.MultiplyPoint3x4(v[core[0]]), Vector3.zero);
            foreach (int idx in core) b.Encapsulate(toRoot.MultiplyPoint3x4(v[idx]));
            float k = RopeDiameter / Mathf.Max(0.0001f, Mathf.Max(b.size.x, b.size.z));
            float step = b.size.y * k * 0.985f;   // a hair of overlap hides the seam where segments meet
            int n = Mathf.CeilToInt(ChainLength / step);
            Matrix4x4 centre = Matrix4x4.Scale(Vector3.one * k) * Matrix4x4.Translate(new Vector3(-b.center.x, -b.max.y, -b.center.z)) * toRoot;

            // One sub-mesh per material of the segment (rope, bristles), each holding every segment's copy of it.
            var verts = new List<Vector3>(); var normals = new List<Vector3>(); var tangents = new List<Vector4>(); var uvs = new List<Vector2>();
            var subTris = new List<List<int>>();
            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                var pieces = new CombineInstance[n];
                for (int i = 0; i < n; i++)
                    pieces[i] = new CombineInstance { mesh = src, subMeshIndex = sub, transform = Matrix4x4.Translate(new Vector3(0f, -i * step, 0f)) * centre };
                var part = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                part.CombineMeshes(pieces, true, true);
                int offset = verts.Count;
                verts.AddRange(part.vertices); normals.AddRange(part.normals); uvs.AddRange(part.uv);
                Vector4[] tan = part.tangents;
                if (tan.Length == part.vertexCount) tangents.AddRange(tan); else for (int t = 0; t < part.vertexCount; t++) tangents.Add(new Vector4(1f, 0f, 0f, 1f));
                var tris = new List<int>(part.triangles);
                for (int t = 0; t < tris.Count; t++) tris[t] += offset;
                subTris.Add(tris);
                Object.DestroyImmediate(part);
            }
            var mesh = new Mesh { name = asset };
            mesh.indexFormat = verts.Count < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.SetTangents(tangents); mesh.SetUVs(0, uvs);
            mesh.subMeshCount = subTris.Count;
            for (int sub = 0; sub < subTris.Count; sub++) mesh.SetTriangles(subTris[sub], sub);
            mesh.RecalculateBounds();

            const string genDir = "Assets/Lalim/Models/Generated";
            string path = genDir + "/" + asset + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(mesh, old); Object.DestroyImmediate(mesh); mesh = old; EditorUtility.SetDirty(mesh); }
            else AssetDatabase.CreateAsset(mesh, path);
            report.AppendLine($"  rope {segment}: {n} segments of {step:F2} m, {mesh.vertexCount} verts, {mesh.subMeshCount} materials");
            return mesh;
        }

        /// <summary>A soft radial glow (bright middle fading to nothing at the rim), drawn additively on a quad.</summary>
        private static Material AuraMaterial()
        {
            const string texPath = "Assets/Lalim/Models/Generated/T_RadialAura.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                const int size = 128;
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float r = size * 0.5f;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * (3f - 2f * a);                       // smooth falloff
                        float ring = Mathf.Exp(-Mathf.Pow((d - 0.55f) / 0.09f, 2f)) * 0.35f;   // a faint ring, so it reads as a place
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 0.85f + ring)));
                    }
                t.Apply();
                System.IO.File.WriteAllBytes(texPath, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(texPath);
                var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }
            Material m = Beam("M_Gong_HookAura", new Color(1f, 0.8f, 0.42f, 0.9f));
            m.SetTexture("_BaseMap", tex);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);   // additive: light, not paint
            m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Tambanokano's loop: a ring round the Oracle on the bowl floor, pulled in or out where rock is in the way.</summary>
        private static TambanokanoWalker SetUpWalker(Transform zone, StringBuilder report)
        {
            Transform crab = zone.Find("Guardian/PF_Tambanokano");
            if (crab == null) { report.AppendLine("  ! no Guardian/PF_Tambanokano"); return null; }
            // His own colliders out of the way first: the rest is found by a ray down to the floor, and it hit his shell (2026-12-01).
            RemoveBodyColliders(crab);
            Physics.SyncTransforms();
            PlaceRest(zone, crab, report);
            // Bigger (2026-11-28, "the size of a church"): about 26 m across and 12.5 m tall. Still fits inside the
            // Oracle's ring (34 m across inside) for The Eclipse, and under the rock arches.
            crab.localScale = Vector3.one * CrabScale;
            Keep(crab);
            // His face for the talk cameras: the eyes on their stalks at the front of the shell (no head bone).
            Transform face = crab.Find("FaceAnchor");
            if (face == null) { face = new GameObject("FaceAnchor").transform; face.SetParent(crab, false); }
            face.localPosition = new Vector3(0f, 3.0f, 2.6f);   // model space, before his scale
            var router = zone.GetComponentInChildren<StatueDialogueRouter>(true);
            if (router != null) { router.EditorSetGiantFrame(10f); Keep(router); TalkTrigger(router, crab, report); }
            var walker = crab.GetComponent<TambanokanoWalker>() ?? crab.gameObject.AddComponent<TambanokanoWalker>();
            // (his colliders stay off while the loop is checked for rock; built again below)
            var loop = new List<Vector3>();
            int blocked = 0;
            const int points = 16;
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 best = Vector3.zero;
                foreach (float r in new[] { LoopRadius, LoopRadius - 12f, LoopRadius + 12f, LoopRadius - 22f })
                {
                    Vector3 p = OracleCentre + dir * r;
                    Vector3 f = FloorBelow(new Vector3(p.x, -50f, p.z));
                    if (Physics.CheckSphere(f + Vector3.up * 7f, 3.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    best = f;
                    break;
                }
                if (best == Vector3.zero) { blocked++; continue; }
                loop.Add(best);
            }
            for (int i = 0; i < loop.Count; i++)
            {
                Vector3 a = loop[i] + Vector3.up * 7f, b = loop[(i + 1) % loop.Count] + Vector3.up * 7f;
                if (Physics.SphereCast(a, 3.5f, (b - a).normalized, out RaycastHit hit, (b - a).magnitude, ~0, QueryTriggerInteraction.Ignore))
                    report.AppendLine($"  ! loop leg {i}→{(i + 1) % loop.Count} touches {hit.collider.name} at {hit.point:F0}");
            }
            walker.EditorSetup(loop, OracleCentre, 45f);
            Keep(walker);
            report.AppendLine($"  Tambanokano's loop: {loop.Count} points round the Oracle at ~{LoopRadius:F0} m ({blocked} skipped for rock)");
            BodyColliders(crab, report);
            return walker;
        }

        private const string BodyColliderName = "TamCollider";

        private static void RemoveBodyColliders(Transform crab)
        {
            var old = new List<GameObject>();
            foreach (Transform t in crab.GetComponentsInChildren<Transform>(true))
                if (t.name == BodyColliderName) old.Add(t.gameObject);
            foreach (GameObject g in old) Object.DestroyImmediate(g);
        }

        /// <summary>
        /// (2026-11-30, "no colliders for tambanokano, so i can pass through him") His body made solid: a convex hull
        /// round his shell on Spine1, and a capsule along each leg segment and claw on its own bone, so they follow
        /// his walk. A kinematic Rigidbody on him, as he moves. He still walks through them himself (the walker skips
        /// its own children), and the diver can still swim under his shell between his legs.
        /// </summary>
        private static void BodyColliders(Transform crab, StringBuilder report)
        {
            RemoveBodyColliders(crab);
            var smr = crab.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null || smr.sharedMesh == null) { report.AppendLine("  ! no crab mesh for his colliders"); return; }
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            Vector3[] verts = baked.vertices;
            BoneWeight[] weights = smr.sharedMesh.boneWeights;
            Transform[] bones = smr.bones;
            Object.DestroyImmediate(baked);

            // Each vertex goes to the bone that moves it most (world space).
            var byBone = new Dictionary<Transform, List<Vector3>>();
            for (int i = 0; i < verts.Length && i < weights.Length; i++)
            {
                Transform b = bones[weights[i].boneIndex0];
                if (b == null) continue;
                if (!byBone.TryGetValue(b, out List<Vector3> list)) byBone[b] = list = new List<Vector3>();
                list.Add(smr.transform.TransformPoint(verts[i]));
            }

            int capsules = 0;
            Transform spine = null;
            foreach (Transform b in bones) if (b != null && b.name == "Spine1") spine = b;
            if (spine != null)
            {
                var shell = new List<Vector3>();
                foreach (var kv in byBone)
                    if (kv.Key.name == "Spine1" || kv.Key.name == "Spine2")
                        foreach (Vector3 p in kv.Value) shell.Add(spine.InverseTransformPoint(p));
                var hull = new Mesh { name = "Tambanokano_ShellCollider" };
                hull.SetVertices(shell);
                var tris = new int[(shell.Count / 3) * 3];   // only for cooking: the convex hull is built from the points
                for (int i = 0; i < tris.Length; i++) tris[i] = i;
                hull.SetTriangles(tris, 0);
                hull.RecalculateBounds();
                const string path = "Assets/Lalim/Models/Generated/Tambanokano_ShellCollider.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null) { EditorUtility.CopySerialized(hull, existing); Object.DestroyImmediate(hull); hull = existing; EditorUtility.SetDirty(hull); }
                else AssetDatabase.CreateAsset(hull, path);
                var go = new GameObject(BodyColliderName);
                go.layer = crab.gameObject.layer;
                go.transform.SetParent(spine, false);
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = hull;
                mc.convex = true;
            }

            foreach (var kv in byBone)
            {
                Transform b = kv.Key;
                bool leg = b.name.StartsWith("Leg"), claw = b.name.StartsWith("Hand");
                if ((!leg && !claw) || b.name.Contains("IK") || b.name.Contains("Pole")) continue;
                if (kv.Value.Count < 8) continue;
                var local = new List<Vector3>(kv.Value.Count);
                Vector3 mean = Vector3.zero;
                foreach (Vector3 p in kv.Value) { Vector3 l = b.InverseTransformPoint(p); local.Add(l); mean += l; }
                mean /= local.Count;
                // Along the segment: toward the next bone of the limb, or (at a tip) toward its own flesh.
                Vector3 axis = mean;
                foreach (Transform c in b) if (c.name.StartsWith(leg ? "Leg" : "Hand") && !c.name.Contains("IK")) { axis = c.localPosition; break; }
                if (axis.sqrMagnitude < 1e-8f) continue;
                axis.Normalize();
                float lo = float.MaxValue, hi = float.MinValue;
                var off = new List<float>(local.Count);
                foreach (Vector3 l in local)
                {
                    float t = Vector3.Dot(l, axis);
                    lo = Mathf.Min(lo, t); hi = Mathf.Max(hi, t);
                }
                Vector3 mid = axis * ((lo + hi) * 0.5f);
                Vector3 across = mean - axis * Vector3.Dot(mean, axis);   // the flesh's middle, off the bone's line
                foreach (Vector3 l in local)
                {
                    Vector3 d = l - across - axis * Vector3.Dot(l - across, axis);
                    off.Add(d.magnitude);
                }
                off.Sort();
                float radius = off[Mathf.Clamp((int)(off.Count * 0.8f), 0, off.Count - 1)];
                var go = new GameObject(BodyColliderName);
                go.layer = crab.gameObject.layer;
                go.transform.SetParent(b, false);
                go.transform.localPosition = mid + across;
                go.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, axis);
                var cap = go.AddComponent<CapsuleCollider>();
                cap.direction = 2;
                cap.radius = radius;
                cap.height = Mathf.Max(hi - lo, radius * 2f);
                capsules++;
            }

            var rb = crab.GetComponent<Rigidbody>();
            if (rb == null) rb = crab.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
            Keep(rb);
            Keep(crab.gameObject);
            report.AppendLine($"  his body made solid: a shell hull and {capsules} capsules on his legs and claws");
        }

        /// <summary>
        /// His rest (where he waits at home and where you talk to him), moved 2026-11-28 out of the Oracle's strewn pillars
        /// (47 m from its centre, where a pillar filled the talk shots) to open bowl floor 95 m out on the west, the side
        /// you come from, facing the Oracle so it stands behind him in the shots. The whole Guardian (his body, talk
        /// spot, dugong spot, talk camera, statue) and the zone checkpoint move together. Safe to run again.
        /// </summary>
        private static void PlaceRest(Transform zone, Transform crab, StringBuilder report)
        {
            Transform guardian = crab.parent;
            Vector3 dir = new Vector3(Mathf.Cos(RestAngle * Mathf.Deg2Rad), 0f, Mathf.Sin(RestAngle * Mathf.Deg2Rad));
            Vector3 spot = OracleCentre + dir * RestRadius;
            spot = FloorBelow(new Vector3(spot.x, -45f, spot.z));
            float yaw = Quaternion.LookRotation(-dir).eulerAngles.y;   // facing the Oracle
            float turn = Mathf.DeltaAngle(crab.eulerAngles.y, yaw);
            Transform checkpoint = zone.Find("Checkpoint_Guardian");
            Vector3 pivot = crab.position;
            guardian.RotateAround(pivot, Vector3.up, turn);
            if (checkpoint != null) checkpoint.RotateAround(pivot, Vector3.up, turn);
            Vector3 move = spot - crab.position;
            guardian.position += move;
            if (checkpoint != null) checkpoint.position += move;
            Keep(guardian);
            if (checkpoint != null) Keep(checkpoint);
            report.AppendLine($"  Tambanokano's rest at {spot:F0}, facing the Oracle ({RestRadius:F0} m out; moved {move.magnitude:F0} m, turned {turn:F0}°)");
        }

        private const float RestAngle = 195f, RestRadius = 95f;

        /// <summary>
        /// (2026-11-28) A trigger the size of his body on the statue, so the diver finds him to talk. Its only collider
        /// was a 1.6 m capsule buried in the middle of his body: once he was 27 m across she was never within reach
        /// of it (the interact ray goes 10 m, the close check 3 m), and "Talk" never showed.
        /// </summary>
        private static void TalkTrigger(StatueDialogueRouter router, Transform crab, StringBuilder report)
        {
            var smr = crab.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null) { report.AppendLine("  ! no crab mesh for the talk trigger"); return; }
            Transform t = router.transform.Find("TalkTrigger");
            if (t == null) { t = new GameObject("TalkTrigger").transform; t.SetParent(router.transform, false); }
            t.gameObject.layer = router.gameObject.layer;
            Bounds local = smr.localBounds;
            t.position = smr.transform.TransformPoint(local.center);
            t.rotation = smr.transform.rotation;
            t.localScale = Vector3.one;
            var box = t.GetComponent<BoxCollider>();
            if (box == null) box = t.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            Vector3 s = smr.transform.lossyScale;
            box.center = Vector3.zero;
            box.size = new Vector3(local.size.x * s.x, local.size.y * s.y, local.size.z * s.z);
            Keep(box);
            report.AppendLine($"  talk trigger the size of his body ({box.size.x:F0} × {box.size.y:F0} × {box.size.z:F0} m)");
        }

        private static MinigameDifficultyProfile SunkenGongsProfile(StringBuilder report)
        {
            string path = ProfileDir + "/SunkenGongs.asset";
            var p = AssetDatabase.LoadAssetAtPath<MinigameDifficultyProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<MinigameDifficultyProfile>();
                p.expectedSeconds = 300f;
                p.expectedFirstActionSeconds = 20f;
                AssetDatabase.CreateAsset(p, path);
                report.AppendLine("  created difficulty profile SunkenGongs");
            }
            p.EnsureKnob(Level3DifficultyKnobs.GongsPreHung, 2f, 1f, 0f);
            p.EnsureKnob(Level3DifficultyKnobs.GongSingSpeed, 0.85f, 0.65f, 0.5f);
            // Slower (2026-11-28: he looked like he slid): about 1.6 / 1.9 / 2.5 m/s round a ~500 m loop.
            p.knobs.RemoveAll(k => k.key == Level3DifficultyKnobs.CrabLoopSeconds);
            p.EnsureKnob(Level3DifficultyKnobs.CrabLoopSeconds, 320f, 260f, 200f);
            p.EnsureKnob(Level3DifficultyKnobs.CrabHearRange, 40f, 60f, 90f);
            p.EnsureKnob(Level3DifficultyKnobs.CrabLureSeconds, 12f, 10f, 8f);   // the lure (2026-12-01)
            p.EnsureKnob(Level3DifficultyKnobs.FootfallDamage, 8f, 12f, 16f);
            EditorUtility.SetDirty(p);
            return p;
        }

        /// <summary>An agung: a bronze gong with a raised boss and a deep rim, turned round its axis (face toward +Z). Saved once as an asset.</summary>
        private static Mesh GongMesh()
        {
            const string dir = "Assets/Lalim/Models/Generated";
            string path = dir + "/Mesh_Agung.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Lalim/Models", "Generated");
            // Profile (radius, z) from the boss's top round the face, over the rim, and back inside.
            Vector2[] prof =
            {
                new Vector2(0f, 0.2f), new Vector2(0.07f, 0.19f), new Vector2(0.14f, 0.15f), new Vector2(0.2f, 0.08f), new Vector2(0.25f, 0.04f),
                new Vector2(0.32f, 0.03f), new Vector2(0.7f, 0.03f), new Vector2(0.8f, 0.01f), new Vector2(0.86f, -0.06f), new Vector2(0.87f, -0.3f),
                new Vector2(0.83f, -0.33f), new Vector2(0.79f, -0.28f), new Vector2(0.77f, -0.05f), new Vector2(0.6f, -0.02f), new Vector2(0f, -0.01f),
            };
            const int seg = 40;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                foreach (Vector2 p in prof) verts.Add(new Vector3(p.x * c * 0.95f, p.x * s * 0.95f, p.y * 0.95f));
            }
            int n = prof.Length;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < n - 1; j++)
                {
                    int a = i * n + j, b = (i + 1) * n + j;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(b); tris.Add(a + 1); tris.Add(b + 1);
                }
            mesh = new Mesh { name = "Mesh_Agung" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ───────────────────────── 02b The Eclipse (2026-11-28) ─────────────────────────

        private static TheEclipseStep BuildEclipse(Transform zone, SunkenGongsStep gongs, StringBuilder report)
        {
            GameObject root = Root(zone, "02b_TheEclipse");
            var step = root.AddComponent<TheEclipseStep>();
            step.EditorSetup("mindanao_z2_eclipse", "Ring the gongs to bring Tambanokano home.");

            // The full Moon in the skylight over the Oracle (the gap in the roof is about 9 m across at y −5).
            string moonPath = MatDir + "/M_Eclipse_Moon.mat";
            Material moonMat = AssetDatabase.LoadAssetAtPath<Material>(moonPath);
            if (moonMat == null) { moonMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(moonMat, moonPath); }
            moonMat.SetColor("_BaseColor", new Color(1.6f, 1.7f, 1.85f));
            EditorUtility.SetDirty(moonMat);
            Material clawMat = Beam("M_Eclipse_ClawZone", new Color(0.95f, 0.16f, 0.08f, 0.22f));
            clawMat.SetFloat("_Cull", 0f);   // seen from inside the wedge too
            EditorUtility.SetDirty(clawMat);
            var skyGo = new GameObject("EclipseSky");
            skyGo.transform.SetParent(root.transform, false);
            var moon = Prim(PrimitiveType.Sphere, "Moon", skyGo.transform, Vector3.zero, Vector3.one * 11f, moonMat);
            moon.transform.position = new Vector3(OracleCentre.x, -1.5f, OracleCentre.z);
            moon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lightGo = new GameObject("MoonLight");
            lightGo.transform.SetParent(skyGo.transform, false);
            lightGo.transform.SetPositionAndRotation(new Vector3(OracleCentre.x, -8f, OracleCentre.z), Quaternion.Euler(90f, 0f, 0f));
            var moonLight = lightGo.AddComponent<Light>();
            moonLight.type = LightType.Spot;
            moonLight.spotAngle = 48f;
            moonLight.range = 95f;
            moonLight.intensity = 6f;
            moonLight.color = new Color(0.76f, 0.85f, 1f);
            moonLight.shadows = LightShadows.None;
            // His eye lightning, at his eye stalks.
            Transform face = zone.Find("Guardian/PF_Tambanokano/FaceAnchor");
            Light eye = null;
            if (face != null)
            {
                Transform e = face.Find("EyeLightning");
                if (e == null) { e = new GameObject("EyeLightning").transform; e.SetParent(face, false); }
                e.localPosition = Vector3.zero;
                eye = e.GetComponent<Light>();
                if (eye == null) eye = e.gameObject.AddComponent<Light>();
                eye.type = LightType.Point;
                eye.range = 30f;
                eye.intensity = 0f;
                eye.color = new Color(0.75f, 0.9f, 1f);
                eye.shadows = LightShadows.None;
                eye.enabled = false;
                Keep(eye);
            }
            else report.AppendLine("  ! no FaceAnchor for his eye lightning");
            // The red water a claw sweep will cross (its wedge mesh is made at run time).
            var clawGo = new GameObject("ClawZone");
            clawGo.transform.SetParent(skyGo.transform, false);
            var clawFilter = clawGo.AddComponent<MeshFilter>();
            var clawRenderer = clawGo.AddComponent<MeshRenderer>();
            clawRenderer.sharedMaterial = clawMat;
            clawRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            clawRenderer.enabled = false;
            var sky = skyGo.AddComponent<EclipseSky>();
            sky.EditorSetup(moon.GetComponent<Renderer>(), moonLight, eye, clawFilter);

            // Where she waits as the Moon rises: outside the ring on the west side (the way she comes from Sunken
            // Gongs' rest side), level with the gongs, facing in.
            var staging = new GameObject("DiverStaging").transform;
            staging.SetParent(root.transform, false);
            Vector3 dir = new Vector3(Mathf.Cos(210f * Mathf.Deg2Rad), 0f, Mathf.Sin(210f * Mathf.Deg2Rad));
            staging.position = new Vector3(OracleCentre.x, -51f, OracleCentre.z) + dir * 32f;
            staging.rotation = Quaternion.LookRotation(-dir, Vector3.up);
            if (Physics.CheckSphere(staging.position, 1.5f, ~0, QueryTriggerInteraction.Ignore)) report.AppendLine($"  ! the diver's staging spot {staging.position:F0} touches rock");

            var router = zone.GetComponentInChildren<StatueDialogueRouter>(true);
            var walker = zone.Find("Guardian/PF_Tambanokano")?.GetComponent<TambanokanoWalker>();
            var chains = new List<GongChain>(gongs.Chains);
            step.EditorSetup(chains, walker, router, sky, staging, EclipseProfile(report));
            report.AppendLine($"  The Eclipse: {chains.Count} gongs on the ring, the Moon at {moon.transform.position:F0}, the diver waits at {staging.position:F0}");
            return step;
        }

        private static MinigameDifficultyProfile EclipseProfile(StringBuilder report)
        {
            string path = ProfileDir + "/TheEclipse.asset";
            var p = AssetDatabase.LoadAssetAtPath<MinigameDifficultyProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<MinigameDifficultyProfile>();
                p.expectedSeconds = 150f;
                p.expectedFirstActionSeconds = 6f;
                AssetDatabase.CreateAsset(p, path);
                report.AppendLine("  created difficulty profile TheEclipse");
            }
            p.EnsureKnob(Level3DifficultyKnobs.EclipseStages, 2f, 3f, 3f);
            p.EnsureKnob(Level3DifficultyKnobs.ClimbSpeed, 0.7f, 1f, 1.3f);
            p.EnsureKnob(Level3DifficultyKnobs.TurnSeconds, 9f, 7f, 5f);
            p.EnsureKnob(Level3DifficultyKnobs.ClawWarnSeconds, 1.2f, 1f, 0.8f);
            p.EnsureKnob(Level3DifficultyKnobs.ClawDamage, 8f, 12f, 16f);
            p.EnsureKnob(Level3DifficultyKnobs.SurgeStrength, 0.6f, 1f, 1.4f);
            EditorUtility.SetDirty(p);
            return p;
        }

        // ───────────────────────── Steps and dialogue ─────────────────────────

        /// <summary>
        /// Puts the zone's games right after 01_Talk, in order, replacing the template's 02_Minigame and
        /// dropping steps whose objects were removed (a game moved to another zone or retired).
        /// </summary>
        internal static void RewireSteps(ZoneQuest zone, List<QuestStep> games, StringBuilder report)
        {
            Transform old = zone.transform.Find("02_Minigame");
            var so = new SerializedObject(zone);
            SerializedProperty steps = so.FindProperty("_steps");
            var list = new List<QuestStep>();
            int insertAt = 1;
            for (int i = 0; i < steps.arraySize; i++)
            {
                var s = steps.GetArrayElementAtIndex(i).objectReferenceValue as QuestStep;
                if (s == null || games.Contains(s)) continue;
                if (old != null && s.transform == old) { insertAt = list.Count; continue; }
                list.Add(s);
            }
            for (int g = games.Count - 1; g >= 0; g--) list.Insert(Mathf.Min(insertAt, list.Count), games[g]);
            steps.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) steps.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            if (old != null) { Object.DestroyImmediate(old.gameObject); report.AppendLine("  removed 02_Minigame (placeholder area station)"); }
            Transform talk = zone.transform.Find("01_Talk");
            int at = talk != null ? talk.GetSiblingIndex() + 1 : 0;
            foreach (QuestStep g in games) g.transform.SetSiblingIndex(at++);
            var names = new List<string>();
            foreach (QuestStep s in list) names.Add(s.name);
            report.AppendLine("  steps: " + string.Join(", ", names));
        }

        private static void WriteDialogue(GameObject zone, StringBuilder report)
        {
            var router = zone.GetComponentInChildren<StatueDialogueRouter>(true);
            if (router == null) { report.AppendLine("  ! no statue router"); return; }
            router.EditorReplaceScripts(Level3DialogueScripts.Tambanokano,
                Level3DialogueScripts.TambanokanoQuest(), Level3DialogueScripts.TambanokanoClosing(),
                Level3DialogueScripts.TambanokanoIdle(), Level3DialogueScripts.TambanokanoBarks());
            Keep(router);
            var capsule = router.GetComponent<MeshRenderer>();
            if (capsule != null && router.transform.parent.Find("PF_Tambanokano") != null) { capsule.enabled = false; Keep(capsule); }
            report.AppendLine("  Tambanokano's lines written to " + router.name);
        }

        /// <summary>
        /// The bowl's edge (2026-12-01): the scene she sees from the rim before her first talk with him
        /// (<see cref="HinatuanArrival"/>), which is also the talk's prelude (he is set at his rest if he is still walking).
        /// </summary>
        private static void SetUpArrival(GameObject zone, SunkenGongsStep gongs, StringBuilder report)
        {
            GameObject root = Root(zone.transform, "00_Arrival");
            var arrival = root.AddComponent<HinatuanArrival>();
            var router = zone.GetComponentInChildren<StatueDialogueRouter>(true);
            var gongList = new List<SunkenGong>(gongs.Gongs);
            var chainList = new List<GongChain>(gongs.Chains);
            arrival.EditorSetup(router, gongs.Walker, gongList, chainList, OracleCentre);
            Keep(arrival);
            if (router != null) { router.EditorSetTalkPrelude(arrival); Keep(router); }
            root.transform.SetAsFirstSibling();
            report.AppendLine($"  bowl's edge scene (00_Arrival): {gongList.Count} gongs, {chainList.Count} hooks, talk prelude {(router != null ? "set" : "! no router")}");
        }

        private static void Keep(Object o)
        {
            EditorUtility.SetDirty(o);
            if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
    }
}
