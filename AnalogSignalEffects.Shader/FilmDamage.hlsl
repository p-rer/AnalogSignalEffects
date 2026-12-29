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
 float Speed : packoffset(c1.w);
 float Seed : packoffset(c2.x);
 float TimeSeconds : packoffset(c2.y);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 float t=TimeSeconds*max(Speed,0.0);
 float frame=floor(t*12.0);
 float jx=(ASE_Hash(float2(frame,1.0),Seed)-0.5)*2.0*FrameJitter*uv0.z;
 float jy=(ASE_Hash(float2(frame,2.0),Seed)-0.5)*2.0*FrameJitter*uv0.w;
 float2 uv=uv0.xy+float2(jx,jy);
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv));
 float xpix=uv0.x/max(uv0.z,1.0e-7);
 float ypix=uv0.y/max(uv0.w,1.0e-7);
 float damage=0.0;
 [unroll] for(int i=0;i<12;i++) {
  float fi=(float)i;
  float r=ASE_Hash(float2(fi,frame),Seed+13.0);
  float xx=r*(1.0/max(uv0.z,1.0e-7));
  float width=max(ScratchWidth,0.1)*(0.5+ASE_Hash(float2(fi+9.0,frame),Seed+21.0));
  float wobble=(ASE_Noise1(ypix*0.015+fi,Seed+fi)-0.5)*0.8;
  float line=1.0-smoothstep(width,width+0.8,abs(xpix-(xx+wobble)));
  damage=max(damage,line*step(r,ScratchDensity));
 }
 [unroll] for(int k=0;k<12;k++) {
  float fk=(float)k;
  float dx=ASE_Hash(float2(fk+33.0,frame),Seed+31.0);
  float dy=ASE_Hash(float2(fk+57.0,frame),Seed+37.0);
  float radius=max(DustSize,0.1)*(0.5+0.5*ASE_Hash(float2(fk+81.0,frame),Seed+41.0));
  float dist=length(float2((uv0.x-dx)/max(uv0.z,1.0e-7),(uv0.y-dy)/max(uv0.w,1.0e-7)));
  damage=max(damage,(1.0-smoothstep(radius,radius+0.8,dist))*step(dx,DustDensity));
 }
 float exposure=1.0+ExposureFlicker*(ASE_Noise1(frame*0.7,Seed+51.0)-0.5)*0.24;
 float3 rgb=src.rgb*exposure;
 rgb=lerp(rgb,rgb*(1.0-ScratchContrast),damage);
 rgb=lerp(rgb,float3(1.0,1.0,1.0),damage*ScratchContrast*0.35);
 return ASE_Premultiply(rgb,src.a);
}