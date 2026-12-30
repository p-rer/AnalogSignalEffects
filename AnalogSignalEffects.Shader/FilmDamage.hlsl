#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float ScratchDensity : packoffset(c0.x);
 float DustDensity : packoffset(c0.y);
 float ScratchContrast : packoffset(c0.z);
 float FrameJitter : packoffset(c0.w);
 float ScratchWidth : packoffset(c1.x);
 float DustSize : packoffset(c1.y);
 float ExposureFlicker : packoffset(c1.z);
 float VariationSpeed : packoffset(c1.w);
 float Seed : packoffset(c2.x);
 float TimeSeconds : packoffset(c2.y);
 float FrameJitterSpeed : packoffset(c2.z);
 float SceneLeft : packoffset(c2.w);
 float SceneTop : packoffset(c3.x);
 float SceneWidth : packoffset(c3.y);
 float SceneHeight : packoffset(c3.z);
};

float2 ASE_RotateFilm(float2 value, float angle)
{
    float s, c;
    sincos(angle, s, c);
    return float2(value.x * c - value.y * s, value.x * s + value.y * c);
}

float ASE_FilmScratch(float2 filmPosition, float screenHeight, float screenWidth, float index, float seed)
{
    float active = step(ASE_Hash(float2(index, 0.0), seed + 13.0), saturate(ScratchDensity * 0.65));
    float startY = ASE_Hash(float2(index + 1.0, 0.0), seed + 17.0) * screenHeight * 0.72;
    float endY = startY + screenHeight * (0.22 + 0.78 * ASE_Hash(float2(index + 2.0, 0.0), seed + 19.0));
    float taper = smoothstep(startY, startY + 2.0, filmPosition.y)
        * (1.0 - smoothstep(endY - 3.0, endY + 1.0, filmPosition.y));
    float path = (ASE_Noise1(filmPosition.y * 0.012 + index * 7.13, seed + 23.0) - 0.5) * 2.0;
    float centerX = ASE_Hash(float2(index + 3.0, 0.0), seed + 31.0) * screenWidth
        + path * (0.45 + 1.7 * ASE_Hash(float2(index + 4.0, 0.0), seed + 37.0));
    float width = max(ScratchWidth, 0.1)
        * (0.4 + 1.4 * ASE_Hash(float2(index + 5.0, 0.0), seed + 41.0))
        * (0.65 + 0.7 * ASE_Noise1(filmPosition.y * 0.035 + index * 5.0, seed + 43.0));
    float scratchLine = 1.0 - smoothstep(width * 0.45, width * 0.45 + 0.7, abs(filmPosition.x - centerX));
    float continuity = smoothstep(0.12, 0.42, ASE_Noise1(filmPosition.y * 0.006 + index * 11.0, seed + 47.0));
    return saturate(active * taper * continuity * scratchLine);
}

