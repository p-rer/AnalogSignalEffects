#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float PhaseOffset : packoffset(c0.x);
 float PhaseWobble : packoffset(c0.y);
 float ChromaGain : packoffset(c0.z);
 float BurstDropout : packoffset(c0.w);
 float AmplitudeInstability : packoffset(c1.x);
 float Speed : packoffset(c1.y);
 float Seed : packoffset(c1.z);
 float TimeSeconds : packoffset(c1.w);
 float SceneLeft : packoffset(c2.x);
 float SceneTop : packoffset(c2.y);
 float SceneWidth : packoffset(c2.z);
 float SceneHeight : packoffset(c2.w);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (ChromaGain <= 0.0) return InputTexture.Sample(InputSampler,uv0.xy);
 float t=TimeSeconds*max(Speed,0.0);
 float2 imagePosition=scene.xy-float2(SceneLeft,SceneTop);
 float lineIndex=floor(imagePosition.y);
 float lineNoise=(ASE_Noise1(lineIndex*0.31+t*0.7,Seed)-0.5)*2.0;
 float phase=PhaseOffset*0.0174532925+PhaseWobble*0.0174532925*(0.65*sin(t*2.0)+0.35*lineNoise);
 float dropoutNoise=ASE_Noise1(lineIndex*0.13+t*1.2,Seed+3.0);
 float dropout=BurstDropout<=0.0?0.0:smoothstep(1.0-BurstDropout-0.015,1.0-BurstDropout+0.015,dropoutNoise);
 float amplitude=1.0+AmplitudeInstability*lineNoise*0.65;
 float gain=ChromaGain*clamp(amplitude,0.0,2.0)*(1.0-dropout);
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv0.xy));
 return ASE_Premultiply(ASE_RotateChroma(src.rgb,phase,gain),src.a);
}