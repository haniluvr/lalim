// The Waterline reef's background sphere (the blue "sky" round the reef in the original scene):
// seen from inside (its back faces), unlit, by world height:
//  - under the water's surface (_WaterLevel) it is the sea: deep navy at the bottom to a lighter blue just
//    under the surface, the same in every branch;
//  - above the surface it is the sky: _Low at the horizon, _Mid at _MidPoint, _High at the top. Only this part
//    changes with the branch (dusk, full moon, dawn: set per branch through a property block).
// Drawn without depth, like a sky: the underwater depth fog leaves it alone (it skips pixels with no depth),
// so it keeps its own colours behind the reef. It goes first in the transparent queue, after the opaques: with
// depth priming (the higher quality levels) the opaque pass only draws what the depth prepass saw, and a
// depth-less backdrop would vanish there.
Shader "Lalim/Gradient Dome"
{
    Properties
    {
        _Low ("Sky at the horizon", Color) = (0.03, 0.09, 0.22, 1)
        _Mid ("Sky in the middle", Color) = (0.06, 0.22, 0.45, 1)
        _High ("Sky at the top", Color) = (0.17, 0.45, 0.72, 1)
        _MidPoint ("Sky middle at (0 surface .. 1 top)", Range(0.05, 0.95)) = 0.45
        _WaterDeep ("Sea at the bottom", Color) = (0.01, 0.04, 0.12, 1)
        _WaterShallow ("Sea under the surface", Color) = (0.07, 0.27, 0.5, 1)
        _WaterLevel ("World height of the water's surface", Float) = 0
        _Bottom ("World height of the bottom", Float) = -1
        _Top ("World height of the top", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Transparent-499" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Skybox" }
        Pass
        {
            Name "Dome"
            Cull Off   // seen from inside (the mesh's own facing doesn't matter)
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Low;
                half4 _Mid;
                half4 _High;
                half _MidPoint;
                half4 _WaterDeep;
                half4 _WaterShallow;
                float _WaterLevel;
                float _Bottom;
                float _Top;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float h : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.h = TransformObjectToWorld(input.positionOS.xyz).y;   // world height: the same whether or not it is static-batched
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 c;
                if (i.h < _WaterLevel)
                {
                    half t = saturate((i.h - _Bottom) / max(_WaterLevel - _Bottom, 1e-4));
                    c = lerp(_WaterDeep.rgb, _WaterShallow.rgb, t * t * (3 - 2 * t));
                }
                else
                {
                    half t = saturate((i.h - _WaterLevel) / max(_Top - _WaterLevel, 1e-4));
                    c = t < _MidPoint ? lerp(_Low.rgb, _Mid.rgb, t / _MidPoint) : lerp(_Mid.rgb, _High.rgb, (t - _MidPoint) / (1 - _MidPoint));
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
