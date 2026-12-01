// A glow that fills an object from the bottom up (the Tubod's crystal drinking in the light, Level 3 Zone 1).
// Drawn over the object as a slightly larger copy of its mesh: additive, no depth write. _Fill 0..1 is the
// level between _MinY and _MaxY (object space); the band at the level is brighter; _Rim brightens the faces
// seen edge-on so the shape reads as glass lit from inside. _Pulse breathes it (set by script).
Shader "Lalim/Fill Glow"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.6, 0.95, 1.2, 1)
        _Fill ("Fill (0..1, set by script)", Range(0, 1)) = 0
        _MinY ("Bottom (object space)", Float) = -1
        _MaxY ("Top (object space)", Float) = 1
        _Edge ("Edge softness (0..1 of the height)", Range(0.01, 0.5)) = 0.08
        _Band ("Bright band at the level", Range(0, 4)) = 1.5
        _Rim ("Rim glow", Range(0, 4)) = 1.2
        _Pulse ("Pulse (set by script)", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "FillGlow"
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Fill;
                float _MinY;
                float _MaxY;
                half _Edge;
                half _Band;
                half _Rim;
                half _Pulse;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float heightOS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.heightOS = saturate((v.positionOS.y - _MinY) / max(1e-4, _MaxY - _MinY));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceNormalizeViewDir(p.positionWS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half below = 1.0h - smoothstep(_Fill - _Edge, _Fill + _Edge * 0.25h, i.heightOS);
                half band = exp(-abs(i.heightOS - _Fill) / max(0.01h, _Edge)) * _Band * step(0.001h, _Fill) * step(_Fill, 0.999h);
                half rim = pow(1.0h - saturate(abs(dot(normalize(i.normalWS), normalize(i.viewWS)))), 2.0h) * _Rim;
                half3 c = _Color.rgb * (below * (0.6h + rim) + band) * _Pulse;
                c = MixFogColor(c, half3(0, 0, 0), i.fogFactor);   // in fog it fades to nothing
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
