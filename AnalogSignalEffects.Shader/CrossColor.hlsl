#include "AnalogSignalCommon.hlsli"
Texture2D InputTexture : register(t0);
SamplerState InputSampler : register(s0);
cbuffer constants : register(b0) {
 float Sensitivity : packoffset(c0.x);
 float Hue : packoffset(c0.y);
 float Saturation : packoffset(c0.z);
 float SpatialScale : packoffset(c0.w);
 float LinePhase : packoffset(c1.x);
 float TimeSeconds : packoffset(c1.y);
 float SceneLeft : packoffset(c1.z);
 float SceneTop : packoffset(c1.w);
 float SceneWidth : packoffset(c2.x);
 float SceneHeight : packoffset(c2.y);
};
float4 main(float4 pos:SV_POSITION,float4 scene:SCENE_POSITION,float4 uv0:TEXCOORD0):SV_Target {
 if (Sensitivity <= 0.0) return InputTexture.Sample(InputSampler,uv0.xy);
 float2 px=max(uv0.zw,1.0e-7);
 float2 d=float2(px.x*max(SpatialScale,1.0),0.0);
 float4 center=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv0.xy));
 float4 left=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv0.xy-d));
 float4 right=ASE_Unpremultiply(InputTexture.Sample(InputSampler,uv0.xy+d));
 float y0=ASE_RGBToYIQ(center.rgb).x;
 float yl=ASE_RGBToYIQ(left.rgb).x;
 float yr=ASE_RGBToYIQ(right.rgb).x;
 float high=y0-0.5*(yl+yr);
 float edge=saturate(abs(high)*4.0);
 float2 imagePosition=scene.xy-float2(SceneLeft,SceneTop);
 float xPixels=imagePosition.x;
 float lineIndex=floor(imagePosition.y);
 float carrier=6.2831853*xPixels/max(SpatialScale*2.0,1.0)+lineIndex*3.14159265+LinePhase*0.0174532925+TimeSeconds*0.15;
 float2 falseChroma=high*float2(cos(carrier),sin(carrier));
 float3 yiq=ASE_RGBToYIQ(center.rgb);
 float s,c; sincos(Hue*0.0174532925,s,c);
 float2 rotated=float2(falseChroma.x*c-falseChroma.y*s,falseChroma.x*s+falseChroma.y*c);
 yiq.yz+=rotated*Sensitivity*Saturation*(0.35+0.65*edge);
 return ASE_Premultiply(ASE_YIQToRGB(yiq),center.a);
}