#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float BandHeight : packoffset(c0.x);
 float HorizontalJitter : packoffset(c0.y);
 float NoiseAmount : packoffset(c0.z);
 float EdgeIrregularity : packoffset(c0.w);
 float Speed : packoffset(c1.x);
 float Seed : packoffset(c1.y);
 float TimeSeconds : packoffset(c1.z);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (HorizontalJitter <= 0.0 && NoiseAmount <= 0.0 && EdgeIrregularity <= 0.0) return InputTexture.Sample(InputSampler,uv0.xy);
 float t=TimeSeconds*max(Speed,0.0);
 float xpix=uv0.x/max(uv0.z,1.0e-7);
 float lineIndex=floor(uv0.y/max(uv0.w,1.0e-7));
 float edgeNoise=(ASE_Noise1(xpix*0.025+floor(t*2.0),Seed)-0.5)*2.0;
 float boundary=1.0-BandHeight+EdgeIrregularity*0.04*edgeNoise;
 float mask=smoothstep(boundary-uv0.w*2.0,boundary+uv0.w*2.0,uv0.y);
 float lineNoise=(ASE_Noise1(lineIndex*0.27+floor(t*8.0),Seed+9.0)-0.5)*2.0;
 float2 uv=uv0.xy+float2(HorizontalJitter*lineNoise*mask*uv0.z,0.0);
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv));
 float carrier=sin(xpix*0.73+lineIndex*1.7+t*9.0);
 float3 yiq=ASE_RGBToYIQ(src.rgb);
 yiq.x+=mask*NoiseAmount*(lineNoise*0.18+carrier*0.08);
 yiq.yz*=1.0-mask*NoiseAmount*0.35;
 return ASE_Premultiply(ASE_YIQToRGB(yiq),src.a);
}