#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float HorizontalPhase : packoffset(c0.x);
 float LinePhase : packoffset(c0.y);
 float WaveAmount : packoffset(c0.z);
 float WaveScale : packoffset(c0.w);
 float MotionOffset : packoffset(c1.x);
 float Seed : packoffset(c1.y);
 float TimeSeconds : packoffset(c1.z);
 float SceneLeft : packoffset(c1.w);
 float SceneTop : packoffset(c2.x);
 float SceneWidth : packoffset(c2.y);
 float SceneHeight : packoffset(c2.z);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (abs(HorizontalPhase) + abs(LinePhase) + abs(WaveAmount) <= 1.0e-6) return InputTexture.Sample(InputSampler,uv0.xy);
 float t=TimeSeconds;
 float2 imagePosition=scene.xy-float2(SceneLeft,SceneTop);
 float x=(imagePosition.x-MotionOffset)/max(SceneWidth,1.0);
 float lineIndex=floor(imagePosition.y);
 float lineNoise=(ASE_Noise1(lineIndex*0.23+t*1.7,Seed)-0.5)*2.0;
 float wave=sin(x*max(WaveScale,0.01)*6.2831853+lineIndex*0.04);
 float phase=(HorizontalPhase*(x-0.5)+LinePhase*lineNoise+WaveAmount*wave)*0.0174532925;
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv0.xy));
 return ASE_Premultiply(ASE_RotateChroma(src.rgb,phase,1.0),src.a);
}