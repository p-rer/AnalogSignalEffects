#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float BandHeight : packoffset(c0.x);
 float HorizontalJitter : packoffset(c0.y);
 float NoiseAmount : packoffset(c0.z);
 float EdgeIrregularity : packoffset(c0.w);
 float Seed : packoffset(c1.x);
 float TimeSeconds : packoffset(c1.y);
 float SceneLeft : packoffset(c1.z);
 float SceneTop : packoffset(c1.w);
 float SceneWidth : packoffset(c2.x);
 float SceneHeight : packoffset(c2.y);
};
float4 main(float4 pos : SV_POSITION, float4 scene : SCENE_POSITION, float4 uv0 : TEXCOORD0) : SV_Target
{
    if (HorizontalJitter <= 0.0 && NoiseAmount <= 0.0 && EdgeIrregularity <= 0.0)
        return InputTexture.Sample(InputSampler, uv0.xy);

    float2 imagePosition = scene.xy - float2(SceneLeft, SceneTop);
    float lineIndex = floor(imagePosition.y);
    float t = TimeSeconds;
    float bandHeight = clamp(BandHeight, 1.0, SceneHeight);
    float bandOffset = (ASE_Noise1(t * 1.4, Seed + 5.0) - 0.5) * 2.0
        * min(4.0, bandHeight * 0.2) * saturate(NoiseAmount);
    float lineFromBottom = SceneHeight - 1.0 - lineIndex + bandOffset;
    float bandMask = 1.0 - smoothstep(bandHeight - 0.5, bandHeight + 0.5, lineFromBottom);
    if (bandMask <= 0.0)
        return InputTexture.Sample(InputSampler, uv0.xy);
    float rowHash = ASE_Hash(float2(lineIndex, floor(t * 30.0)), Seed + 7.0);
    float lineDrift = (ASE_Noise1(lineIndex * 0.13 + t * 5.0, Seed + 11.0) - 0.5) * 2.0;
    float linePulse = (ASE_Noise1(t * 30.0 + lineIndex * 0.017, Seed + 17.0) - 0.5) * 2.0;
    float lineShift = HorizontalJitter * (lineDrift * 0.72 + linePulse * 0.28);
    float2 shiftedUv = uv0.xy + float2(lineShift * uv0.z, 0.0);
    float4 current = ASE_Unpremultiply(InputTexture.Sample(InputSampler, shiftedUv));

    // A switching transient can leak one or two preceding raster lines into a partial row.
    float upperLineOffset = -(1.0 + floor(rowHash * 2.0)) * uv0.w;
    float4 upperLine = ASE_Unpremultiply(InputTexture.Sample(InputSampler, shiftedUv + float2(0.0, upperLineOffset)));

    float edgeAmount = saturate(EdgeIrregularity);
    float boundaryDistance = abs(lineFromBottom - bandHeight);
    float boundaryRow = 1.0 - smoothstep(0.5, 1.5, boundaryDistance);
    float fragmentChance = 0.06 + edgeAmount * 0.38;
    float fragmentSelected = step(1.0 - fragmentChance, rowHash);
    float fragmentStart = ASE_Hash(float2(lineIndex, 31.0), Seed + 23.0) * SceneWidth;
    float fragmentWidth = SceneWidth * (0.035 + 0.42 * edgeAmount)
        * (0.35 + 0.65 * ASE_Hash(float2(lineIndex, 47.0), Seed + 29.0));
    float fragmentEnd = min(fragmentStart + fragmentWidth, SceneWidth);
    float inFragment = step(fragmentStart, imagePosition.x) * (1.0 - step(fragmentEnd, imagePosition.x));
    float boundaryMix = boundaryRow * fragmentSelected * inFragment * edgeAmount;

    float interiorChance = edgeAmount * 0.12;
    float interiorFragment = step(1.0 - interiorChance, rowHash)
        * step(0.0, lineFromBottom) * step(lineFromBottom, bandHeight - 1.0);
    float interiorStart = ASE_Hash(float2(lineIndex, 59.0), Seed + 31.0) * SceneWidth;
    float interiorWidth = SceneWidth * (0.025 + 0.24 * edgeAmount)
        * (0.35 + 0.65 * ASE_Hash(float2(lineIndex, 71.0), Seed + 37.0));
    float interiorMask = interiorFragment * step(interiorStart, imagePosition.x)
        * (1.0 - step(interiorStart + interiorWidth, imagePosition.x));
    float contamination = saturate(max(boundaryMix * 0.78, interiorMask * 0.58));
    float4 signal = lerp(current, upperLine, contamination);

    // RF loss and phase discontinuity are line-correlated rather than a wavy painted edge.
    float carrier = sin(imagePosition.x * 0.72 + lineIndex * 1.31 + t * 19.0 + Seed * 0.01);
    float broadband = (ASE_Hash(float2(floor(imagePosition.x * 0.5), lineIndex), Seed + 41.0) - 0.5) * 2.0;
    float rfNoise = carrier * 0.55 + broadband * 0.45;
    float lineNoise = (rowHash - 0.5) * 2.0;
    float noiseMask = bandMask * saturate(NoiseAmount);
    float3 yiq = ASE_RGBToYIQ(signal.rgb);
    yiq.x += rfNoise * noiseMask * 0.16;
    float phase = (lineNoise * 0.42 + linePulse * 0.16) * noiseMask;
    float s, c;
    sincos(phase, s, c);
    yiq.yz = float2(yiq.y * c - yiq.z * s, yiq.y * s + yiq.z * c);
    yiq.yz *= 1.0 - noiseMask * (0.38 + 0.24 * abs(lineNoise));
    return ASE_Premultiply(ASE_YIQToRGB(yiq), signal.a);
}
