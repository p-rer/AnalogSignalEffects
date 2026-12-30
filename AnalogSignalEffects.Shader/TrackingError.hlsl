#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float BandPosition : packoffset(c0.x);
 float BandHeight : packoffset(c0.y);
 float Displacement : packoffset(c0.z);
 float LumaNoise : packoffset(c0.w);
 float ChromaNoise : packoffset(c1.x);
 float MotionOffset : packoffset(c1.y);
 float Seed : packoffset(c1.z);
 float TimeSeconds : packoffset(c1.w);
 float SceneLeft : packoffset(c2.x);
 float SceneTop : packoffset(c2.y);
 float SceneWidth : packoffset(c2.z);
 float SceneHeight : packoffset(c2.w);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (Displacement <= 0.0 && LumaNoise <= 0.0 && ChromaNoise <= 0.0) return InputTexture.Sample(InputSampler,uv0.xy);
 float t=TimeSeconds;
 float2 imagePosition=scene.xy-float2(SceneLeft,SceneTop);
 float2 imageUv=imagePosition/float2(max(SceneWidth,1.0),max(SceneHeight,1.0));
 float lineIndex=floor(imagePosition.y-MotionOffset);
 float bandCenter=saturate(BandPosition+0.035*sin(t*0.73));
 float halfHeight=max(BandHeight*0.5,1.0/max(SceneHeight,1.0));
 float mask=1.0-smoothstep(halfHeight,halfHeight+2.0/max(SceneHeight,1.0),abs(imageUv.y-bandCenter));
 float n=ASE_Noise1(lineIndex*0.19,Seed);
 float n2=ASE_Noise1(lineIndex*0.037+13.0,Seed+7.0);
 float shift=Displacement*(n-0.5)*2.0*mask;
 float2 uv=uv0.xy+float2(shift*uv0.z,0.0);
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv));
 float3 yiq=ASE_RGBToYIQ(src.rgb);
 float lineFlicker=(ASE_Noise1(lineIndex*0.11+t*2.0,Seed+19.0)-0.5)*2.0;
 yiq.x+=mask*LumaNoise*lineFlicker*0.22;
 yiq.yz*=1.0-mask*ChromaNoise*(0.25+0.75*abs(n2-0.5)*2.0);
 float3 rgb=ASE_YIQToRGB(yiq);
 return ASE_Premultiply(rgb,src.a);
}