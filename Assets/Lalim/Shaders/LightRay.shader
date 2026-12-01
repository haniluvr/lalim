// The Waterline reef's light rays (the blend's WL_LightRay planes): soft shafts of sunlight slanting down
// from the surface. The export rewrites their UVs: v runs 0 at a ray's foot to 1 at its top, u across it.
//  - brightest near the top, fading to nothing at the foot and softly at the very top;
//  - soft sides across u, and faces seen edge-on fade (so a flat plane never shows as a hard sheet);
//  - a slow shimmer, as if the waves above were moving the light;
//  - it fades out close to the camera (swimming through a ray doesn't flash the screen) and in fog.
// Additive, no depth write, both sides.
Shader "Lalim/Light Ray"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.75, 0.9, 1, 1)
        _Intensity ("Intensity", Range(0, 4)) = 0.6
        _TopFade ("Soft top (share of the height)", Range(0.01, 0.5)) = 0.08
        _FootPower ("Fade toward the foot (power)", Range(0.2, 6)) = 1.6
        _SidePower ("Soft sides (power)", Range(0.1, 6)) = 1.5
        _EdgeOn ("Fade when seen edge-on (power)", Range(0, 4)) = 1
        _Shimmer ("Shimmer", Range(0, 1)) = 0.35
        _ShimmerSpeed ("Shimmer speed", Float) = 0.5
        _NearFade ("Fade within (metres of the camera)", Range(0.1, 20)) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Ray"
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _TopFade;
                half _FootPower;
                half _SidePower;
                half _EdgeOn;
                half _Shimmer;
                float _ShimmerSpeed;
                half _NearFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = input.uv;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half v = saturate(i.uv.y), u = saturate(i.uv.x);
                half a = pow(v, _FootPower) * saturate((1.0 - v) / _TopFade);
                a *= pow(saturate(sin(u * PI)), _SidePower);
                float3 toCam = _WorldSpaceCameraPos - i.positionWS;
                float dist = length(toCam);
                half facing = abs(dot(normalize(i.normalWS), toCam / max(dist, 1e-4)));
                a *= pow(facing, _EdgeOn);
                a *= saturate(dist / _NearFade);
                float t = _Time.y * _ShimmerSpeed;
                half shimmer = 0.5 + 0.5 * sin(t * 2.3 + i.positionWS.x * 0.35 + i.positionWS.z * 0.21) * sin(t * 1.7 - i.positionWS.z * 0.27 + u * 3.0);
                a *= 1.0 - _Shimmer + _Shimmer * shimmer;
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    a *= ComputeFogIntensity(i.fogFactor);   // (it returns 0 when there is no fog, so only with fog)
                #endif
                return half4(_Color.rgb * (_Intensity * a), 1);
            }
            ENDHLSL
        }
    }
}
