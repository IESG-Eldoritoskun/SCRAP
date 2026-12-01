Shader "SCRAP/Loot Rarity Halo"
{
    Properties
    {
        _Tint("Rarity", Color) = (1,1,1,1)
        _Strength("Strength", Float) = .75
        _Shape("Halo, column or spark", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Strength;
                float _Shape;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half fog : TEXCOORD1; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.color = input.color;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float radius = length(input.uv * 2 - 1);
                float pool = pow(saturate(1 - radius), 2) * .38;
                float ring = (1 - smoothstep(.018, .06, abs(radius - .68))) * .56;
                half alpha = (pool + ring) * _Strength;
                half3 tint = _Tint.rgb * 3;
                if (_Shape > .5 && _Shape < 1.5)
                {
                    float axis = saturate(1 - abs(input.uv.x * 2 - 1));
                    float core = pow(axis, 18);
                    float fade = smoothstep(0, .06, input.uv.y) * pow(saturate(1 - input.uv.y), .65);
                    float shimmer = .9 + .1 * sin(input.uv.y * 23 - _Time.y * 3);
                    alpha = (pow(axis, 4) * .35 + core * .55) * fade * shimmer * _Strength;
                    tint = lerp(_Tint.rgb, half3(1,1,1), core * .5) * 4;
                }
                else if (_Shape > 1.5)
                {
                    float2 uv = abs(input.uv * 2 - 1);
                    float star = exp(-uv.x * 22 - uv.y * 4) + exp(-uv.y * 22 - uv.x * 4);
                    alpha = saturate(star) * _Strength;
                    tint = lerp(_Tint.rgb, half3(1,1,1), .28) * 5;
                }
                // Additive effects fade to black rather than adding fog color.
                return half4(MixFogColor(tint * input.color.rgb, half3(0,0,0), input.fog), alpha * input.color.a);
            }
            ENDHLSL
        }
    }
}
