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
 float SceneLeft : packoffset(c2.y);
 float SceneTop : packoffset(c2.z);
 float SceneWidth : packoffset(c2.w);
 float SceneHeight : packoffset(c3.x);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 float2 imagePosition=scene.xy-float2(SceneLeft,SceneTop);
 float x=imagePosition.x;
 float y=imagePosition.y;
 float screenWidth=max(SceneWidth,1.0);
 float screenHeight=max(SceneHeight,1.0);
 float transitionRate=min(max(Speed,0.0)/max(HoldTime,0.05),8.0);
 float transition=TimeSeconds*transitionRate;
 float bucket=floor(transition);
 float blend=smoothstep(0.0,1.0,frac(transition));
 float mask=0.0; float tone=0.0;
 int eventCount=(int)clamp(round(Count),0.0,16.0);
 [loop] for(int i=0;i<eventCount;i++) {
  float fi=(float)i;
  float active=1.0;
  float r1=lerp(ASE_Hash(float2(fi,bucket),Seed),ASE_Hash(float2(fi,bucket+1.0),Seed),blend);
  float r2=lerp(ASE_Hash(float2(fi+31.0,bucket),Seed+5.0),ASE_Hash(float2(fi+31.0,bucket+1.0),Seed+5.0),blend);
  float r3=lerp(ASE_Hash(float2(fi+67.0,bucket),Seed+11.0),ASE_Hash(float2(fi+67.0,bucket+1.0),Seed+11.0),blend);
  float yy=r1*screenHeight;
  float len=LengthPixels*(0.25+0.75*r3);
  float start=r2*max(screenWidth-len,1.0);
  float vertical=1.0-smoothstep(ThicknessPixels*0.5,ThicknessPixels*0.5+1.0,abs(y-yy));
  float horizontal=step(start,x)*step(x,start+len);
  float m=vertical*horizontal*active;
  if(m>mask){mask=m;float toneA=ASE_Hash(float2(fi+101.0,bucket),Seed+17.0);float toneB=ASE_Hash(float2(fi+101.0,bucket+1.0),Seed+17.0);tone=lerp(step(1.0-saturate(WhiteBias),toneA),step(1.0-saturate(WhiteBias),toneB),blend);}
 }
 float4 src=InputTexture.Sample(InputSampler,uv0.xy);
 if (Count <= 0.0) return src;
 float value=lerp(0.0,1.0,tone)*Contrast+(1.0-Contrast)*0.5;
 float3 replacement=value.xxx;
 return float4(lerp(src.rgb,replacement*src.a,mask),src.a);
}