#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float BandHeight : packoffset(c0.x);
 float HorizontalJitter : packoffset(c0.y);
 float NoiseAmount : packoffset(c0.z);
 float EdgeIrregularity : packoffset(c0.w);
 float Seed : packoffset(c1.x);
 float TimeSeconds : packoffset(c1.y);
 float SceneLeft : packoffset(c1.z);
 float SceneTop : packoffset(c1.w);
 float SceneWidth : packoffset(c2.x);
 float SceneHeight : packoffset(c2.y);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (HorizontalJitter <= 0.0 && NoiseAmount <= 0.0 && EdgeIrregularity <= 0.0) return InputTexture.Sample(InputSampler,uv0.xy);
 float t=TimeSeconds;
 float2 imagePosition=scene.xy-float2(SceneLeft,SceneTop);
 float2 imageUv=imagePosition/float2(max(SceneWidth,1.0),max(SceneHeight,1.0));
 float lineIndex=floor(imagePosition.y);
 float edgeNoise=(ASE_Noise1(imagePosition.x*0.025+t*0.12,Seed)-0.5)*2.0;
 float boundary=1.0-BandHeight+EdgeIrregularity*0.005*edgeNoise;
 float feather=1.0/max(SceneHeight,1.0);
 float mask=smoothstep(boundary-feather,boundary+feather,imageUv.y);
 float lineNoise=(ASE_Noise1(lineIndex*0.27+t*2.0,Seed+9.0)-0.5)*2.0;
 float2 uv=uv0.xy+float2(HorizontalJitter*lineNoise*mask*uv0.z,0.0);
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv));
 float rfNoise=(ASE_Noise1(imagePosition.x*0.23+lineIndex*0.11+t*11.0,Seed+13.0)-0.5)*2.0;
 float3 yiq=ASE_RGBToYIQ(src.rgb);
 yiq.x=lerp(yiq.x,0.5+rfNoise*0.45,mask*NoiseAmount);
 yiq.yz*=1.0-mask*NoiseAmount*0.9;
 return ASE_Premultiply(ASE_YIQToRGB(yiq),src.a);
}
