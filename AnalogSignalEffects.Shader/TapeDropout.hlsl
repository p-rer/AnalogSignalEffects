#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float Count : packoffset(c0.x);
 float LengthPixels : packoffset(c0.y);
 float ThicknessPixels : packoffset(c0.z);
 float Contrast : packoffset(c0.w);
 float WhiteBias : packoffset(c1.x);
 float HoldTime : packoffset(c1.y);
 float Speed : packoffset(c1.z);
 float Seed : packoffset(c1.w);
 float TimeSeconds : packoffset(c2.x);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 float x=uv0.x/max(uv0.z,1.0e-7);
 float y=uv0.y/max(uv0.w,1.0e-7);
 float bucket=floor(TimeSeconds*max(Speed,0.0)/max(HoldTime,0.05));
 float mask=0.0; float tone=0.0;
 int eventCount=(int)clamp(round(Count),0.0,16.0);
 [loop] for(int i=0;i<eventCount;i++) {
  float fi=(float)i;
  float active=1.0;
  float r1=ASE_Hash(float2(fi,bucket),Seed);
  float r2=ASE_Hash(float2(fi+31.0,bucket),Seed+5.0);
  float r3=ASE_Hash(float2(fi+67.0,bucket),Seed+11.0);
  float yy=r1*(1.0/max(uv0.w,1.0e-7));
  float len=LengthPixels*(0.25+0.75*r3);
  float screenWidth=1.0/max(uv0.z,1.0e-7);
  float start=r2*max(screenWidth-len,1.0);
  float vertical=1.0-smoothstep(ThicknessPixels*0.5,ThicknessPixels*0.5+1.0,abs(y-yy));
  float horizontal=step(start,x)*step(x,start+len);
  float m=vertical*horizontal*active;
  if(m>mask){mask=m;tone=step(1.0-saturate(WhiteBias),ASE_Hash(float2(fi+101.0,bucket),Seed+17.0));}
 }
 float4 src=InputTexture.Sample(InputSampler,uv0.xy);
 if (Count <= 0.0) return src;
 float value=lerp(0.0,1.0,tone)*Contrast+(1.0-Contrast)*0.5;
 float3 replacement=value.xxx;
 return float4(lerp(src.rgb,replacement*src.a,mask),src.a);
}