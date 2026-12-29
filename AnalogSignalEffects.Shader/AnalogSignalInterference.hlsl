#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float Strength : packoffset(c0.x);
 float Frequency : packoffset(c0.y);
 float VerticalDrift : packoffset(c0.z);
 float Bandwidth : packoffset(c0.w);
 float ChromaInterference : packoffset(c1.x);
 float Speed : packoffset(c1.y);
 float Seed : packoffset(c1.z);
 float TimeSeconds : packoffset(c1.w);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 float t=TimeSeconds*max(Speed,0.0);
 float x=uv0.x/max(uv0.z,1.0e-7);
 float line=floor(uv0.y/max(uv0.w,1.0e-7));
 float phase=x*Frequency*0.035-line*VerticalDrift*0.07+t*7.0;
 float carrier=sin(phase)+0.48*sin(phase*2.13+1.7)+0.2*sin(phase*4.71+0.4);
 float lineNoise=(ASE_Noise1(line*0.09+floor(t*3.0),Seed)-0.5)*2.0;
 float bandNoise=lerp(carrier,lineNoise*0.5+carrier*0.5,saturate(Bandwidth));
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv0.xy));
 float3 yiq=ASE_RGBToYIQ(src.rgb);
 yiq.x+=Strength*bandNoise*0.13;
 yiq.y+=ChromaInterference*Strength*sin(phase+line*0.3)*0.08;
 yiq.z+=ChromaInterference*Strength*cos(phase*0.93-line*0.2)*0.08;
 return ASE_Premultiply(ASE_YIQToRGB(yiq),src.a);
}