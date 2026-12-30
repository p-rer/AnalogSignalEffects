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
 float MotionOffset : packoffset(c1.w);
 float Seed : packoffset(c2.x);
 float TimeSeconds : packoffset(c2.y);
 float SceneLeft : packoffset(c2.z);
 float SceneTop : packoffset(c2.w);
 float SceneWidth : packoffset(c3.x);
 float SceneHeight : packoffset(c3.y);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (ScratchDensity <= 0.0 && DustDensity <= 0.0 && FrameJitter <= 0.0 && ExposureFlicker <= 0.0) return InputTexture.Sample(InputSampler,uv0.xy);
 float t=TimeSeconds;
 float2 imagePosition=scene.xy-float2(SceneLeft,SceneTop);
 float patternY=imagePosition.y-MotionOffset;
 float screenWidth=max(SceneWidth,1.0);
 float screenHeight=max(SceneHeight,1.0);
 float jx=(ASE_Noise1(t*3.0,Seed+1.0)-0.5)*2.0*FrameJitter*uv0.z;
 float jy=(ASE_Noise1(t*3.0,Seed+2.0)-0.5)*2.0*FrameJitter*uv0.w;
 float2 uv=uv0.xy+float2(jx,jy);
 float4 src=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv));
 float xpix=imagePosition.x;
 float ypix=patternY;
 float damage=0.0;
 [unroll] for(int i=0;i<8;i++) {
  float fi=(float)i;
  float r=ASE_Hash(float2(fi,0.0),Seed+13.0);
  float scratchActive=ScratchDensity<=0.0?0.0:1.0-smoothstep(ScratchDensity-0.02,ScratchDensity+0.02,r);
  if(scratchActive>0.0) {
   float xx=ASE_Hash(float2(fi+19.0,0.0),Seed+17.0)*screenWidth;
   float width=max(ScratchWidth,0.1)*(0.5+ASE_Hash(float2(fi+23.0,0.0),Seed+21.0));
   float wobble=(ASE_Noise1(ypix*0.015+fi,Seed+fi)-0.5)*0.8;
   float lineIndex=1.0-smoothstep(width,width+0.8,abs(xpix-(xx+wobble)));
   damage=max(damage,lineIndex*scratchActive);
  }
 }
 [unroll] for(int k=0;k<8;k++) {
  float fk=(float)k;
  float densityRandom=ASE_Hash(float2(fk+31.0,0.0),Seed+31.0);
  float dustActive=DustDensity<=0.0?0.0:1.0-smoothstep(DustDensity-0.02,DustDensity+0.02,densityRandom);
  if(dustActive>0.0) {
   float dustX=ASE_Hash(float2(fk+37.0,0.0),Seed+37.0);
   float dustY=ASE_Hash(float2(fk+43.0,0.0),Seed+43.0);
   float radius=max(DustSize,0.1)*(0.5+0.5*ASE_Hash(float2(fk+47.0,0.0),Seed+47.0));
   float dist=length(float2(xpix-dustX*screenWidth,ypix-dustY*screenHeight));
   damage=max(damage,(1.0-smoothstep(radius,radius+0.8,dist))*dustActive);
  }
 }
 float exposure=1.0+ExposureFlicker*(ASE_Noise1(t*1.5,Seed+51.0)-0.5)*0.24;
 float3 rgb=src.rgb*exposure;
 rgb=lerp(rgb,rgb*(1.0-ScratchContrast),damage);
 rgb=lerp(rgb,float3(1.0,1.0,1.0),damage*ScratchContrast*0.35);
 return ASE_Premultiply(rgb,src.a);
}