#ifndef MALESIDE_OFFICE_SIGNAL
#define MALESIDE_OFFICE_SIGNAL

#if defined(SHADERGRAPH_PREVIEW) || !defined(UNIVERSAL_PIPELINE_CORE_INCLUDED)
float3 OfficeFeed(float2 uv) { return float3(uv, 0.08); }
#else
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
float3 OfficeFeed(float2 uv) { return SampleSceneColor(saturate(uv)); }
#endif

float OfficeNoise(float2 cell)
{
    float3 p = frac(cell.xyx * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

void OfficeTiming_float(float Progress, float Rate, out float Pulse, out float Frame, out float Cover)
{
    float distanceToCut = abs(Progress - 0.5);
    Pulse = 1 - smoothstep(0.06, 0.5, distanceToCut);
    Frame = floor(Progress * Rate);
    Cover = 1 - smoothstep(0.065, 0.145, distanceToCut);
}

void OfficeSignal_float(float4 Screen, float Pulse, float Frame, float Cover, float Mode, float Tear, out float3 RGB)
{
    float2 uv = Screen.xy;
    float2 center = uv - float2(0.59, 0.5);
    float row = OfficeNoise(float2(floor(uv.y * 41), Frame)) - 0.5;
    float lineNoise = OfficeNoise(float2(floor(uv.y * 475), Frame)) - 0.5;
    float grain = OfficeNoise(floor(uv * float2(910, 512)) + Frame * 27);
    float3 red = float3(0.185, 0.005, 0.009);
    float3 ice = float3(0.30, 0.52, 0.58);
    float3 ink = float3(0.002, 0.003, 0.006);
    float2 shift = float2(row + lineNoise * 0.28, 0) * Pulse * Tear;
    float3 scene = OfficeFeed(uv);
    float3 veil = ink;
    float3 col = scene;
    if (Mode < 0.5)
    {
        // A broad fold passes close to the lens.
        float x = uv.x + 0.20 * uv.y + 0.035 * sin(uv.y * 7);
        float edge = Pulse * 1.44 - 0.1;
        float folds = 0.5 + 0.5 * cos(8 * (x - edge));
        veil = lerp(ink, ice, 0.09 + folds * 0.13 + grain * 0.013);
        col = lerp(scene, veil, smoothstep(-0.04, 0.04, edge - x));
    }
    else if (Mode < 1.5)
    {
        float2 tile = floor(uv * float2(9, 6));
        float2 slip = float2(OfficeNoise(tile + Frame), OfficeNoise(tile - Frame)) - 0.5;
        float2 q = uv + shift + slip * Pulse * 0.42;
        col = OfficeFeed(frac(q)) * (1 - 0.7 * Pulse * step(0.1, slip.x));
        col *= 1 - Pulse * smoothstep(0.46, 0.54, abs(q.x - 0.5));
        veil += 0.016 * grain * step(0.38, row);
    }
    else if (Mode < 2.5)
    {
        // Shadows disappear before the remaining practical lights.
        col = pow(max(scene, 0.0001), 1 + Pulse * 3) * (1 - 0.85 * Pulse);
    }
    else if (Mode < 3.5)
    {
        col = lerp(scene, scene.r * red * 4 + red * 0.32, Pulse);
        veil = red * (0.72 + grain * 0.06);
    }
    else if (Mode < 4.5)
    {
        float2 q = uv + shift * 0.42;
        float2 split = float2(Pulse * 0.014, 0);
        float3 ghost = float3(OfficeFeed(q + split).r, OfficeFeed(q).g, OfficeFeed(q - split).b);
        float mask = 1 - smoothstep(0.18, 0.46, abs(center.x));
        col = lerp(scene, saturate(1 - sqrt(abs(ghost))) * ice, Pulse * mask);
        veil = ice * (0.14 + 0.12 * grain + row * 0.1);
    }
    else if (Mode < 5.5)
    {
        float2 q = uv + shift * 1.5 + sin(uv.y * 90 + Frame) * 0.025 * Pulse;
        float2 delta = center * Pulse * 0.13;
        col = (OfficeFeed(q) + OfficeFeed(q - delta) + OfficeFeed(q - 2 * delta) + OfficeFeed(q - 3 * delta)) * 0.25;
        veil = red * (1.2 - length(center)) + ice * (0.06 + grain * 0.06);
    }
    else if (Mode < 6.5)
    {
        float2 q = uv + shift;
        float2 split = float2(Pulse * (0.045 + 0.035 * row), 0.006 * Pulse);
        col = float3(OfficeFeed(q + split).r, OfficeFeed(q).g, OfficeFeed(q - split).b);
        col *= 1 - 0.62 * Pulse;
        veil = lerp(red, ice, step(0.20, row)) * (0.02 + grain * 0.09);
    }
    else
    {
        float2 span = max(float2(0.004, 0.004), 1 - float2(smoothstep(0.69, 1, Pulse), smoothstep(0, 0.93, Pulse)));
        float2 q = (uv - 0.5) / span;
        col = lerp(OfficeFeed(q + 0.5), ink, step(0.5, max(abs(q.x), abs(q.y))));
        float beam = exp(-abs(center.y) * 325) * (1 - smoothstep(0.01, 0.5, abs(uv.x - 0.5)));
        veil += ice * beam * 0.65;
        col += ice * beam * Pulse;
    }
    RGB = lerp(col, veil, Cover);
}
#endif
