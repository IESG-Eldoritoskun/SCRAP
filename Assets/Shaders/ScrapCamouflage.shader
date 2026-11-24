Shader "SCRAP/Camouflage URP"
{
    Properties
    {
        _BaseMap("Surface",2D)="white"{}
        _BaseColor("Surface tint",Color)=(1,1,1,1)
        _NoiseTex("Packed camouflage noise",2D)="gray"{}
        _Tint("Edge tint",Color)=(0.08,0.75,0.68,1)
        _Cloak("Camouflage",Range(0,1))=0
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
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;float4 _NoiseTex_ST;half4 _BaseColor;half4 _Tint;float _Cloak;
            CBUFFER_END
            struct Input{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
            struct Varying{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;};
            Varying Vert(Input i){Varying o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);return o;}
            half4 Frag(Varying i):SV_Target
            {
                half3 surface=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                half noise=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.world.xz*.8+float2(_Time.y*.09,_Time.y*.06)).r;
                half rim=pow(1-saturate(abs(dot(normalize(i.normal),normalize(GetWorldSpaceViewDir(i.world))))),3);
                half scan=pow(saturate(sin(i.world.y*28-_Time.y*3)),12);
                half alpha=lerp(1,.025+rim*.27+scan*noise*.07,_Cloak);
                return half4(lerp(surface,surface*.15+_Tint.rgb*(rim*.65+scan*.15),_Cloak),alpha);
            }
            ENDHLSL
        }
    }
}
