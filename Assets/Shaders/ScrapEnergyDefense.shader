Shader "SCRAP/Energy Defense URP"
{
    Properties
    {
        _Tint("Energy tint",Color)=(.22,.8,1,1)
        _Strength("Strength",Range(0,1))=1
        _Mode("Armor / barrier / visor",Float)=0
        _Health("Panel integrity",Range(0,1))=1
        _HitTime("Last impact time",Float)=-100
        _HitPoint("Impact UV",Vector)=(.5,.5,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1,-1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; float _Strength,_Mode,_Health,_HitTime; float4 _HitPoint;
            CBUFFER_END
            struct Input { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Varying { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; };
            Varying Vert(Input i)
            {
                Varying o; o.world=TransformObjectToWorld(i.positionOS.xyz); o.positionCS=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(i.normalOS); o.uv=i.uv; return o;
            }
            float Hex(float2 uv)
            {
                float2 s=float2(1,1.7320508);
                float2 a=uv-s*floor(uv/s)-s*.5;
                float2 b=uv-s*floor(uv/s+.5);
                float2 h=dot(a,a)<dot(b,b)?a:b;
                float d=max(abs(h.x),dot(abs(h),float2(.5,.8660254)));
                return smoothstep(.48,.5,d);
            }
            half4 Frag(Varying i):SV_Target
            {
                float time=max(0,_Time.y-_HitTime);
                float hit=exp(-time*6);
                float rim=pow(1-saturate(abs(dot(normalize(i.normal),normalize(GetWorldSpaceViewDir(i.world))))),2);
                float hex=Hex(i.uv*(_Mode>1.5?float2(54,36):float2(24,18)));
                half3 tint=lerp(_Tint.rgb,half3(1,.55,.12),saturate(1-_Health)*.7);
                if(_Mode>.5 && _Mode<1.5)
                {
                    float border=1-smoothstep(.004,.012,min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y)));
                    float grid=max(1-smoothstep(.006,.014,abs(frac(i.uv.x*2)-.5)),1-smoothstep(.006,.014,abs(frac(i.uv.y*2)-.5)));
                    float ripple=exp(-abs(length(i.uv-_HitPoint.xy)-time*1.5)*35)*saturate(1-time*2);
                    float scan=pow(saturate(sin(i.uv.y*200-_Time.y*4)),20)*.02;
                    float alpha=(.025+hex*.035+border*.5+grid*.07+ripple*.55+scan)*_Strength;
                    return half4(tint*(.7+border+hit*.4)+ripple*.7,saturate(alpha));
                }
                if(_Mode>1.5)
                {
                    float edge=smoothstep(.28,.8,length((i.uv-.5)*float2(1.6,1)));
                    return half4(lerp(tint,half3(1,.65,.25),hit*.7),edge*(.035+hex*(.055+hit*.22))*_Strength);
                }
                float glow=.08+rim*.3+hex*.035+hit*.55;
                return half4(lerp(tint,half3(1,1,1),.5+hit*.5)*(1+rim*.3),saturate(glow*_Strength));
            }
            ENDHLSL
        }
    }
}
