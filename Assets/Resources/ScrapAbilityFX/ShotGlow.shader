Shader "SCRAP/Shot Glow"
{
    Properties
    {
        [PerRendererData] _FlareShape("Flare shape", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _FlareShape;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fog : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float edge = abs(input.uv.y * 2.0 - 1.0);
                float envelope = smoothstep(0.0, 0.035, input.uv.x) * (1.0 - smoothstep(0.975, 1.0, input.uv.x));
                float core = 1.0 - smoothstep(0.04, 0.23 + fwidth(edge), edge);
                float halo = (1.0 - smoothstep(0.04, 1.0, edge)) * 0.58;
                if (_FlareShape > 0.5)
                {
                    float2 uv = (input.uv - 0.5) * 2.0;
                    float radius = length(uv);
                    envelope = 1.0 - smoothstep(0.30, 1.0, radius);
                    core = 1.0 - smoothstep(0.10, 0.8, length(uv * float2(1.55, 2.6)));
                    halo = 0.72 * envelope;
                }
                half3 glow = input.color.rgb * halo;
                glow += lerp(input.color.rgb, half3(1, 1, 1), 0.64) * (1.45 * core);
                glow *= envelope * input.color.a;
                return half4(MixFogColor(glow, half3(0, 0, 0), input.fog), 0);
            }
            ENDHLSL
        }
    }
}