float4 main(float4 pos : SV_POSITION, float4 scene : SCENE_POSITION, float4 uv0 : TEXCOORD0) : SV_Target
{
    if (ScratchDensity <= 0.0 && DustDensity <= 0.0 && FrameJitter <= 0.0 && ExposureFlicker <= 0.0)
        return InputTexture.Sample(InputSampler, uv0.xy);

    float t = TimeSeconds;
    float2 imagePosition = scene.xy - float2(SceneLeft, SceneTop);
    float screenWidth = max(SceneWidth, 1.0);
    float screenHeight = max(SceneHeight, 1.0);
    // Film-gate weave moves the image and its physical defects as one film plane.
    float jitterTime = t * max(FrameJitterSpeed, 0.0);
    float weaveX = (ASE_Noise1(jitterTime * 2.7, Seed + 61.0) - 0.5) * 2.0;
    float weaveY = (ASE_Noise1(jitterTime * 2.1, Seed + 67.0) - 0.5) * 2.0;
    float weaveRotation = (ASE_Noise1(jitterTime * 1.3, Seed + 71.0) - 0.5) * 2.0
        * FrameJitter * 0.000055;
    float2 centered = imagePosition - float2(screenWidth, screenHeight) * 0.5;
    float2 rotated = ASE_RotateFilm(centered, weaveRotation) - centered;
    float2 gateOffset = float2(weaveX * FrameJitter, weaveY * FrameJitter) + rotated;
    float2 uv = uv0.xy + gateOffset * uv0.zw;
    float2 filmPosition = imagePosition + gateOffset;
    // Advance a deterministic random pattern epoch instead of translating fixed defects.
    float patternEpoch = floor(t * max(VariationSpeed, 0.0));
    float patternSeed = Seed + ASE_Hash(float2(patternEpoch, 0.0), Seed + 191.0) * 4096.0;
    float4 src = ASE_Unpremultiply(InputTexture.Sample(InputSampler, uv));

    // Longitudinal scratches remain attached to the film and persist as it advances.
    float darkDamage = 0.0;
    float lightDamage = 0.0;
    [unroll] for (int i = 0; i < 8; i++)
    {
        float scratch = ASE_FilmScratch(filmPosition, screenHeight, screenWidth, (float)i, patternSeed);
        float polarity = ASE_Hash(float2((float)i + 83.0, 0.0), patternSeed + 89.0);
        if (polarity < 0.58)
            darkDamage = max(darkDamage, scratch);
        else
            lightDamage = max(lightDamage, scratch);
    }

    // Dust and dirt are distributed over the full film area using a spatial cell process.
    const float dustCellSize = 28.0;
    float2 dustCell = floor(filmPosition / dustCellSize);
    float stainDamage = 0.0;
    [unroll] for (int cy = -1; cy <= 1; cy++)
    {
        [unroll] for (int cx = -1; cx <= 1; cx++)
        {
            float2 cell = dustCell + float2((float)cx, (float)cy);
            float densityRandom = ASE_Hash(cell, patternSeed + 101.0);
            float dustActive = step(densityRandom, saturate(DustDensity * 0.16));
            if (dustActive > 0.0)
            {
                float2 center = (cell + float2(
                    ASE_Hash(cell + 17.0, patternSeed + 103.0),
                    ASE_Hash(cell + 29.0, patternSeed + 107.0))) * dustCellSize;
                float2 delta = filmPosition - center;
                float angle = (ASE_Hash(cell + 41.0, patternSeed + 109.0) - 0.5) * 6.2831853;
                delta = ASE_RotateFilm(delta, -angle);
                float sizeScale = 0.35 + 1.65 * ASE_Hash(cell + 53.0, patternSeed + 113.0);
                float radius = max(DustSize, 0.1) * sizeScale;
                float aspect = 0.45 + 1.35 * ASE_Hash(cell + 67.0, patternSeed + 127.0);
                float radial = length(delta / float2(radius * aspect, radius));
                float contour = sin(delta.x * 0.63 + densityRandom * 8.0) * sin(delta.y * 0.71 + densityRandom * 11.0) * 0.10
                    + (ASE_Hash(cell + 79.0, patternSeed + 131.0) - 0.5) * 0.08;
                float spot = 1.0 - smoothstep(0.78 + contour, 1.08 + contour, radial);
                float polarity = ASE_Hash(cell + 89.0, patternSeed + 137.0);
                if (polarity < 0.72)
                    darkDamage = max(darkDamage, spot * dustActive * 0.9);
                else
                    lightDamage = max(lightDamage, spot * dustActive * 0.72);
                float largeDirt = smoothstep(1.25, 2.0, sizeScale);
                stainDamage = max(stainDamage, spot * largeDirt * dustActive);
            }
        }
    }

    // Exposure instability combines slow lamp fluctuation and faster transport variation.
    float slowFlicker = (ASE_Noise1(t * 1.7, Seed + 173.0) - 0.5) * 2.0;
    float fastFlicker = (ASE_Noise1(t * 8.3, Seed + 179.0) - 0.5) * 2.0;
    float exposure = 1.0 + ExposureFlicker * (slowFlicker * 0.72 + fastFlicker * 0.28) * 0.12;
    float contrast = saturate(ScratchContrast);
    float3 rgb = src.rgb * exposure;
    rgb = lerp(rgb, rgb * 0.16, saturate(darkDamage * contrast));
    rgb = lerp(rgb, lerp(rgb, float3(1.0, 1.0, 1.0), 0.78), saturate(lightDamage * contrast));
    rgb = lerp(rgb, rgb * float3(0.72, 0.66, 0.54), saturate(stainDamage * contrast * 0.62));
    return ASE_Premultiply(rgb, src.a);
}
