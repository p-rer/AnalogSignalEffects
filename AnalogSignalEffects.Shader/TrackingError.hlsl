#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float BandPosition : packoffset(c0.x);
 float BandHeight : packoffset(c0.y);
 float Displacement : packoffset(c0.z);
 float LumaNoise : packoffset(c0.w);
 float ChromaNoise : packoffset(c1.x);
 float Speed : packoffset(c1.y);
 float Seed : packoffset(c1.z);
 float TimeSeconds : packoffset(c1.w);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (Displacement <= 0.0 && LumaNoise <= 0.0 && ChromaNoise <= 0.0) return InputTexture.Sample(InputSampler,uv0.xy);
 float t=TimeSeconds*max(Speed,0.0);
 float lineIndex=floor(uv0.y/max(uv0.w,1.0e-7));
 float bandCenter=saturate(BandPosition+0.035*sin(t*0.73));
 float halfHeight=max(BandHeight*0.5,uv0.w);
 float mask=1.0-smoothstep(halfHeight,halfHeight+uv0.w*2.0,abs(uv0.y-bandCenter));
 float n=ASE_Noise1(lineIndex*0.19+floor(t*7.0),Seed);
 float n2=ASE_Noise1(lineIndex*0.037+floor(t*2.3)+13.0,Seed+7.0);
 float shift=Displacement*(n-0.5)*2.0*mask;
 float2 uv=uv0.xy+float2(shift*uv0.z,0.0);
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv));
 float3 yiq=ASE_RGBToYIQ(src.rgb);
 float lineFlicker=(ASE_Noise1(lineIndex*0.11+floor(t*9.0),Seed+19.0)-0.5)*2.0;
 yiq.x+=mask*LumaNoise*lineFlicker*0.22;
 yiq.yz*=1.0-mask*ChromaNoise*(0.25+0.75*abs(n2-0.5)*2.0);
 float3 rgb=ASE_YIQToRGB(yiq);
 return ASE_Premultiply(rgb,src.a);
}