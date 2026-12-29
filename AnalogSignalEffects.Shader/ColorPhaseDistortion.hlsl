#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float HorizontalPhase : packoffset(c0.x);
 float LinePhase : packoffset(c0.y);
 float WaveAmount : packoffset(c0.z);
 float WaveScale : packoffset(c0.w);
 float Speed : packoffset(c1.x);
 float Seed : packoffset(c1.y);
 float TimeSeconds : packoffset(c1.z);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (abs(HorizontalPhase) + abs(LinePhase) + abs(WaveAmount) <= 1.0e-6) return InputTexture.Sample(InputSampler,uv0.xy);
 float t=TimeSeconds*max(Speed,0.0);
 float x=uv0.x;
 float lineIndex=floor(uv0.y/max(uv0.w,1.0e-7));
 float lineNoise=(ASE_Noise1(lineIndex*0.23+floor(t*1.7),Seed)-0.5)*2.0;
 float wave=sin((x*max(WaveScale,0.01)+t*0.35)*6.2831853+lineIndex*0.04);
 float phase=(HorizontalPhase*(x-0.5)+LinePhase*lineNoise+WaveAmount*wave)*0.0174532925;
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv0.xy));
 return ASE_Premultiply(ASE_RotateChroma(src.rgb,phase,1.0),src.a);
}