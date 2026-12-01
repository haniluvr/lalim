// Soft additive light for the teleport effect (TeleportBeamVfx.cs): the light column, its glow sleeve
// and the disc at its foot. Cylinders fade out toward the top (uv.y 0 at the foot, 1 at the top), with
// streaks drifting up near the top; the disc (_Radial 1) fades out from its centre (uv 0.5, 0.5).
// _Edge brightens the faces seen edge-on, so a sleeve reads as a glass tube of light; _Soft does the
// opposite (fades them), so a shaft of light has soft sides (the god rays in Maguayan's dome).
// Additive, no depth write, both sides; in fog it fades to nothing instead of glowing through it.
Shader "Lalim/Additive Beam"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.75, 0.85, 1, 1)
        _Intensity ("Intensity (set by script)", Range(0, 8)) = 1
        _FadeTop ("Fade toward the top (power)", Range(0.1, 8)) = 1.5
        _FadeBottom ("Soft foot (0..0.5 of the height)", Range(0, 0.5)) = 0.02
        _Streaks ("Streaks near the top", Range(0, 1)) = 0.5
        _StreakSpeed ("Streak speed", Float) = 0.6
        _Edge ("Edge glow", Range(0, 2)) = 0.4
        _Soft ("Soft sides (fade the faces seen edge-on, power)", Range(0, 4)) = 0
        [Toggle] _Radial ("Radial (a disc)", Float) = 0
        _RadialSoft ("Disc edge softness", Range(0.01, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Beam"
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
                half _FadeTop;
                half _FadeBottom;
                half _Streaks;
                float _StreakSpeed;
                half _Edge;
                half _Soft;
                half _Radial;
                half _RadialSoft;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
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
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = input.uv;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.viewWS = GetWorldSpaceViewDir(ws);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float Hash(float n) { return frac(sin(n) * 43758.5453); }

            half4 frag(Varyings i) : SV_Target
            {
                half a;
                if (_Radial > 0.5)
                {
                    half r = length(i.uv - 0.5) * 2.0;
                    a = saturate((1.0 - r) / _RadialSoft);
                    a *= 0.55 + 0.45 * (1.0 - r);
                }
                else
                {
                    half v = i.uv.y;
                    a = pow(saturate(1.0 - v), _FadeTop);
                    a *= saturate(v / max(_FadeBottom, 1e-3));
                    // Streaks: thin vertical bands of light drifting up, strongest near the top.
                    float column = floor(i.uv.x * 48.0);
                    float s = frac(v * (1.5 + Hash(column) * 2.0) - _Time.y * _StreakSpeed * (0.6 + Hash(column + 7.0)));
                    half streak = smoothstep(0.0, 0.2, s) * smoothstep(0.6, 0.2, s);
                    half top = smoothstep(0.35, 0.95, v);
                    a = lerp(a, max(a, streak * (1.0 - v) * 1.5), _Streaks * top);
                    half facing = abs(dot(normalize(i.normalWS), normalize(i.viewWS)));
                    a *= 1.0 + _Edge * (1.0 - facing);
                    a *= pow(max(facing, 1e-3), _Soft);
                }
                half3 c = _Color.rgb * (a * _Intensity);
                c = MixFogColor(c, half3(0, 0, 0), i.fogFactor);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
