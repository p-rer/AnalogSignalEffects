float3 ASE_RGBToYIQ(float3 rgb)
{
    return float3(
        dot(rgb, float3(0.299, 0.587, 0.114)),
        dot(rgb, float3(0.596, -0.274, -0.322)),
        dot(rgb, float3(0.211, -0.523, 0.312)));
}

float3 ASE_YIQToRGB(float3 yiq)
{
    return float3(
        yiq.x + 0.956 * yiq.y + 0.621 * yiq.z,
        yiq.x - 0.272 * yiq.y - 0.647 * yiq.z,
        yiq.x - 1.106 * yiq.y + 1.703 * yiq.z);
}

float3 ASE_RotateChroma(float3 rgb, float phase, float gain)
{
    float3 yiq = ASE_RGBToYIQ(rgb);
    float s, c;
    sincos(phase, s, c);
    float2 chroma = float2(yiq.y * c - yiq.z * s, yiq.y * s + yiq.z * c) * gain;
    return ASE_YIQToRGB(float3(yiq.x, chroma));
}

float ASE_Hash(float2 p, float seed)
{
    float3 q = frac(float3(p.x, p.y, seed) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float ASE_Noise1(float x, float seed)
{
    float i = floor(x);
    float f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(ASE_Hash(float2(i, seed), seed), ASE_Hash(float2(i + 1.0, seed), seed), f);
}

float4 ASE_Unpremultiply(float4 c)
{
    float3 straight = c.rgb / max(c.a, 1.0e-5);
    straight *= step(1.0e-5, c.a);
    return float4(straight, c.a);
}

float4 ASE_Premultiply(float3 rgb, float alpha)
{
    alpha = saturate(alpha);
    return float4(saturate(rgb) * alpha, alpha);
}
