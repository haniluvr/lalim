// The water surface seen from below (the tutorial's WaterSurface plane). The Davis3D pack's own
// "Custom/Water Pro" shader animates its surface with three scrolling normal maps, but it is a
// built-in pipeline shader, so the URP port fell back to a static Lit material. This brings the
// motion back for URP and adds what the pack's Unreal trailer shows from underneath:
//  - Snell's window: looking up, a bright shimmering opening to the sky; past the critical angle
//    the surface mirrors the water below (total internal reflection), which is just the fog colour;
//  - sun glints where the ripples bend the sun towards the camera;
//  - optionally (_FadeEnd > 0), it fades into a far-water colour with distance, so the plane has no edge;
//  - every colour taken from the live fog, so polluted (murky green) water dims it with the rest
//    and clean water turns it bright, and URP fog fades it out with distance.
Shader "Lalim/Water Surface Underside"
{
    Properties
    {
        [Normal] _NormalMap ("Ripple normals (T_Water_N)", 2D) = "bump" {}
        _Tiling ("Ripple size (world tiling)", Range(0.005, 0.5)) = 0.09
        _WaveSpeed ("Wave drift", Range(0, 0.3)) = 0.035
        _DetailSpeed ("Detail drift", Range(0, 0.3)) = 0.06
        _RippleStrength ("Ripple strength", Range(0, 2)) = 0.9
        _SkyColor ("Sky through the surface", Color) = (0.82, 0.98, 1, 1)
        _WindowBrightness ("Window brightness", Range(0, 4)) = 1.25
        _WindowSoftness ("Window edge softness", Range(0.01, 0.5)) = 0.08
        _MirrorDarken ("Mirrored water (share of fog)", Range(0, 1.5)) = 0.85
        _GlintColor ("Sun glint", Color) = (1, 0.98, 0.9, 1)
        _GlintStrength ("Sun glint strength", Range(0, 8)) = 2.5
        _GlintSharpness ("Sun glint sharpness", Range(8, 2048)) = 700
        _Shimmer ("Ripple shimmer", Range(0, 2)) = 1.0
        _Opacity ("Opacity", Range(0, 1)) = 0.92
        _FadeColor ("Far water colour", Color) = (0.07, 0.27, 0.5, 1)
        _FadeStart ("Fade to the far water from (m, across)", Float) = 0
        _FadeEnd ("...fully by (m; 0 = no fade)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "WaterSurfaceUnderside"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _NormalMap_ST;
                float _Tiling;
                float _WaveSpeed;
                float _DetailSpeed;
                half _RippleStrength;
                half4 _SkyColor;
                half _WindowBrightness;
                half _WindowSoftness;
                half _MirrorDarken;
                half4 _GlintColor;
                half _GlintStrength;
                half _GlintSharpness;
                half _Shimmer;
                half _Opacity;
                half4 _FadeColor;
                float _FadeStart;
                float _FadeEnd;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 Ripple(float2 uv)
            {
                return UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv), _RippleStrength);
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Three layers drifting different ways at different sizes, like Water Pro's
                // wave / detail / minute-detail normals; world-space, so the plane's UVs don't matter.
                float2 uv = i.positionWS.xz * _Tiling;
                float t = _Time.y;
                // frac keeps the offsets small (the texture repeats), so they stay smooth however long it has run.
                float wave = frac(t * _WaveSpeed), detail = frac(t * _DetailSpeed), detail2 = frac(t * _DetailSpeed * 0.6);
                half3 n1 = Ripple(uv * 1.2 + float2(wave, 0));
                half3 n2 = Ripple(uv * 1.2 + float2(0, -wave));
                half3 n3 = Ripple(uv * 3.1 + float2(-detail, detail2));
                half2 slope = n1.xy + n2.xy + n3.xy * 0.5;

                // Seen from below the surface normal points down; the ripples tilt it.
                float3 nrm = normalize(float3(slope.x, -1.0, slope.y));
                float3 view = normalize(i.positionWS - _WorldSpaceCameraPos);   // camera → surface (upward)

                half3 fog = unity_FogColor.rgb;
                half lum = max(max(fog.r, fog.g), fog.b);

                // Snell's window: inside the critical angle (cos ≈ 0.66 from straight up) light comes
                // through from the sky; outside it the surface mirrors the water below. Taken from the
                // smooth view angle, nudged only a little by the ripples, so its rim wobbles instead
                // of breaking into hard blobs.
                float cosUp = view.y + dot(slope, view.xz) * 0.08;
                half window = smoothstep(0.66 - _WindowSoftness, 0.66 + _WindowSoftness, cosUp);

                // Facet light: each ripple's slope tilts it towards or away from the light above,
                // the soft light and dark bands seen from underneath. Strongest overhead.
                half facet = saturate(0.5 + dot(slope, float2(0.55, 0.35)) * 0.9);
                half facetLight = lerp(0.6, 1.4, facet);

                // Clean water lets the sky's colour through; murky water keeps its own.
                half3 sky = lerp(fog, _SkyColor.rgb, lerp(0.25, 0.7, saturate(lum * 1.4))) * (lum + 0.15) * _WindowBrightness;
                half3 mirror = lerp(fog, _SkyColor.rgb * lum, 0.25) * _MirrorDarken;
                half3 col = lerp(mirror, sky, window) * lerp(1.0, facetLight, 0.6 + 0.4 * window);

                // Thin bright lines where ripples crest: the moving shimmer.
                half crest = saturate((length(slope) - 0.35) * 2.5);
                col += _SkyColor.rgb * lum * _Shimmer * crest * (0.3 + 0.7 * window);

                // Sun glints: the sun's disc broken up by the ripples.
                Light sun = GetMainLight();
                float3 refracted = refract(view, nrm, 1.33);   // nrm faces the camera; water → air (n1/n2)
                half glint = pow(saturate(dot(normalize(refracted + 1e-4), sun.direction)), _GlintSharpness);
                col += _GlintColor.rgb * sun.color * glint * _GlintStrength * window * (lum + 0.1);

                col = MixFog(col, i.fogFactor);
                // Far off, the surface melts into the water (no hard edge where the plane ends). Off by default.
                if (_FadeEnd > 0)
                    col = lerp(col, _FadeColor.rgb, smoothstep(_FadeStart, _FadeEnd, distance(i.positionWS.xz, _WorldSpaceCameraPos.xz)));
                return half4(col, _Opacity);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
