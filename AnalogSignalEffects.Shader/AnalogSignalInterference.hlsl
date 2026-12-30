#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float Strength : packoffset(c0.x);
 float Frequency : packoffset(c0.y);
 float VerticalDrift : packoffset(c0.z);
 float Bandwidth : packoffset(c0.w);
 float ChromaInterference : packoffset(c1.x);
 float MotionOffset : packoffset(c1.y);
 float Seed : packoffset(c1.z);
 float TimeSeconds : packoffset(c1.w);
 float SceneLeft : packoffset(c2.x);
 float SceneTop : packoffset(c2.y);
 float SceneWidth : packoffset(c2.z);
 float SceneHeight : packoffset(c2.w);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (Strength <= 0.0) return InputTexture.Sample(InputSampler,uv0.xy);
 float t=TimeSeconds;
 float2 imagePosition=scene.xy-float2(SceneLeft,SceneTop);
 float x=imagePosition.x-MotionOffset;
 float lineIndex=floor(imagePosition.y);
 float phase=x*Frequency*0.035-lineIndex*VerticalDrift*0.07;
 float low=sin(phase);
 float mid=sin(phase*2.13+1.7);
 float high=sin(phase*4.71+0.4);
 float lineNoise=(ASE_Noise1(lineIndex*0.09+t*3.0,Seed)-0.5)*2.0;
 float carrier=low*(1.0-0.35*Bandwidth)+mid*(0.2+0.25*Bandwidth)+high*(0.05+0.3*Bandwidth);
 float bandNoise=carrier+lineNoise*Bandwidth*0.22;
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv0.xy));
 float3 yiq=ASE_RGBToYIQ(src.rgb);
 yiq.x+=Strength*bandNoise*0.13;
 yiq.y+=ChromaInterference*Strength*sin(phase+lineIndex*0.3)*0.08;
 yiq.z+=ChromaInterference*Strength*cos(phase*0.93-lineIndex*0.2)*0.08;
 return ASE_Premultiply(ASE_YIQToRGB(yiq),src.a);
}