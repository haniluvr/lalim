// The sea seen from above (the intro cutscene's ocean round the boat and out to the horizon), in the look of a
// stylized "easy water": clear turquoise where it is shallow against something (the hull, rocks) going to deep
// teal-blue, wavy bright caustic lines drifting over it, ripples from two scrolling normal maps, white foam where
// it meets anything solid and on the wave crests, sharp sun glints, and the sky reflected at grazing angles.
//  - Depth effects (shallow colour, contact foam) need the camera's depth texture; with _UseDepth = 0 the water
//    is treated as deep everywhere and only the crest foam, caustics, glints and reflection remain.
//  - The mesh moves on the CPU (WaveCachePlayer), so the crest foam reads its height above the object's origin.
//  - Colours mix with URP fog, so the storm's and night's fog dims it with the rest of the scene.
Shader "Lalim/Stylized Water"
{
    Properties
    {
        [Header(Colour)]
        _ShallowColor ("Shallow", Color) = (0.22, 0.82, 0.78, 1)
        _DeepColor ("Deep", Color) = (0.03, 0.30, 0.42, 1)
        _HorizonColor ("Grazing / horizon tint", Color) = (0.55, 0.85, 0.92, 1)
        _DepthRange ("Shallow to deep over (m)", Range(0.1, 20)) = 3
        _ShallowAlpha ("Opacity where shallow", Range(0, 1)) = 0.55

        [Header(Ripples)]
        [Normal] _NormalMap ("Ripple normals", 2D) = "bump" {}
        _Tiling ("Ripple size (world tiling)", Range(0.005, 1)) = 0.12
        _WaveSpeed ("Ripple drift", Range(0, 0.5)) = 0.04
        _RippleStrength ("Ripple strength", Range(0, 2)) = 0.7
        _DetailFade ("Ripples and caustics fade out by (m)", Range(10, 600)) = 160
        _Variation ("Broad light/dark variation", Range(0, 1)) = 0.25

        [Header(Caustics)]
        _CausticColor ("Caustic lines", Color) = (0.85, 1, 0.98, 1)
        _CausticStrength ("Caustic strength", Range(0, 2)) = 0.55
        _CausticScale ("Caustic size (world tiling)", Range(0.01, 1)) = 0.16
        _CausticSharpness ("Caustic line thinness", Range(1, 12)) = 5
        _CausticDeepFade ("Caustics left in deep water", Range(0, 1)) = 0.35

        [Header(Foam)]
        _FoamColor ("Foam", Color) = (0.96, 0.99, 1, 1)
        _FoamWidth ("Contact foam width (m)", Range(0, 3)) = 0.6
        _FoamBreakup ("Foam breakup", Range(0, 1)) = 0.55
        _CrestHeight ("Crest foam from (m above origin)", Float) = 0.25
        _CrestSoftness ("Crest foam softness (m)", Range(0.01, 2)) = 0.35
        _CrestStrength ("Crest foam strength", Range(0, 1)) = 0.6

        [Header(Light)]
        _GlintColor ("Sun glints", Color) = (1, 0.98, 0.9, 1)
        _GlintStrength ("Glint strength", Range(0, 10)) = 3
        _GlintSharpness ("Glint sharpness", Range(8, 4096)) = 900
        _Sheen ("Low-sun sheen along the sun's path", Range(0, 2)) = 0.6
        _ReflectionStrength ("Sky reflection", Range(0, 1)) = 0.55
        _Lit ("Lit by the sun (0 = flat colour)", Range(0, 1)) = 0.6

        [Toggle] _UseDepth ("Use camera depth (shallows, contact foam)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "StylizedWater"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "StylizedWaterNodes.hlsl"   // the same maths as the Shader Graph nodes (Lalim/Water)

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _NormalMap_ST;
                half4 _ShallowColor, _DeepColor, _HorizonColor;
                float _DepthRange; half _ShallowAlpha;
                float _Tiling, _WaveSpeed; half _RippleStrength; float _DetailFade; half _Variation;
                half4 _CausticColor; half _CausticStrength; float _CausticScale; half _CausticSharpness, _CausticDeepFade;
                half4 _FoamColor; float _FoamWidth; half _FoamBreakup; float _CrestHeight, _CrestSoftness; half _CrestStrength;
                half4 _GlintColor; half _GlintStrength, _GlintSharpness, _Sheen, _ReflectionStrength, _Lit;
                half _UseDepth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float height : TEXCOORD3;
                half fog : TEXCOORD4;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.screenPos = ComputeScreenPos(p.positionCS);
                o.height = p.positionWS.y - TransformObjectToWorld(float3(0, 0, 0)).y;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half3 Ripple(float2 uv)
            {
                return UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv));
            }

            half4 frag (Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 xz = i.positionWS.xz;

                // ripples: two layers drifting across each other, on top of the moving mesh's own normal
                // far off the detail would alias into a grid: it fades with distance
                float dist = distance(_WorldSpaceCameraPos.xyz, i.positionWS);
                half detail = 1.0 - smoothstep(_DetailFade * 0.25, _DetailFade, dist);
                const float2x2 rot = float2x2(0.799, -0.602, 0.602, 0.799);   // 37°: the layers' tiles never line up
                float2 uvA = xz * _Tiling + float2(t * _WaveSpeed, t * _WaveSpeed * 0.6);
                float2 uvB = mul(rot, xz) * _Tiling * 1.73 + float2(-t * _WaveSpeed * 0.8, t * _WaveSpeed * 1.1);
                half3 rA = Ripple(uvA), rB = Ripple(uvB);
                half3 rM = Ripple(mul(transpose(rot), xz) * _Tiling * 0.11 + t * _WaveSpeed * 0.15);   // broad swells of light and dark
                half2 slope = (rA.xy + rB.xy) * _RippleStrength * lerp(0.12, 1.0, detail) + rM.xy * 0.25;
                float3 n = normalize(normalize(i.normalWS) + float3(slope.x, 0, slope.y));

                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                half NdotV = saturate(dot(n, V));

                // how deep the water is here along the view (0 = touching something, 1 = deep)
                float deep = 1.0;
                float depthBelow = 1e4;   // how far under the surface the solid thing behind this pixel is
                if (_UseDepth > 0.5)
                {
                    float2 suv = i.screenPos.xy / i.screenPos.w;
                    float scene = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                    float diff = max(0.0, scene - i.screenPos.w);
                    deep = saturate(diff / _DepthRange);
                    depthBelow = diff;
                }

                half3 col = LalimWaterDepthColor(_ShallowColor.rgb, _DeepColor.rgb, deep);
                col *= 1.0 + (rM.x + rM.y) * _Variation;

                // caustic lines: where two warped ripple fields cross, thin bright wavy bands (stronger in the shallows)
                float2 cuv = xz * _CausticScale;
                half3 cA = Ripple(cuv + float2(t * 0.03, -t * 0.02) + rA.xy * 0.08);
                half3 cB = Ripple(cuv * 1.3 + float2(-t * 0.025, t * 0.035) + rB.xy * 0.08);
                half caustic = LalimWaterCaustics(cA.xy, cB.xy, _CausticSharpness, _CausticStrength * lerp(1.0, _CausticDeepFade, deep), detail);
                col += _CausticColor.rgb * caustic;

                // lit by the sun (soft), plus the ambient light
                Light sun = GetMainLight();
                half NdotL = saturate(dot(n, sun.direction));
                half3 lit = col * (sun.color * (0.55 + 0.45 * NdotL) + SampleSH(n) * 0.6);
                col = lerp(col, lit, _Lit);

                // the sky at grazing angles
                half fres = pow(1.0 - NdotV, 4.0);
                half3 refl = GlossyEnvironmentReflection(reflect(-V, n), 0.08, 1.0);
                col = lerp(col, lerp(_HorizonColor.rgb, refl, 0.5), fres * _ReflectionStrength);

                // foam: against the hull / rocks, and on the wave crests; broken up by the ripple field
                half breakup = saturate(0.5 + (rA.x - rB.y) * 1.5);
                half foamContact = LalimWaterContactFoam(depthBelow, _FoamWidth, breakup, _FoamBreakup);
                half crest = smoothstep(_CrestHeight, _CrestHeight + _CrestSoftness, i.height) * _CrestStrength;
                half foamCrest = saturate((crest - breakup * _FoamBreakup * 0.6) * 2.5);
                half foam = saturate(foamContact + foamCrest);
                col = lerp(col, _FoamColor.rgb * (0.7 + 0.3 * sun.color), foam);

                // sun glints on the ripples
                half glint = LalimWaterSunGlitter(n, V, sun.direction, _GlintSharpness, _Sheen) * _GlintStrength * (1.0 - foam);
                col += _GlintColor.rgb * sun.color * glint;

                half alpha = saturate(lerp(_ShallowAlpha, 1.0, deep) + foam + fres * 0.3);
                col = MixFog(col, i.fog);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
