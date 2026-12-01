// Draws one tile of moving caustics (the bright, wobbling light lines that surface waves focus onto the
// seabed) into the render texture that SeabedCaustics hangs on the sun as its light cookie.
//
// Same recipe as the Low Poly Ocean pack's caustics (FIUtils.cginc GetCaustics): three layers of the pack's
// caustics texture, each warped by its flow map and scrolling at its own speed, combined as
// (layer1 + layer2) * layer3, so the lines cross, merge and split as they drift. Scales are whole numbers
// of repeats per tile, so the tile wraps seamlessly across the seabed.
//
// Output (red channel, half float): _Base + _Gain * caustics. 1 is plain sunlight; above 1 is a bright line.
Shader "Hidden/Lalim/Caustics Cookie"
{
    Properties
    {
        _CausticsTex ("Caustics", 2D) = "black" {}
        _FlowTex ("Flow map", 2D) = "gray" {}
        _Scales ("Layer repeats per tile (xyz)", Vector) = (2, 3, 4, 0)
        _FlowScales ("Flow map repeats per tile (xyz)", Vector) = (2, 3, 4, 0)
        _Speeds ("Layer speeds, texture tiles per second (xyz)", Vector) = (0.05, 0.075, 0.1, 0)
        _FlowIntensity ("Flow warp", Float) = 0.3
        _Base ("Light between the lines", Float) = 0.65
        _Gain ("Line brightness", Float) = 2.4
        _TileMeters ("Metres per tile", Float) = 20
        _Time2 ("Time (seconds)", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _CausticsTex, _FlowTex;
            float4 _Scales, _FlowScales, _Speeds;
            float _FlowIntensity, _Base, _Gain, _TileMeters, _Time2;

            // One layer: warp by the flow map (centred, so it wraps), then scroll along its own heading.
            // The warp is as strong as the pack's: _FlowIntensity of a texture repeat per metre of scale.
            float Layer(float2 uv, float scale, float flowScale, float speed, float2 heading, float seed)
            {
                float2 flow = tex2D(_FlowTex, uv * flowScale).rg - 0.5;
                float2 p = uv * scale + flow * (_FlowIntensity * scale / _TileMeters) + heading * (_Time2 * speed) + seed;
                float v = tex2D(_CausticsTex, p).r;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                v = LinearToGammaSpaceExact(v);   // the texture is authored as gamma values
                #endif
                return v;
            }

            float4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float a = Layer(uv, _Scales.x, _FlowScales.x, _Speeds.x, float2( 0.80,  0.60), 0.1);
                float b = Layer(uv, _Scales.y, _FlowScales.y, _Speeds.y, float2(-0.70,  0.71), 0.2);
                float c = Layer(uv, _Scales.z, _FlowScales.z, _Speeds.z, float2( 0.28, -0.96), 0.3);
                float caustics = (a + b) * c;
                return float4(_Base + _Gain * caustics, 0, 0, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
