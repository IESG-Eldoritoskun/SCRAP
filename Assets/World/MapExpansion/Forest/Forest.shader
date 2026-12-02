Shader "SCRAP/LowPolyForest" {
 Properties { _Wind("Wind",Float)=0.12 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass { Tags {"LightMode"="UniversalForward"} Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct A {float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION;float3 n:TEXCOORD0;float4 c:COLOR;float3 w:TEXCOORD1;float fog:TEXCOORD2;};
 float _Wind;
 V vert(A a){UNITY_SETUP_INSTANCE_ID(a);V o;float3 p=a.p.xyz;p.x+=sin(_Time.y*1.3+TransformObjectToWorld(a.p.xyz).z*.17)*_Wind*a.c.a;
 o.w=TransformObjectToWorld(p);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.c=float4(SRGBToLinear(a.c.rgb),a.c.a);o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target {
 // Leaves close to the lens thin out; trunks and the landscape remain solid.
 float3 cameraDelta=i.w-_WorldSpaceCameraPos;
 if(i.c.a>.5 && dot(cameraDelta,cameraDelta)<3.24){float noise=frac(sin(dot(floor(i.p.xy),float2(12.9898,78.233)))*43758.5453);clip(saturate((length(cameraDelta)-.55)/1.25)-noise-.001);}
 Light l=GetMainLight(TransformWorldToShadowCoord(i.w));half3 color=i.c.rgb;half diffuse=saturate(dot(normalize(i.n),l.direction));half3 lit=color*(SampleSH(i.n)+l.color*(.16+diffuse*.84)*lerp(.35,1,l.shadowAttenuation));return half4(MixFog(lit,i.fog),1);}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
