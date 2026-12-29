Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);

cbuffer constants : register(b0)
{
    float HorizontalInstability : packoffset(c0.x);
    float VerticalHold : packoffset(c0.y);
    float TearStrength : packoffset(c0.z);
    float TimeSeconds : packoffset(c0.w);
    float VerticalInstability : packoffset(c1.x);
    float RecoveryWobble : packoffset(c1.y);
};

uint HashLine(uint value)
{
    value ^= value >> 16;
    value *= 0x7feb352du;
    value ^= value >> 15;
    value *= 0x846ca68bu;
    value ^= value >> 16;
    return value;
}

float Random01(uint value)
{
    return (HashLine(value) & 0x00ffffffu) / 16777215.0;
}

float4 main(float4 position : SV_POSITION, float4 scenePosition : SCENE_POSITION, float4 uv0 : TEXCOORD0) : SV_Target
{
    if (HorizontalInstability <= 0.0 && abs(VerticalHold) <= 1.0e-6 && TearStrength <= 0.0 && VerticalInstability <= 0.0 && RecoveryWobble <= 0.0)
        return InputTexture.Sample(InputSampler, uv0.xy);

    float2 uv = uv0.xy;
    float lineIndex = floor(uv.y / max(uv0.w, 1.0e-7));
    uint lineId = (uint)max(lineIndex, 0.0);
    float wave = sin(TimeSeconds * 2.1 + lineIndex * 0.071) * 0.35
               + sin(TimeSeconds * 0.63 + lineIndex * 0.013) * 0.65;
    float lineNoise = (Random01(lineId ^ 0x91e10da5u) - 0.5) * 2.0;
    float horizontal = HorizontalInstability * (wave + lineNoise * 0.18);

    uint groupId = (uint)floor(lineIndex / 7.0);
    float eventValue = Random01(groupId ^ (uint)(TimeSeconds * 12.0) ^ 0x6d2b79f5u);
    float tearStart = Random01(groupId ^ 0xa511e9b3u) * 0.72;
    float tearWidth = 0.06 + Random01(groupId ^ 0x63d83595u) * 0.25;
    float inTear = step(tearStart, uv.x) * step(uv.x, tearStart + tearWidth);
    float tear = (eventValue > 0.985 ? TearStrength * (Random01(groupId ^ 0x1b56c4e9u) - 0.5) * 2.0 : 0.0) * inTear;

    uv.x += (horizontal + tear) * uv0.z;
    float verticalJitter = VerticalInstability * (0.65 * sin(TimeSeconds * 1.37) + 0.35 * sin(TimeSeconds * 3.11 + 0.7));
    float recoveryPhase = frac(TimeSeconds * 0.2);
    float recoveryEnvelope = exp(-recoveryPhase * 6.0);
    float recovery = RecoveryWobble * recoveryEnvelope * sin(recoveryPhase * 35.0);
    uv.y += (VerticalHold + verticalJitter + recovery) * uv0.w;
    return InputTexture.Sample(InputSampler, uv);
}
