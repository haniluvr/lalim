using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using Lalim.Cutscene;

namespace Lalim.Editor
{
    /// <summary>
    /// The intro's finish, round 1 (INTRO_CUTSCENE_SHOT_LIST.md): the colour grade per act, the storm's lightning
    /// and the jolts, and the effects (rain, splashes, silt, bubbles, the wake and bow spray, gulls).
    /// Each effect is switched on by an activation track for its shots (<see cref="EffectRanges"/>); a burst plays
    /// as it switches on. Particles keep moving during line holds, like the sea.
    /// </summary>
    public static partial class IntroCutsceneBuilder
    {
        private const string FxFolder = "Assets/Lalim/Materials/Cutscene/FX";
        private const string GradeFolder = "Assets/Lalim/Settings/Cutscene";

        /// <summary>When each effect is on (seconds on the Timeline), added to the activation tracks.</summary>
        private static readonly (string key, float start, float end)[] EffectRanges =
        {
            ("FX_Murk_Light", 17f, 36.45f), ("FX_Murk_Heavy", 23f, 36.45f), ("FX_Silt_0D", 29f, 37f),
            ("FX_Wake", 36f, 141f), ("FX_BowSpray", 36f, 141f), ("FX_Gulls", 36f, 88f), ("FX_IslandBirds", 36f, 100f),
            ("FX_Rain", 118f, 141.2f),
            ("FX_DeckWave", 130.9f, 133.5f), ("FX_RopeFibers", 139.45f, 141f),
            ("FX_Splash", 142.45f, 145.1f),
            ("FX_Bubbles", 144f, 163f), ("FX_ChurnJets", 144f, 152f), ("FX_Current", 149f, 163f),
        };

        // ───────────────────────── Sound ─────────────────────────

        /// <summary>
        /// The intro's music, ambience and hits (CutsceneAudio, on the director), on the game's Music / Ambient / SFX
        /// volumes. The project's own clips where it has them; the storm's beds and hits are synthesized at run time.
        /// The arc: the prologue's mystery (piano), souring as the sea is harmed, silence on "silence"; the calm main theme
        /// on the boat; tension and a racing heart in the storm; the eerie lullaby as she sinks.
        /// </summary>
        private static void BuildAudio(PlayableDirector director, float[] strikes)
        {
            AudioClip A(string path)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (c == null) Debug.LogWarning($"[IntroCutsceneBuilder] Missing audio {path}.");
                return c;
            }
            AudioClip piano = A("Assets/NekoLegends/Music/PianoSoloSingles/Fairy Water Cave.wav");
            AudioClip lullaby = A("Assets/Lalim/Audio/Music/PadreBurgos/MUS_Bakunawa_Lullaby.mp3");
            AudioClip theme = A("Assets/Lalim/Audio/Music/MUS_Intro.mp3");
            AudioClip tension = A("Assets/Lalim/Audio/SFX/Visayas/Caluya/LOOP_Caluya_ChaseTension.mp3");
            AudioClip tension2 = A("Assets/Lalim/Audio/SFX/Visayas/PadreBurgos/LOOP_PadreBurgos_ChaseTension.mp3");
            AudioClip water = A("Assets/Lalim/Audio/Ambient/Shared/AMB_Water.mp3");
            AudioClip heart = A("Assets/Lalim/Audio/SFX/Visayas/Caluya/LOOP_Caluya_HiddenHeartbeat.mp3");
            AudioClip netLand = A("Assets/Lalim/Audio/SFX/Visayas/Ajuy/SFX_Ajuy_NetLand.mp3");
            AudioClip ropeDrag = A("Assets/Lalim/Audio/SFX/Luzon/SFX_Luzon_RopeDrag.wav");
            AudioClip bubbles = A("Assets/Lalim/Audio/SFX/Tutorial/SFX_Tutorial_WakeBubbles.mp3");
            AudioClip sting = A("Assets/Lalim/Audio/SFX/Shared/SFX_ActTitle.mp3");
            AudioClip growl = A("Assets/Lalim/Audio/SFX/Visayas/PadreBurgos/SFX_PadreBurgos_BakunawaGrowl.mp3");
            // CC0 recordings (OpenGameArt, see Audio/Cutscene/CREDITS.md); the AMB_ loops are made by CutsceneAudioBaker
            const string Cut = "Assets/Lalim/Audio/Cutscene/";
            AudioClip surfCalm = A(Cut + "AMB_Cutscene_SurfCalm.wav");
            AudioClip surfRough = A(Cut + "AMB_Cutscene_SurfRough.wav");
            AudioClip rainHeavy = A(Cut + "AMB_Cutscene_RainHeavy.wav");
            AudioClip rainSoft = A(Cut + "AMB_Cutscene_RainSoft.wav");
            AudioClip windLight = A(Cut + "AMB_Cutscene_WindLight.wav");
            AudioClip windStorm = A(Cut + "AMB_Cutscene_WindStorm.wav");
            AudioClip thunderRoll = A(Cut + "SFX_Cutscene_ThunderRoll.wav");
            AudioClip thunderCrack = A(Cut + "Source/Thunder_01.ogg");
            AudioClip splash = A(Cut + "Source/Splash_Sea_1.ogg");
            AudioClip doorClose = A(Cut + "Source/Wood_close_02.ogg");
            AudioClip doorSlam = A(Cut + "Source/Wood_slam_02.ogg");
            AudioClip doorKnock = A(Cut + "Source/Wood_hit_01.ogg");
            AudioClip ropeSnap = A(Cut + "Source/Wood_breaking_01.ogg");
            AudioClip ropeCrack = A(Cut + "Source/Wood_cracking_04.ogg");
            AudioClip creak1 = A(Cut + "Source/Wood_squeak_01.ogg");
            AudioClip creak2 = A(Cut + "Source/Wood_squeak_02.ogg");

