// A panorama "sky" for the dome around the camera (UnderwaterSky.cs): a 360° latitude-longitude image
// (the Realm of Maguayan's coral reef), faded into the current fog colour toward and below the horizon,
// so fogged-out geometry melts into it instead of meeting the picture in a hard line. Like the
// procedural Lalim/Underwater Sky, it follows the live fog colour.
Shader "Lalim/Underwater Panorama Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Panorama (latitude-longitude)", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Exposure ("Exposure", Range(0, 3)) = 1
        _Rotation ("Rotation (degrees)", Range(0, 360)) = 0
        _FadeStart ("Fog fade starts (elevation, -1..1)", Range(-1, 1)) = -0.05
        _FadeEnd ("Fog fade ends (elevation, -1..1)", Range(-1, 1)) = 0.3
        _FogAbove ("Fog left above the fade", Range(0, 1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Skybox" }
        Pass
        {
            Name "Sky"
            ZWrite Off
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Exposure;
                float _Rotation;
                half _FadeStart;
                half _FadeEnd;
                half _FogAbove;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.positionWS - _WorldSpaceCameraPos);
                float2 uv;
                uv.x = frac(atan2(d.x, d.z) * (0.5 / PI) + 0.5 + _Rotation / 360.0);
                uv.y = asin(clamp(d.y, -1.0, 1.0)) / PI + 0.5;
                // No mips and LOD 0: the wrap seam at uv.x = 0/1 would otherwise pick a tiny mip.
                half3 pano = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb * _Tint.rgb * _Exposure;

                half3 fog = unity_FogColor.rgb;
                half fogMix = lerp(1.0, _FogAbove, smoothstep(_FadeStart, _FadeEnd, d.y));
                return half4(lerp(pano, fog, fogMix), 1);
            }
            ENDHLSL
        }
    }
}
