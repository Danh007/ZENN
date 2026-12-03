#ifndef LAPLACIAN_OUTLINE_INCLUDED
#define LAPLACIAN_OUTLINE_INCLUDED

// ---------------------------------------------------------------------------
// Laplacian outline data extractor for URP Fullscreen Shader Graph (Unity 6).
//
// Custom Function node (Type: File, Name: ComputeLaplacianOutline)
//   Inputs : Source (Texture 2D)  - the blit / scene color
//            Ramp   (Texture 2D)  - your cell shading ramp (only used if UseRamp > 0.5)
//            UV (Vector 2)
//            Thickness, DepthSensitivity, NormalSensitivity, ColorSensitivity,
//            EdgeThreshold, EdgeSoftness (Float)
//            ColorMode (Float)    - 0 Luminance, 1 Value (HSV V), 2 Saturation,
//                                   3 Hue (saturation weighted), 4 Color distance (Oklab)
//            UseRamp (Float)      - 0/1. Run the Luminance/Value metric through the
//                                   ramp first, so only changes between BANDS make lines.
//   Outputs: Edges (Vector 4), NormalXYZ (Vector 3), DepthSigned (Float)
//
// Edges.r depth | Edges.g normal | Edges.b color/value | Edges.a max(r,g,b)
// NormalXYZ  per-axis world-normal masks
// DepthSigned  -1..1, positive = nearer side of a depth step
//
// Requires Depth + Normal in the Fullscreen Renderer Feature's Requirements.
// ---------------------------------------------------------------------------

struct LapSample
{
    float invDepth;
    float3 normal;
    float3 feature;   // the color metric, as a vector so hue/Oklab work in the same Laplacian
};

struct LapResult
{
    float depth;
    float depthSigned;
    float normal;
    float3 normalXYZ;
    float color;
};

