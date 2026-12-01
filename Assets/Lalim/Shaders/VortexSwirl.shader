// The Maguayan portal vortex (MaguayanVortex.cs): the galaxy swirl texture laid on the funnel twice,
// each copy turned around the texture's centre by its own angle. The angles are fed by the script and
// only ever grow, so the spin never jumps or restarts: it loops seamlessly at any speed.
// Unlit and opaque (a hole into the sea floor); the texture's black edges read as the hole's rim.
Shader "Lalim/Vortex Swirl"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Swirl texture (centred)", 2D) = "black" {}
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Exposure ("Exposure", Range(0, 4)) = 1.3
        _AngleA ("Layer A angle (radians, set by script)", Float) = 0
        _AngleB ("Layer B angle (radians, set by script)", Float) = 0
        _LayerB ("Layer B strength", Range(0, 1)) = 0.6
        _Open ("Open (0 = dark hole, 1 = fully lit)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Vortex"
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Exposure;
                float _AngleA;
                float _AngleB;
                half _LayerB;
                half _Open;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half fogFactor : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float2 Turn(float2 uv, float a)
            {
                float2 c = uv - 0.5;
                float s = sin(a), k = cos(a);
                return float2(c.x * k - c.y * s, c.x * s + c.y * k) + 0.5;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, Turn(i.uv, _AngleA)).rgb;
                half3 b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, Turn(i.uv, _AngleB)).rgb;
                half3 c = (a + b * _LayerB) / (1.0 + 0.5 * _LayerB);
                c *= _Tint.rgb * _Exposure * _Open;
                c = MixFog(c, i.fogFactor);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
