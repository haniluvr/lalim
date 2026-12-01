// See-through version of Lalim/SpiritGlow, for glassy jelly parts (Manunubo's tendrils): the same
// self-lit texture and fresnel rim, but mostly clear where the surface faces the camera and firm
// along the silhouette, with a glossy highlight from the main light. Same _BaseColor / _RimColor as
// SpiritGlow, so scripts that dim and brighten the glow (ManunuboWisp) work unchanged. Unlit,
// alpha-blended, both sides drawn so tendrils behind tendrils show through. Cheap enough for phones.
Shader "Lalim/SpiritGlowGlass"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        [HDR] _BaseColor ("Glow Color", Color) = (1.4, 1.4, 1.4, 1)
        [HDR] _RimColor ("Rim Color", Color) = (0.8, 1.7, 2.3, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.2
        _AlphaCenter ("Opacity Facing Camera", Range(0, 1)) = 0.25
        _AlphaEdge ("Opacity At Edges", Range(0, 1)) = 0.95
        _EdgePower ("Edge Sharpness", Range(0.5, 6)) = 1.6
        [HDR] _GlossColor ("Highlight Color", Color) = (1.2, 1.4, 1.6, 1)
        _Gloss ("Highlight Tightness", Range(8, 256)) = 90
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _RimColor;
            half _RimPower;
            half _AlphaCenter;
            half _AlphaEdge;
            half _EdgePower;
            half4 _GlossColor;
            half _Gloss;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "SpiritGlowGlassForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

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
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float3 n = normalize(i.normalWS) * (facing > 0 ? 1.0 : -1.0);   // inner side faces the camera too
                float3 v = normalize(i.viewWS);
                half facingCam = saturate(dot(n, v));
                half fresnel = pow(1.0 - facingCam, _RimPower);
                half edge = smoothstep(0.0, 1.0, pow(1.0 - facingCam, _EdgePower));

                // A glossy jelly highlight from the main light.
                Light light = GetMainLight();
                half spec = pow(saturate(dot(n, normalize(light.direction + v))), _Gloss);

                half3 color = tex * _BaseColor.rgb + _RimColor.rgb * fresnel + _GlossColor.rgb * spec;
                color = lerp(color, MixFog(color, i.fogFactor), 0.5);
                half alpha = saturate(lerp(_AlphaCenter, _AlphaEdge, edge) + spec * 0.5) * _BaseColor.a;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