            var music = new List<CutsceneAudio.MusicCue>
            {
                new CutsceneAudio.MusicCue { start = 0f, clip = piano, level = 0.9f },        // the living sea: mystery
                new CutsceneAudio.MusicCue { start = 17f, clip = lullaby, level = 0.75f },    // the pacts fray: it sours
                new CutsceneAudio.MusicCue { start = 31f, clip = null },                      // drains away to silence on "silence"
                new CutsceneAudio.MusicCue { start = 36.45f, clip = theme, level = 0.85f },   // the surface: the main theme
                new CutsceneAudio.MusicCue { start = 99f, clip = null },                      // gone before the night's blackout
                new CutsceneAudio.MusicCue { start = 105f, clip = tension, level = 1f },      // the storm
                new CutsceneAudio.MusicCue { start = 129f, clip = tension2, level = 1f },     // the run to the lifeboat
                new CutsceneAudio.MusicCue { start = 143.85f, clip = null },                  // into the water: only her heart
                new CutsceneAudio.MusicCue { start = 154f, clip = lullaby, level = 0.6f },    // the voice in the deep
            };
            CutsceneAudio.Bed Bed(string n, AudioClip c, CutsceneAudio.Synth sy, float a, float b, float lvl, float fi = 1.5f, float fo = 1.5f, float pitch = 1f, float lowPass = 0f)
                => new CutsceneAudio.Bed { name = n, clip = c, synth = sy, start = a, end = b, level = lvl, fadeIn = fi, fadeOut = fo, pitch = pitch, lowPass = lowPass };
            var S = CutsceneAudio.Synth.None;
            var beds = new List<CutsceneAudio.Bed>
            {
                Bed("Underwater_Prologue", water, S, 0f, 36.3f, 0.9f, 0f, 0.3f),
                Bed("Pressure", null, CutsceneAudio.Synth.Rumble, 18f, 36.3f, 0.45f, 6f, 0.4f),        // the sea straining as it dirties
                Bed("Surf_Calm", surfCalm, S, 36.45f, 88f, 0.9f, 0.2f, 1f),
                Bed("Wind_Light", windLight, S, 36.45f, 99f, 0.7f, 0.2f, 2f),
                Bed("Surf_Muffled", surfCalm, S, 88f, 103f, 0.8f, 0.5f, 2f, 0.92f, 650f),          // through the cabin walls
                Bed("Heartbeat_Wake", heart, S, 105f, 112f, 0.6f, 0.3f, 1.5f),
                Bed("Rain_Muffled", rainSoft, S, 105f, 117.6f, 0.75f, 0.4f, 0.5f, 1f, 1100f),      // on the cabin roof
                Bed("Surf_Muffled_Storm", surfRough, S, 105f, 117.6f, 0.65f, 0.5f, 0.5f, 1f, 500f),
                Bed("Rain", rainHeavy, S, 117.8f, 143.8f, 1f, 0.4f, 0.4f),
                Bed("Surf_Rough", surfRough, S, 117.8f, 143.8f, 1f, 0.3f, 0.3f),
                Bed("Wind_Storm", windStorm, S, 105f, 143.8f, 0.85f, 1f, 0.3f, 1f, 0f),
                Bed("Underwater_Fall", water, S, 143.9f, 163f, 1f, 0.2f, 2f),
                Bed("Heartbeat_Drowning", heart, S, 144f, 163f, 0.85f, 0.5f, 3f, 1.25f),          // faster
                Bed("Current", null, CutsceneAudio.Synth.Rumble, 149f, 163f, 0.8f, 1.5f, 3f, 0.8f),
            };
            CutsceneAudio.Hit Hit(float t, AudioClip c, CutsceneAudio.Synth sy, float lvl, float pitch = 1f) => new CutsceneAudio.Hit { time = t, clip = c, synth = sy, level = lvl, pitch = pitch };
            var hits = new List<CutsceneAudio.Hit>
            {
                Hit(21.4f, netLand, S, 0.6f),                                   // the hook breaks the surface far above
                Hit(24.8f, ropeDrag, S, 0.8f), Hit(26.3f, ropeDrag, S, 0.7f, 0.9f), Hit(27.8f, ropeDrag, S, 0.8f, 1.05f),   // the net scraping the beds
                Hit(35.9f, bubbles, S, 0.6f),
                Hit(41f, sting, S, 0.8f),                                       // the title
                Hit(91.8f, doorClose, S, 0.45f, 0.9f),                          // the door shuts behind her
                Hit(95.5f, creak1, S, 0.22f, 0.55f), Hit(100.5f, creak2, S, 0.18f, 0.5f),    // the old hull settling at night
                Hit(108.5f, creak1, S, 0.35f, 0.6f), Hit(111.2f, creak2, S, 0.4f, 0.52f),    // ...and straining in the storm
                Hit(115.1f, doorSlam, S, 1f, 0.85f),                            // wrenched open...
                Hit(115.45f, doorKnock, S, 0.5f, 1.1f),                         // ...and it bounces
                Hit(122.4f, creak1, S, 0.45f, 0.5f), Hit(127.1f, creak2, S, 0.45f, 0.48f),
                Hit(130.9f, splash, S, 1f, 0.7f),                               // the wave over the deck
                Hit(139.45f, ropeCrack, S, 0.7f, 0.9f), Hit(139.5f, ropeSnap, S, 1f, 1.3f),   // the rope parts
                Hit(142.5f, splash, S, 1f, 0.8f),                               // her fall: she hits the water
                Hit(144.2f, bubbles, S, 0.85f),
                Hit(149.2f, growl, S, 0.7f, 0.55f),                             // the sea's own breath, hostile, pulling her down
            };
            // thunder after each flash, nearer (sooner, louder) as the storm closes in: far strikes roll low, near ones
            // crack first and then roll
            for (int i = 0; i < strikes.Length; i++)
            {
                float k = i / (float)Mathf.Max(1, strikes.Length - 1);
                float t = strikes[i] + Mathf.Lerp(1.1f, 0.25f, k);
                float vary = ((i * 37) % 10) / 10f;
                if (k > 0.4f) hits.Add(Hit(t, thunderCrack, S, Mathf.Lerp(0.6f, 1f, k), 0.9f + 0.2f * vary));
                hits.Add(Hit(t + (k > 0.4f ? 0.35f : 0f), thunderRoll, S, Mathf.Lerp(0.55f, 0.9f, k), Mathf.Lerp(0.78f, 1f, k) + 0.08f * vary));
            }
            director.gameObject.AddComponent<CutsceneAudio>().EditorSetup(director, music, beds, hits);
        }

