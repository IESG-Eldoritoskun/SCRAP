Shader "SCRAP/Camouflage URP"
{
    Properties
    {
        _BaseMap("Surface",2D)="white"{}
        _BaseColor("Surface tint",Color)=(1,1,1,1)
        _NoiseTex("Packed camouflage noise",2D)="gray"{}
        _Tint("Edge tint",Color)=(0.08,0.75,0.68,1)
        _Cloak("Camouflage",Range(0,1))=0
        _Distortion("Refraction strength",Range(0,.05))=.022
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Tags{"LightMode"="UniversalForward"}
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;float4 _NoiseTex_ST;half4 _BaseColor;half4 _Tint;float _Cloak;float _Distortion;
            CBUFFER_END
            struct Input{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
            struct Varying{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;};
            Varying Vert(Input i){Varying o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);return o;}
            half4 Frag(Varying i):SV_Target
            {
                half3 surface=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                float2 flow=i.world.xy*1.7+float2(_Time.y*.12,-_Time.y*.08);
                half2 noise=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,flow).rg;
                half rim=pow(1-saturate(abs(dot(normalize(i.normal),normalize(GetWorldSpaceViewDir(i.world))))),3);
                float2 screenUV=GetNormalizedScreenSpaceUV(i.positionCS);
                float2 normalVS=mul((float3x3)UNITY_MATRIX_V,normalize(i.normal)).xy;
                float2 ripple=(noise-.5)*.65+normalVS*.35+sin(i.world.yx*16+_Time.y*2)*.12;
                half3 refracted=SampleSceneColor(saturate(screenUV+ripple*_Distortion*_Cloak));
                // Re-render the scenery through the mesh instead of tinting an opaque robot.
                half3 cloaked=refracted+_Tint.rgb*(rim*.065+abs(noise.r-noise.g)*.02);
                return half4(lerp(surface,cloaked,_Cloak),lerp(1,.94,_Cloak));
            }
            ENDHLSL
        }
    }
}
