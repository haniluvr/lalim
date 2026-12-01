// A fishing net towed through water (the intro's 0C-3): rope strands in one colour, fogged with the scene so the net
// sinks into the murk like everything else, and bent in the vertex stage as it is dragged: the lower a strand hangs
// under the tow corners, the further it trails behind the pull and the more it billows. NetDrag.cs feeds the pull
// (direction and amount, from the net's own motion), so the belly swings back when the tow starts and settles when it stops.
Shader "Lalim/Net Drag"
{
    Properties
    {
        _BaseColor ("Rope Colour", Color) = (0.55, 0.5, 0.33, 1)
        _DeepColor ("Colour Deep In The Belly", Color) = (0.3, 0.3, 0.2, 1)
        _DragDir ("Drag Direction (world, xz)", Vector) = (0, 0, 1, 0)
        _Lag ("Trail Behind (m at the belly)", Float) = 0
        _TopY ("Tow Corners Height (world y)", Float) = 0
        _Depth ("Belly Depth (m)", Float) = 2.5
        _Billow ("Billow (m)", Float) = 0.12
        _BillowSpeed ("Billow Speed", Float) = 2.2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _DeepColor;
                float4 _DragDir;
                float _Lag;
                float _TopY;
                float _Depth;
                float _Billow;
                float _BillowSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; half hang : TEXCOORD0; half fogFactor : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float hang = saturate((_TopY - ws.y) / max(_Depth, 0.01));   // 0 at the tow corners, 1 at the belly
                float2 dir = normalize(_DragDir.xz + float2(1e-5, 0));
                ws.xz -= dir * (hang * hang) * _Lag;                           // the belly trails behind the pull
                float wave = sin(_Time.y * _BillowSpeed + ws.x * 0.7 + ws.z * 0.45);
                ws.y += wave * _Billow * hang;                                 // and billows in the water
                ws.xz += float2(dir.y, -dir.x) * wave * _Billow * 0.5 * hang;
                o.positionCS = TransformWorldToHClip(ws);
                o.hang = hang;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 col = lerp(_BaseColor.rgb, _DeepColor.rgb, i.hang);
                col = MixFog(col, i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
