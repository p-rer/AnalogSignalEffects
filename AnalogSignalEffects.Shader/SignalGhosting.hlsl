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

float3 RotateChroma(float3 rgb, float phase)
{
    float y = dot(rgb, float3(0.2126, 0.7152, 0.0722));
    float cb = (rgb.b - y) / 1.8556;
    float cr = (rgb.r - y) / 1.5748;
    float s, c;
    sincos(phase, s, c);
    float cb2 = c * cb - s * cr;
    float cr2 = s * cb + c * cr;
    float r = y + 1.5748 * cr2;
    float b = y + 1.8556 * cb2;
    float g = (y - 0.2126 * r - 0.0722 * b) / 0.7152;
    return float3(r, g, b);
}

float4 main(float4 position : SV_POSITION, float4 scenePosition : SCENE_POSITION, float4 uv0 : TEXCOORD0) : SV_Target
{
    float4 source = InputTexture.Sample(InputSampler, uv0.xy);
    float2 invSize = uv0.zw;

    float2 offset1 = float2(Echo1X, Echo1Y) * invSize;
    float2 offset2 = float2(Echo2X, Echo2Y) * invSize;

    float3 echo1 = RotateChroma(InputTexture.Sample(InputSampler, uv0.xy - offset1).rgb, Echo1Phase);
    float3 echo2 = RotateChroma(InputTexture.Sample(InputSampler, uv0.xy - offset2).rgb, Echo2Phase);

    float3 result = source.rgb
        + echo1 * clamp(Echo1Gain, 0.0, 0.75)
        + echo2 * clamp(Echo2Gain, 0.0, 0.75);

    return float4(saturate(result), source.a);
}
