Shader "SCRAP/Robot Palette"
{
 Properties
 {
  _BaseColor("Tint", Color)=(1,1,1,1)
  _EmissionColor("Damage emission",Color)=(0,0,0,1)
  _SignalColor("Signal",Color)=(0.2,0.85,0.7,1)
  _BaseMap("Base",2D)="white"{}
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor, _EmissionColor, _SignalColor;
   CBUFFER_END
   struct A { float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR; };
   struct V { float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half4 color:COLOR;half fog:TEXCOORD2; };
   V Vert(A a)
   {
    V o;VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);
    o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;o.fog=ComputeFogFactor(p.positionCS.z);return o;
   }
   half4 Frag(V i):SV_Target
   {
    half3 n=normalize(i.normalWS);Light light=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
    half3 base=i.color.rgb*_BaseColor.rgb;
    half3 lighting=max(SampleSH(n),half3(.14,.14,.14))+light.color*saturate(dot(n,light.direction))*light.shadowAttenuation;
    #if defined(_ADDITIONAL_LIGHTS)
    for(uint j=0;j<GetAdditionalLightsCount();j++)
    {
     Light extra=GetAdditionalLight(j,i.positionWS);
     lighting+=extra.color*saturate(dot(n,extra.direction))*extra.distanceAttenuation*extra.shadowAttenuation;
    }
    #endif
    half3 rgb=base*lighting+_SignalColor.rgb*i.color.a*.45+_EmissionColor.rgb;
    return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