        // ───────────────────────── Grades ─────────────────────────

        /// <summary>One global Volume per look, weighted in over its shots by CutsceneGrade.</summary>
        private static void BuildGrades(Transform root)
        {
            var group = Group(root, "Grades");
            Directory.CreateDirectory(GradeFolder);
            var segs = new List<CutsceneGrade.Segment>();
            void Seg(string name, float start, float end, float fadeIn, float fadeOut, System.Action<VolumeProfile> fill)
            {
                string path = $"{GradeFolder}/Grade_{name}.asset";
                if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                fill(profile);
                foreach (VolumeComponent c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
                EditorUtility.SetDirty(profile);
                var go = new GameObject($"Grade_{name}", typeof(Volume));
                go.transform.SetParent(group, false);
                var v = go.GetComponent<Volume>();
                v.isGlobal = true;
                v.priority = 20f + segs.Count;
                v.sharedProfile = profile;
                v.weight = 0f;
                segs.Add(new CutsceneGrade.Segment { volume = v, start = start, end = end, fadeIn = fadeIn, fadeOut = fadeOut });
            }
            T Add<T>(VolumeProfile p) where T : VolumeComponent { T c = p.Add<T>(true); return c; }

            // An existing profile used as it is (not rebuilt, not deleted): the hub's own looks.
            void SegAsset(string name, string profilePath, float start, float end, float fadeIn, float fadeOut)
            {
                var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
                if (profile == null) { Debug.LogWarning($"[IntroCutsceneBuilder] Missing volume profile {profilePath}."); return; }
                var go = new GameObject($"Grade_{name}", typeof(Volume));
                go.transform.SetParent(group, false);
                var v = go.GetComponent<Volume>();
                v.isGlobal = true;
                v.priority = 20f + segs.Count;
                v.sharedProfile = profile;
                v.weight = 0f;
                segs.Add(new CutsceneGrade.Segment { volume = v, start = start, end = end, fadeIn = fadeIn, fadeOut = fadeOut });
            }

            // Prologue: the Realm as it looks in the game, clean (Maguayan's own post-processing and the shared underwater
            // volume), handing over to a murk grade from "the ancient pacts of gratitude frayed" (17 s) on: what people did
            // to the sea shows as the picture itself going dull, brown and dim.
            SegAsset("Maguayan", "Assets/Lalim/Scenes/Others/Maguayan/Maguayan Volume Profile.asset", 0f, 29f, 0f, 12f);
            SegAsset("MaguayanUnderwater", "Assets/Lalim/Prefabs/Environment/VP_Underwater.asset", 0f, 36.6f, 0f, 0.25f);
            Seg("Murk", 18f, 36.6f, 14f, 0.25f, p =>   // creeps in from the second beat of 0C-1 over 14 s
            {
                var ca = Add<ColorAdjustments>(p); ca.saturation.Override(-38f); ca.colorFilter.Override(new Color(0.8f, 0.76f, 0.58f)); ca.postExposure.Override(-0.18f); ca.contrast.Override(6f);
                var vg = Add<Vignette>(p); vg.intensity.Override(0.3f); vg.smoothness.Override(0.55f);
            });
            // Act 1: present-day golden hour (snaps in as the camera breaks the surface).
            Seg("GoldenHour", 36.4f, 88f, 0.25f, 0f, p =>
            {
                var ca = Add<ColorAdjustments>(p); ca.colorFilter.Override(new Color(1f, 0.92f, 0.82f)); ca.contrast.Override(10f); ca.saturation.Override(6f);
                var b = Add<Bloom>(p); b.intensity.Override(0.45f); b.threshold.Override(1f);
                var vg = Add<Vignette>(p); vg.intensity.Override(0.18f);
            });
            // Shot 3 (and the name hold): shallow focus on her, the sea soft behind.
            Seg("CloseUpFocus", 52f, 61f, 0f, 0f, p =>
            {
                var d = Add<DepthOfField>(p); d.mode.Override(DepthOfFieldMode.Bokeh); d.focusDistance.Override(1.15f); d.focalLength.Override(70f); d.aperture.Override(2.2f);
            });
            // Act 2: the cabin at night (cool moonlight, the lantern warm against it).
            Seg("Night", 88f, 105f, 0f, 0f, p =>
            {
                var ca = Add<ColorAdjustments>(p); ca.colorFilter.Override(new Color(0.82f, 0.86f, 1f)); ca.saturation.Override(-12f); ca.postExposure.Override(-0.2f);
                var vg = Add<Vignette>(p); vg.intensity.Override(0.38f); vg.smoothness.Override(0.5f);
            });
            // Act 3: the storm (cold, desaturated, hard contrast).
            Seg("Storm", 105f, 144f, 0f, 0f, p =>
            {
                var ca = Add<ColorAdjustments>(p); ca.colorFilter.Override(new Color(0.78f, 0.86f, 0.95f)); ca.saturation.Override(-38f); ca.contrast.Override(18f); ca.postExposure.Override(-0.15f);
                var vg = Add<Vignette>(p); vg.intensity.Override(0.34f);
                var g = Add<FilmGrain>(p); g.type.Override(FilmGrainLookup.Thin1); g.intensity.Override(0.25f);
            });
            // 17–20: underwater, then fading out (vignette closing, focus going, colour draining).
            Seg("Underwater", 144f, 163f, 0f, 0f, p =>
            {
                var ca = Add<ColorAdjustments>(p); ca.colorFilter.Override(new Color(0.62f, 0.86f, 0.92f)); ca.saturation.Override(-18f);
                var vg = Add<Vignette>(p); vg.intensity.Override(0.42f);
            });
            Seg("FadeOut", 154f, 163f, 6f, 0f, p =>
            {
                var ca = Add<ColorAdjustments>(p); ca.saturation.Override(-75f); ca.postExposure.Override(-0.6f);
                var vg = Add<Vignette>(p); vg.intensity.Override(0.65f); vg.smoothness.Override(1f);
                var d = Add<DepthOfField>(p); d.mode.Override(DepthOfFieldMode.Gaussian); d.gaussianStart.Override(1.5f); d.gaussianEnd.Override(7f); d.gaussianMaxRadius.Override(1.5f);
            });

            _director.gameObject.AddComponent<CutsceneGrade>().EditorSetup(_director, segs.ToArray());
            // the grades need post-processing on the camera
            Camera cam = Camera.main;
            if (cam != null)
            {
                var data = cam.GetComponent<UniversalAdditionalCameraData>();
                if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
            }
            AssetDatabase.SaveAssets();
        }

        // ───────────────────────── Lightning and jolts ─────────────────────────

        private static void BuildLightning(Transform lights, Transform boat, Dictionary<string, GameObject> lightSet)
        {
            var flash = new GameObject("Lightning_Flash", typeof(Light));
            flash.transform.SetParent(lights, false);
            flash.transform.rotation = Quaternion.Euler(55f, 140f, 0f);
            var fl = flash.GetComponent<Light>();
            fl.type = LightType.Directional; fl.color = new Color(0.8f, 0.88f, 1f); fl.intensity = 0f; fl.shadows = LightShadows.None; fl.enabled = false;

            // through the cabin's portholes, for shots 8–10
            var window = new GameObject("Lightning_Portholes", typeof(Light));
            window.transform.SetParent(boat, false);
            window.transform.localPosition = Cabin(0.6f, 1.75f, -0.3f);   // by the starboard portholes over her bunk
            var wl = window.GetComponent<Light>();
            wl.type = LightType.Point; wl.range = 3.5f; wl.color = new Color(0.75f, 0.85f, 1f); wl.intensity = 0f; wl.shadows = LightShadows.None; wl.enabled = false;

            var source = _director.gameObject.AddComponent<CinemachineImpulseSource>();
            source.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            source.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            source.ImpulseDefinition.ImpulseDuration = 0.45f;
            source.DefaultVelocity = new Vector3(0.15f, -0.35f, 0f);

            float[] strikes = { 105.05f, 107.2f, 109.4f, 111.1f, 113.6f, 116.2f, 118.4f, 120.1f, 121.9f, 123.5f, 126.8f, 130.2f, 133.1f, 136.0f, 138.2f, 140.6f };
            var jolts = new[]
            {
                new CutsceneLightning.Jolt { time = 105.0f, force = 1.4f },   // 8: the alarm, eyes snap open
                new CutsceneLightning.Jolt { time = 131.0f, force = 1.1f },   // 13: the wave over the deck
                new CutsceneLightning.Jolt { time = 139.55f, force = 0.6f },  // 15: the rope snaps
                new CutsceneLightning.Jolt { time = 142.55f, force = 1.5f },  // 16: the splash
                new CutsceneLightning.Jolt { time = 149.2f, force = 0.7f },   // 18: the current takes hold
            };
            _director.gameObject.AddComponent<CutsceneLightning>().EditorSetup(_director, new[] { fl, wl }, new[] { 3.2f, 1.6f }, strikes, jolts, source);
            BuildAudio(_director, strikes);
        }

        // ───────────────────────── Effects ─────────────────────────

        private static Dictionary<string, GameObject> BuildEffects(Transform parent, Transform boat, Camera main, Dictionary<string, GameObject> actors)
        {
            var fx = new Dictionary<string, GameObject>();
            // the rain rides on the main camera, outside [IntroCutscene]: drop the last build's
            if (main != null)
                foreach (string n in new[] { "FX_Rain", "FX_Murk_Light", "FX_Murk_Heavy" })
                { Transform old = main.transform.Find(n); if (old != null) Object.DestroyImmediate(old.gameObject); }
            Material soft = FxMaterial("M_FX_Soft", new Color(1f, 1f, 1f, 1f), additive: false);
            Material rainMat = FxMaterial("M_FX_Rain", new Color(0.8f, 0.85f, 0.95f, 0.55f), additive: false);
            Material siltMat = FxMaterial("M_FX_Silt", new Color(0.34f, 0.3f, 0.21f, 0.5f), additive: false);
            Material foamMat = FxMaterial("M_FX_Foam", new Color(1f, 1f, 1f, 0.85f), additive: false);

            // Rain (11–16): falls round the camera wherever it is on deck.
            fx["FX_Rain"] = Particles("FX_Rain", main != null ? main.transform : parent, Vector3.up * 10f, rainMat, ps =>
            {
                var m = ps.main; m.startLifetime = 1.1f; m.startSpeed = 0f; m.startSize = 0.05f; m.maxParticles = 3000;
                m.simulationSpace = ParticleSystemSimulationSpace.World; m.startColor = new Color(0.8f, 0.85f, 0.95f, 0.45f);
                var e = ps.emission; e.rateOverTime = 1600f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(24f, 0.5f, 24f);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(-3f); v.y = new ParticleSystem.MinMaxCurve(-22f); v.z = new ParticleSystem.MinMaxCurve(0f);
                var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1f;
            });

            // The water itself dirtying as the centuries pass (0C–0D, on the main camera so it is in every shot): fine
            // sediment specks drifting in the light, then soft brown-green haze clumps as it thickens.
            Material murkMat = FxMaterial("M_FX_Murk", new Color(0.42f, 0.4f, 0.28f, 0.55f), additive: false);
            fx["FX_Murk_Light"] = Particles("FX_Murk_Light", main != null ? main.transform : parent, new Vector3(0f, 0f, 7f), murkMat, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f); m.startSpeed = 0f; m.prewarm = true; m.loop = true;
                m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.1f); m.maxParticles = 1500; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.42f, 0.3f, 0.55f), new Color(0.3f, 0.33f, 0.24f, 0.35f));
                var e = ps.emission; e.rateOverTime = 140f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(18f, 10f, 14f);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(0.05f, 0.3f); v.y = new ParticleSystem.MinMaxCurve(-0.08f, 0.06f); v.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
                FadeInOut(ps, 0.5f);
            });
            fx["FX_Murk_Heavy"] = Particles("FX_Murk_Heavy", main != null ? main.transform : parent, new Vector3(0f, 0f, 9f), siltMat, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f); m.startSpeed = 0f; m.prewarm = true; m.loop = true;
                m.startSize = new ParticleSystem.MinMaxCurve(1.5f, 4f); m.maxParticles = 300; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.startColor = new Color(0.28f, 0.27f, 0.18f, 0.13f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var e = ps.emission; e.rateOverTime = 26f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(20f, 10f, 16f);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(0.05f, 0.25f); v.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f); v.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                FadeInOut(ps, 0.4f);
            });

            // Silt (0D): clouds billowing up from the damaged reef, swallowing the light.
            fx["FX_Silt_0D"] = Particles("FX_Silt_0D", parent, M(0f, 3f, 82f), siltMat, ps =>   // over the Realm's avenue end, where 0D begins
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
                m.startSize = new ParticleSystem.MinMaxCurve(3f, 7f); m.maxParticles = 300; m.prewarm = true; m.loop = true;
                m.startColor = new Color(0.34f, 0.3f, 0.21f, 0.2f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var e = ps.emission; e.rateOverTime = 24f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(34f, 2f, 30f);
                var v = ps.velocityOverLifetime; v.enabled = true; v.y = new ParticleSystem.MinMaxCurve(0.25f, 0.8f); v.x = new ParticleSystem.MinMaxCurve(0f, 0f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);   // all curves in the same (two-constant) mode
                FadeInOut(ps, 0.35f);
            });

            // The wake behind the stern and spray off the bow (acts 1–3): foam lying on the water.
            fx["FX_Wake"] = Particles("FX_Wake", boat, XZ(0f, 0.08f, -7.9f), foamMat, ps =>
            {
                var m = ps.main; m.startLifetime = 5f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.8f, 2.2f); m.maxParticles = 400;
                m.simulationSpace = ParticleSystemSimulationSpace.World; m.startColor = new Color(1f, 1f, 1f, 0.55f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var e = ps.emission; e.rateOverTime = 26f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(2.2f, 0.05f, 0.4f);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.z = new ParticleSystem.MinMaxCurve(-2.6f, -2.6f); v.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f); v.y = new ParticleSystem.MinMaxCurve(0f, 0f);   // one curve mode for all three
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
                FadeInOut(ps, 0.55f);
                ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            });
            fx["FX_BowSpray"] = Particles("FX_BowSpray", boat, XZ(0f, 0.35f, 7.6f), foamMat, ps =>
            {
                var m = ps.main; m.startLifetime = 0.9f; m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f); m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
                m.gravityModifier = 0.6f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startColor = new Color(1f, 1f, 1f, 0.7f);
                var e = ps.emission; e.rateOverTime = 14f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.6f;
                ps.transform.localRotation = Quaternion.Euler(-60f, 0f, 0f);
                FadeInOut(ps, 0.2f);
            });

            // The wave crashing over the deck (13), the rope's fibres bursting (15), the body splash (16).
            fx["FX_DeckWave"] = Burst("FX_DeckWave", boat, XZ(-1.7f, DeckY + 0.4f, -4.0f), foamMat, 240, new Vector2(4f, 9f), 1.4f, new Vector2(0.2f, 0.7f), 1.2f, Quaternion.Euler(-55f, 80f, 0f), 40f);
            fx["FX_RopeFibers"] = Burst("FX_RopeFibers", boat, DavitHook + S3(0f, -0.12f, 0f), soft, 60, new Vector2(1f, 3f), 0.8f, new Vector2(0.02f, 0.05f), 0.3f, Quaternion.identity, 180f,
                new Color(0.7f, 0.58f, 0.4f, 1f));
            // her splash: ragged spray (the churn's foam texture), not soft round puffs
            fx["FX_Splash"] = Burst("FX_Splash", parent, XZ(3.11f, 0f, -0.92f), FoamMaterial("M_FX_SplashFoam", new Color(1f, 1f, 1f, 0.9f)), 320, new Vector2(3f, 8f), 1.3f, new Vector2(0.1f, 0.45f), 1.3f, Quaternion.Euler(-90f, 0f, 0f), 30f);

            // No bubbles (round bubbles read fake): the water she plunged into churning white round her, like the splash
            // seen from below: a burst of aerated foam as she goes in (16 → 17), then wisps torn off her arms and legs as
            // she fights for the surface (17–18), rising, spreading and thinning out. And the dark current round her (17–19).
            actors.TryGetValue("P_Under", out GameObject under);
            Transform her = under != null ? under.transform : parent;
            Material churnMat = FoamMaterial("M_FX_Churn", new Color(0.93f, 0.98f, 1f, 0.6f));
            // the churn: ragged foam clouds (not round), shoved out by the plunge and stopped short by the water's drag
            fx["FX_Bubbles"] = Particles("FX_Churn", her, new Vector3(0f, 1.1f, 0f), churnMat, ps =>
            {
                var m = ps.main; m.duration = 7f; m.loop = false;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 3.2f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.3f); m.maxParticles = 1400; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f); m.gravityModifier = -0.05f;
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.99f, 1f, 0.6f), new Color(0.72f, 0.86f, 0.94f, 0.3f));
                var e = ps.emission; e.rateOverTime = new ParticleSystem.MinMaxCurve(60f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));   // the struggle's churn, dying away
                e.SetBursts(new[] { new ParticleSystem.Burst(0f, 420), new ParticleSystem.Burst(0.2f, 180) });   // the plunge
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.4f;
                var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 0.3f; lv.dampen = 0.15f;
                var no = ps.noise; no.enabled = true; no.strength = 0.5f; no.frequency = 1.1f; no.scrollSpeed = 0.5f;
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 2.2f));
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.06f), new GradientAlphaKey(0.4f, 0.45f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            });
            // and the jets: thin white streaks of driven water shooting out of the plunge and off her kicks
            fx["FX_ChurnJets"] = Particles("FX_ChurnJets", her, new Vector3(0f, 1.1f, 0f), churnMat, ps =>
            {
                var m = ps.main; m.duration = 4f; m.loop = false;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.9f); m.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f); m.maxParticles = 600; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.startColor = new Color(0.96f, 0.99f, 1f, 0.55f);
                var e = ps.emission; e.rateOverTime = new ParticleSystem.MinMaxCurve(45f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
                e.SetBursts(new[] { new ParticleSystem.Burst(0f, 160) });
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
                var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 0.6f; lv.dampen = 0.08f;
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.12f; r.lengthScale = 2f;
            });
            fx["FX_Current"] = Particles("FX_Current", her, new Vector3(0f, 0.8f, 0f), siltMat, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
                m.maxParticles = 260; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.startColor = new Color(0.2f, 0.24f, 0.2f, 0.4f);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var e = ps.emission; e.rateOverTime = 55f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 2.4f; sh.radiusThickness = 0.3f;
                ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
                v.orbitalZ = new ParticleSystem.MinMaxCurve(1.6f); v.radial = new ParticleSystem.MinMaxCurve(-0.35f);
                v.x = new ParticleSystem.MinMaxCurve(0f); v.y = new ParticleSystem.MinMaxCurve(0f); v.z = new ParticleSystem.MinMaxCurve(-1.2f);
                FadeInOut(ps, 0.4f);
            });

            // Gulls over the water in shots 1–2.
            var gulls = Group(parent, "FX_Gulls");
            gulls.gameObject.SetActive(false);
            for (int i = 0; i < 5; i++)
            {
                GameObject g = Bird(gulls, $"Bird_{i + 1}", i, 3.4f) ?? Gull(gulls, $"Gull_{i + 1}");
                g.AddComponent<GullFlight>().EditorSetup(new Vector3(-6f + i * 5f, 13f + i * 1.6f, 14f + i * 9f), 16f + i * 5f, i % 2 == 0 ? 10f : -8f, i * 90f);
            }
            fx["FX_Gulls"] = gulls.gameObject;
            // a flock wheeling round the island on the horizon (shots 1–5): big enough to read at ~600 m
            var flock = Group(parent, "FX_IslandBirds");
            flock.gameObject.SetActive(false);
            Vector3 island = new Vector3(-40f, 0f, 620f);
            for (int i = 0; i < 14; i++)
            {
                GameObject g = Bird(flock, $"IslandBird_{i + 1}", i + 2, 32f + (i % 4) * 4f) ?? Gull(flock, $"IslandGull_{i + 1}");   // ~10 m: a cheat, so they read as birds, not specks, at ~650 m
                float r = 30f + (i * 37 % 55), y = 18f + (i * 23 % 40);   // low round the island's spire
                g.AddComponent<GullFlight>().EditorSetup(island + new Vector3((i % 3 - 1) * 12f, y, (i % 2) * 15f), r, (i % 3 == 0 ? -1f : 1f) * (7f + (i % 4) * 1.5f), i * 47f);
            }
            fx["FX_IslandBirds"] = flock.gameObject;

            foreach (var kv in fx) if (kv.Value != null && kv.Key != "FX_Gulls" && kv.Key != "FX_IslandBirds") kv.Value.SetActive(false);
            return fx;
        }

        /// <summary>A looping particle system (configure fills it in); off until its activation track turns it on.</summary>
        private static GameObject Particles(string name, Transform parent, Vector3 localPos, Material mat, System.Action<ParticleSystem> configure)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.GetComponent<ParticleSystem>();
            var m = ps.main; m.playOnAwake = true; m.loop = true; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            configure(ps);
            return go;
        }

        /// <summary>A one-off burst (plays once as it switches on).</summary>
        private static GameObject Burst(string name, Transform parent, Vector3 localPos, Material mat, int count, Vector2 speed, float life, Vector2 size, float gravity,
                                        Quaternion rotation, float coneAngle, Color? colour = null)
        {
            return Particles(name, parent, localPos, mat, ps =>
            {
                var m = ps.main; m.loop = false; m.duration = 0.5f; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
                m.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y); m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
                m.gravityModifier = gravity; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = count;
                m.startColor = colour ?? new Color(1f, 1f, 1f, 0.85f);
                var e = ps.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = coneAngle; sh.radius = 0.4f;
                ps.transform.localRotation = rotation;
                FadeInOut(ps, 0.1f);
            });
        }

        private static void FadeInOut(ParticleSystem ps, float fadeIn)
        {
            var c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, Mathf.Clamp(fadeIn, 0.01f, 0.5f)), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            c.color = new ParticleSystem.MinMaxGradient(g);
        }

        /// <summary>A soft round particle texture (made once) on a URP particle material.</summary>
        /// <summary>
        /// A particle material with a ragged foam texture (a soft blot broken up by noise: churned, aerated water), so
        /// the churn reads as foam, not as round bubbles.
        /// </summary>
        private static Material FoamMaterial(string name, Color tint)
        {
            Material mat = FxMaterial(name, tint, additive: false);
            string texPath = FxFolder + "/T_FX_Foam.png";
            if (!File.Exists(texPath))
            {
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                        float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                        float noise = 0f, amp = 0.5f, f = 3f;
                        for (int o = 0; o < 4; o++) { noise += amp * Mathf.PerlinNoise(u * f + 13.7f * o, v * f + 7.1f * o); amp *= 0.5f; f *= 2.1f; }
                        float a = Mathf.Clamp01(1f - d) * Mathf.Clamp01((noise - 0.38f) * 3.2f);
                        a = a * a * (3f - 2f * a);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material FxMaterial(string name, Color tint, bool additive)
        {
            Directory.CreateDirectory(FxFolder);
            string texPath = FxFolder + "/T_FX_SoftDot.png";
            if (!File.Exists(texPath))
            {
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                        float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            string path = $"{FxFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>The storm sea: the same wave, darker and greyer, less glossy.</summary>
        private static Material StormSeaMaterial() => WaterMaterial("M_StylizedWater_Storm", storm: true, queue: 3000);   // dark, rough, foamy

        /// <summary>A gull: a small body and two flat wings ("Wing_L" / "Wing_R") that GullFlight flaps.</summary>
        private const string BirdModelPath = "Assets/Lalim/Models/Cutscene/Birds/bird.fbx";

        /// <summary>
        /// One bird from the user's bird.fbx (a set of five, each its own armature + mesh, one looping flap clip): the
        /// variant'th is kept, the rest removed, and the whole is scaled (the model is ~0.3 m long; its head points +Z).
        /// </summary>
        private static GameObject Bird(Transform parent, string name, int variant, float scale)
        {
            var mi = AssetImporter.GetAtPath(BirdModelPath) as ModelImporter;
            if (mi == null) return null;
            if (mi.animationType != ModelImporterAnimationType.Legacy)
            {
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.importAnimation = true;
                var clips = mi.defaultClipAnimations;
                foreach (var c in clips) c.wrapMode = WrapMode.Loop;
                mi.clipAnimations = clips;
                mi.SaveAndReimport();
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BirdModelPath);
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.SetParent(parent, false);
            string suffix = (variant % 5) == 0 ? "" : $".{variant % 5:000}";
            var kill = new List<GameObject>();
            foreach (Transform t in go.transform) if (t.name != "Armature" + suffix && t.name != "Plane" + suffix) kill.Add(t.gameObject);
            foreach (GameObject k in kill) Object.DestroyImmediate(k);
            Transform arm = go.transform.Find("Armature" + suffix);
            Vector3 offset = arm != null ? arm.localPosition : Vector3.zero;
            foreach (Transform t in go.transform) t.localPosition -= offset;   // the kept bird (its rig and its mesh) at the root
            go.transform.localScale = Vector3.one * scale;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = true;   // circling far from its bind pose: never cull it by stale bounds
                smr.shadowCastingMode = ShadowCastingMode.Off;
            }
            var anim = go.GetComponent<Animation>();
            if (anim != null) { anim.playAutomatically = true; anim.wrapMode = WrapMode.Loop; anim.cullingType = AnimationCullingType.AlwaysAnimate; }
            return go;
        }

        private static GameObject Gull(Transform parent, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Box(root.transform, "Body", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.12f, 0.22f, 0.12f), "Silhouette").transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            foreach (string side in new[] { "Wing_L", "Wing_R" })
            {
                var wing = new GameObject(side);
                wing.transform.SetParent(root.transform, false);
                float s = side == "Wing_L" ? -1f : 1f;
                var blade = Box(wing.transform, "Blade", PrimitiveType.Cube, new Vector3(s * 0.38f, 0f, -0.03f), new Vector3(0.75f, 0.015f, 0.18f), "Silhouette");
                blade.transform.localRotation = Quaternion.Euler(0f, s * -12f, 0f);
            }
            foreach (Collider c in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            return root;
        }
    }
}
