Shader "Hidden/MaleSide/DeathSignal"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SignalEffects.hlsl"

            float _SignalTime;

            float4 frag(v2f_img input) : SV_Target
            {
                float3 noise;
                DeathSignal_float(input.uv, _SignalTime, noise);
                return float4(noise, 1);
            }
            ENDCG
        }
    }
}
