#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);

cbuffer constants : register(b0)
{
    float Echo1X : packoffset(c0.x);
    float Echo1Y : packoffset(c0.y);
    float Echo1Gain : packoffset(c0.z);
    float Echo1Phase : packoffset(c0.w);
    float Echo2X : packoffset(c1.x);
    float Echo2Y : packoffset(c1.y);
    float Echo2Gain : packoffset(c1.z);
    float Echo2Phase : packoffset(c1.w);
};

float4 main(float4 position : SV_POSITION, float4 scenePosition : SCENE_POSITION, float4 uv0 : TEXCOORD0) : SV_Target
{
    float2 pixelSize = uv0.zw;
    float4 source = InputTexture.Sample(InputSampler, uv0.xy);
    float2 offset1 = float2(Echo1X, Echo1Y) * pixelSize;
    float2 offset2 = float2(Echo2X, Echo2Y) * pixelSize;

    float gain1 = clamp(Echo1Gain, 0.0, 0.75);
    float gain2 = clamp(Echo2Gain, 0.0, 0.75);
    if (gain1 <= 0.0 && gain2 <= 0.0)
        return source;
    float4 echo1 = float4(0.0, 0.0, 0.0, 0.0);
    float4 echo2 = float4(0.0, 0.0, 0.0, 0.0);
    if (gain1 > 0.0)
        echo1 = InputTexture.Sample(InputSampler, uv0.xy - offset1);
    if (gain2 > 0.0)
        echo2 = InputTexture.Sample(InputSampler, uv0.xy - offset2);

    float3 straight1 = echo1.rgb / max(echo1.a, 1.0e-5);
    float3 straight2 = echo2.rgb / max(echo2.a, 1.0e-5);
    straight1 *= step(1.0e-5, echo1.a);
    straight2 *= step(1.0e-5, echo2.a);
    float3 rotated1 = ASE_RotateChroma(straight1, Echo1Phase, 1.0);
    float3 rotated2 = ASE_RotateChroma(straight2, Echo2Phase, 1.0);
    float weightedAlpha = source.a + echo1.a * gain1 + echo2.a * gain2;
    float outputAlpha = saturate(weightedAlpha);
    float3 weightedRgb = source.rgb
        + rotated1 * echo1.a * gain1
        + rotated2 * echo2.a * gain2;
    float3 mixedRgb = weightedRgb / max(weightedAlpha, 1.0e-5);
    float3 outputRgb = min(saturate(mixedRgb) * outputAlpha, outputAlpha.xxx);

    return float4(outputRgb, outputAlpha);
}