// Oklab (Bjorn Ottosson). Expects linear RGB.
float3 LapLinearToOklab(float3 c)
{
    c = max(c, 0.0);
    float l = 0.4122214708 * c.r + 0.5363325363 * c.g + 0.0514459929 * c.b;
    float m = 0.2119034982 * c.r + 0.6806995451 * c.g + 0.1073969566 * c.b;
    float s = 0.0883024619 * c.r + 0.2817188376 * c.g + 0.6299787005 * c.b;
    l = pow(l, 1.0 / 3.0);
    m = pow(m, 1.0 / 3.0);
    s = pow(s, 1.0 / 3.0);
    return float3(
        0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
        1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
        0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
}

float3 LapFeature(float3 col, int mode, bool useRamp, UnityTexture2D ramp)
{
    if (mode == 2)
    {
        return float3(RgbToHsv(col).y, 0.0, 0.0);
    }
    if (mode == 3)
    {
        // Hue is circular, so encode it as a point on a circle scaled by saturation.
        // That handles the 1.0 -> 0.0 wrap and ignores hue on grey/black pixels.
        float3 hsv = RgbToHsv(col);
        float angle = hsv.x * 6.28318530718;
        float w = hsv.y * saturate(hsv.z * 5.0);
        return float3(cos(angle) * w, sin(angle) * w, 0.0);
    }
    if (mode == 4)
    {
        return LapLinearToOklab(col);
    }

    // modes 0 and 1: scalar brightness
    float v = (mode == 1) ? RgbToHsv(col).z : Luminance(col);
    v = saturate(v);
    if (useRamp)
    {
        v = SAMPLE_TEXTURE2D_LOD(ramp.tex, ramp.samplerstate, float2(v, 0.5), 0).r;
    }
    return float3(v, 0.0, 0.0);
}

LapSample LapFetch(UnityTexture2D source, UnityTexture2D ramp, float2 uv, int mode, bool useRamp)
{
    LapSample s;

    float rawDepth = SHADERGRAPH_SAMPLE_SCENE_DEPTH(uv);
    float eyeDepth = max(LinearEyeDepth(rawDepth, _ZBufferParams), 1e-4);
    s.invDepth = rcp(eyeDepth);   // 1/z is linear in screen space on flat planes

    s.normal = SafeNormalize(SHADERGRAPH_SAMPLE_SCENE_NORMAL(uv));

    float3 col = SAMPLE_TEXTURE2D_LOD(source.tex, source.samplerstate, uv, 0).rgb;
    s.feature = LapFeature(col, mode, useRamp, ramp);
    return s;
}

float LapMask(float v, float threshold, float softness)
{
    threshold = max(threshold, 0.0);
    softness = max(softness, 1e-4);
    return smoothstep(threshold, threshold + softness, v);
}

LapResult LapEvaluate(
    UnityTexture2D source, UnityTexture2D ramp, float2 uv, float2 texel, float radius,
    LapSample c, int mode, bool useRamp,
    float depthSens, float normalSens, float colorSens,
    float threshold, float softness)
{
    float2 o = texel * radius;

    LapSample l = LapFetch(source, ramp, uv + float2(-o.x, 0.0), mode, useRamp);
    LapSample r = LapFetch(source, ramp, uv + float2( o.x, 0.0), mode, useRamp);
    LapSample u = LapFetch(source, ramp, uv + float2(0.0,  o.y), mode, useRamp);
    LapSample d = LapFetch(source, ramp, uv + float2(0.0, -o.y), mode, useRamp);

    float depthLap = 4.0 * c.invDepth - (l.invDepth + r.invDepth + u.invDepth + d.invDepth);
    float3 normalLap = 4.0 * c.normal - (l.normal + r.normal + u.normal + d.normal);
    float3 featureLap = 4.0 * c.feature - (l.feature + r.feature + u.feature + d.feature);

    float relDepth = depthLap / c.invDepth;

    LapResult res;
    float depthMask = LapMask(abs(relDepth) * depthSens, threshold, softness);
    res.depth = depthMask;
    res.depthSigned = sign(relDepth) * depthMask;

    res.normal = LapMask(length(normalLap) * normalSens, threshold, softness);
    res.normalXYZ = float3(
        LapMask(abs(normalLap.x) * normalSens, threshold, softness),
        LapMask(abs(normalLap.y) * normalSens, threshold, softness),
        LapMask(abs(normalLap.z) * normalSens, threshold, softness));

    res.color = LapMask(length(featureLap) * colorSens, threshold, softness);
    return res;
}

void ComputeLaplacianOutline_float(
    UnityTexture2D Source,
    UnityTexture2D Ramp,
    float2 UV,
    float Thickness,
    float DepthSensitivity,
    float NormalSensitivity,
    float ColorSensitivity,
    float EdgeThreshold,
    float EdgeSoftness,
    float ColorMode,
    float UseRamp,
    out float4 Edges,
    out float3 NormalXYZ,
    out float DepthSigned)
{
    float2 texel = rcp(_ScreenParams.xy);
    int mode = (int)round(ColorMode);
    bool useRamp = UseRamp > 0.5;

    float t = max(Thickness, 0.0);
    float r0 = floor(t);
    float r1 = r0 + 1.0;
    float f = t - r0;

    LapSample center = LapFetch(Source, Ramp, UV, mode, useRamp);

    LapResult a = LapEvaluate(Source, Ramp, UV, texel, r0, center, mode, useRamp,
        DepthSensitivity, NormalSensitivity, ColorSensitivity, EdgeThreshold, EdgeSoftness);
    LapResult b = LapEvaluate(Source, Ramp, UV, texel, r1, center, mode, useRamp,
        DepthSensitivity, NormalSensitivity, ColorSensitivity, EdgeThreshold, EdgeSoftness);

    float depth = lerp(a.depth, b.depth, f);
    float normal = lerp(a.normal, b.normal, f);
    float color = lerp(a.color, b.color, f);

    Edges = float4(depth, normal, color, max(depth, max(normal, color)));
    NormalXYZ = lerp(a.normalXYZ, b.normalXYZ, f);
    DepthSigned = lerp(a.depthSigned, b.depthSigned, f);
}

#endif