Shader "MaleSide/CCTV Signal"
{
    Properties
    {
        _MainTex ("Feed", 2D) = "white" {}
        _Grain ("Grain strength", Range(0, 0.2)) = 0.045
        _Distortion ("UV distortion", Range(0, 0.01)) = 0.0012
        _SignalTime ("Signal time", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SignalEffects.hlsl"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Grain, _Distortion, _SignalTime;

            float SignalRandom(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float4 frag(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float frame = floor(_SignalTime * 24.0);
                float row = floor(uv.y * 90.0);
                float jitter = SignalRandom(float2(row, frame)) - 0.5;
                uv.x += _Distortion * (jitter + 0.35 * sin(uv.y * 70.0 + _SignalTime * 4.0));
                uv.y += _Distortion * 0.15 * sin(uv.x * 31.0 + _SignalTime * 3.0);
                float4 color = tex2D(_MainTex, saturate(uv));
                // Blend night vision before grain in the same pass as the normal feed.
                float3 feed;
                CCTVSignal_float(color, uv, _SignalTime, feed);
                color.rgb = feed;
                float2 cell = floor(input.uv * max(_MainTex_TexelSize.zw, float2(960.0, 540.0)));
                float grain = SignalRandom(cell + float2(frame * 11.0, frame * 7.0)) - 0.5;
                // Work in display space so grain remains subtle even in nearly black areas.
                #if !defined(UNITY_COLORSPACE_GAMMA)
                color.rgb = LinearToGammaSpace(color.rgb);
                #endif
                color.rgb = saturate(color.rgb + grain * _Grain);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                color.rgb = GammaToLinearSpace(color.rgb);
                #endif
                return color;
            }
            ENDHLSL
        }
    }
}
