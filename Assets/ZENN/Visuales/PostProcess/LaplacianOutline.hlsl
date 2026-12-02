#ifndef LAPLACIAN_OUTLINE_INCLUDED
#define LAPLACIAN_OUTLINE_INCLUDED

void ComputeLaplacianOutline_float(
    float2 UV,
    float Thickness,
    float DepthSensitivity,
    float NormalSensitivity,
    float EdgeThreshold,
    float EdgeSoftness,
    out float EdgeMask)
{
    // _ScreenParams.zw is (1 + 1/width, 1 + 1/height) in Unity
    float2 texelSize = _ScreenParams.zw - float2(1.0, 1.0);
    float2 offset = texelSize * max(Thickness, 0.0);

    // 4-neighbor Laplacian reduces diagonal stair-stepping compared to 8-neighbor
    float2 offsets[5] = {
        float2(0.0,       0.0),
        float2(-offset.x, 0.0),
        float2(offset.x,  0.0),
        float2(0.0,       offset.y),
        float2(0.0,      -offset.y)
    };

    float weights[5] = {
         4.0,
        -1.0,
        -1.0,
        -1.0,
        -1.0
    };

    float depthLaplacian = 0.0;
    float3 normalLaplacian = float3(0.0, 0.0, 0.0);

    float centerRawDepth = SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV);
    float centerEyeDepth = max(LinearEyeDepth(centerRawDepth, _ZBufferParams), 0.0001);

    [unroll]
    for (int i = 0; i < 5; i++)
    {
        float2 sampleUV = UV + offsets[i];

        float rawDepth = SHADERGRAPH_SAMPLE_SCENE_DEPTH(sampleUV);
        float eyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
        depthLaplacian += eyeDepth * weights[i];

        float3 worldNormal = normalize(SHADERGRAPH_SAMPLE_SCENE_NORMAL(sampleUV));
        normalLaplacian += worldNormal * weights[i];
    }

    // Normalize depth delta by distance so far geometry doesn't vanish or over-trigger
    float depthEdge = (abs(depthLaplacian) / centerEyeDepth) * DepthSensitivity;
    float normalEdge = length(normalLaplacian) * NormalSensitivity;

    float combinedEdge = max(depthEdge, normalEdge);

    // Screen-space derivative + user softness gives clean, anti-aliased edges
    float aaWidth = max(fwidth(combinedEdge) * 0.75, max(EdgeSoftness, 0.0001));
    EdgeMask = smoothstep(EdgeThreshold - aaWidth, EdgeThreshold + aaWidth, combinedEdge);
}

#endif