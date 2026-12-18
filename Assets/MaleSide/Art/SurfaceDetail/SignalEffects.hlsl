#ifndef MALESIDE_SIGNAL_EFFECTS_INCLUDED
#define MALESIDE_SIGNAL_EFFECTS_INCLUDED

float MaleSideSignalRandom(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

void CCTVSignal_float(float4 Color, float2 UV, float Time, out float3 Result)
{
    float luma = dot(max(Color.rgb, 0.0), float3(0.2126, 0.7152, 0.0722));
    float gain = saturate(pow(luma, 0.48) * 2.6);
    float contrast = saturate((gain - 0.16) * 1.3);
    float grain = (MaleSideSignalRandom(floor(UV * float2(420, 240)) + floor(Time * 19)) - 0.5) * 0.13;
    float scan = 0.90 + 0.10 * sin(UV.y * 1100.0);
    float tone = saturate(contrast * scan + grain + 0.015);
    Result = tone.xxx;
}

void DeathSignal_float(float2 UV, float Time, out float3 Result)
{
    float frame = floor(Time * 25.0);
    float2 cell = floor(UV * float2(320.0, 180.0));
    float pixel = MaleSideSignalRandom(cell + float2(frame * 11.0, frame * 7.0));
    float row = MaleSideSignalRandom(float2(floor(UV.y * 65.0), frame));
    float band = step(0.88, row);
    float value = saturate(pow(pixel, 1.8) * 0.88 + band * 0.24);
    Result = value.xxx;
}

#endif
