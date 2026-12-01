// A spirit that changes from dark to white (Yúmud in Level 3): the same textures shown as a
// darkened violet-black version at _Transform 0 and a desaturated white one at 1, matching the
// SpiritTransform node group in yumud.blend. Mostly self-lit like SpiritGlow, with a little of the
// main light and ambient so she sits in the scene, a fresnel rim, and emission that keeps the eyes
// and heart glowing while she is dark. One value, set per renderer by YumudTransformation.
Shader "Lalim/SpiritTransform"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _AlphaMap ("Opacity", 2D) = "white" {}
        [Toggle] _AlphaFromA ("Opacity In Alpha Channel", Float) = 0
        _AlphaScale ("Opacity Scale", Float) = 1
        _DarkOpacity ("Extra Opacity While Dark", Float) = 1
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0
        _EmissionMap ("Emission", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (1, 1, 1, 1)
        _EmissionStrength ("Emission Strength", Float) = 0

        _Transform ("Transform (0 dark, 1 white)", Range(0, 1)) = 0
        _DarkTint ("Dark Tint", Color) = (0.42, 0.30, 0.62, 1)
        _BaseDark ("Base Dark Level", Range(0, 1)) = 0.1
        _BaseWhite ("Base White Level", Range(0, 1)) = 0.55
        _EmisDark ("Emission Dark Level", Range(0, 1)) = 0.12
        _EmisWhite ("Emission White Level", Range(0, 1)) = 0
        _SelfLit ("Self Lit", Range(0, 1)) = 0.6

        [HDR] _RimColor ("Rim Color", Color) = (0.9, 1.1, 1.3, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.5

        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _AlphaFromA;
            half _AlphaScale;
            half _DarkOpacity;
            half _Cutoff;
            half4 _EmissionColor;
            half _EmissionStrength;
            half _Transform;
            half4 _DarkTint;
            half _BaseDark;
            half _BaseWhite;
            half _EmisDark;
            half _EmisWhite;
            half _SelfLit;
            half4 _RimColor;
            half _RimPower;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_AlphaMap); SAMPLER(sampler_AlphaMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

        // dark: the texture's brightness, darkened and tinted violet; white: the same brightness lifted toward white
        half3 SpiritBlend(half3 c, half darkLevel, half whiteLevel)
        {
            half l = dot(c, half3(0.2126, 0.7152, 0.0722));
            half3 dark = l * darkLevel * _DarkTint.rgb;
            half white = l + (1.0 - l) * whiteLevel;
            return lerp(dark, white.xxx, _Transform);
        }

        half SpiritAlpha(float2 uv)
        {
            half4 a = SAMPLE_TEXTURE2D(_AlphaMap, sampler_AlphaMap, uv);
            // the source opacity maps are faint: Blender multiplies them (x4 body, x2.5 hair and wings) and clamps
            // while dark she reads as solid near-black, then thins back to her translucent white look
            half scale = _AlphaScale * lerp(_DarkOpacity, 1.0, _Transform);
            return saturate((_AlphaFromA > 0.5 ? a.a : a.r) * scale) * _BaseColor.a;
        }
        ENDHLSL

        Pass
        {
            Name "SpiritTransformForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, half facing : VFACE) : SV_Target
            {
                half alpha = SpiritAlpha(i.uv);
                clip(alpha - _Cutoff);

                float3 n = normalize(i.normalWS) * (facing > 0 ? 1.0 : -1.0);
                float3 v = normalize(i.viewWS);
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 albedo = SpiritBlend(tex, _BaseDark, _BaseWhite);

                Light sun = GetMainLight();
                half3 lit = SampleSH(n) + sun.color * saturate(dot(n, sun.direction));
                half3 color = albedo * lerp(lit, 1.0.xxx, _SelfLit);

                half3 emis = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
                color += SpiritBlend(emis, _EmisDark, _EmisWhite) * _EmissionStrength;

                half fresnel = pow(1.0 - saturate(abs(dot(n, v))), _RimPower);
                color += _RimColor.rgb * fresnel * lerp(0.25, 1.0, _Transform) * lerp(_DarkTint.rgb, 1.0.xxx, _Transform);

                // Fog dims her with distance like everything underwater, but less, so the spirit stays readable.
                color = lerp(color, MixFog(color, i.fogFactor), 0.5);
                return half4(color, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half frag(Varyings i) : SV_Target
            {
                clip(SpiritAlpha(i.uv) - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
