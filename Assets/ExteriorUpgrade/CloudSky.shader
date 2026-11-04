Shader "SCRAP/Cloud Sky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.66, 0.71, 0.76, 1)
        _Zenith ("Zenith", Color) = (0.21, 0.37, 0.56, 1)
        _CloudLight ("Cloud highlights", Color) = (0.91, 0.91, 0.87, 1)
        _CloudShade ("Cloud shadows", Color) = (0.45, 0.49, 0.55, 1)
        _Ground ("Ground haze", Color) = (0.39, 0.43, 0.45, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon, _Zenith, _CloudLight, _CloudShade, _Ground;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.direction = positionOS.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1099));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            float CloudField(float2 p)
            {
                float value = 0;
                float weight = 0.53;
                [unroll] for (int i = 0; i < 5; i++)
                {
                    value += Noise(p) * weight;
                    p = mul(float2x2(1.6, -1.2, 1.2, 1.6), p) + 3.7;
                    weight *= 0.49;
                }
                return value;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(direction.y), 0.56));
                sky = lerp(sky, _Ground.rgb, smoothstep(0.0, 0.28, -direction.y));
                float2 p = direction.xz / max(0.18, direction.y + 0.14) * float2(3.7, 5.4);
                p += float2(8.4, 2.7) + _Time.y * float2(0.012, 0.004);
                float density = CloudField(p);
                float cover = smoothstep(0.45, 0.65, density) * smoothstep(0.01, 0.23, direction.y);
                float relief = saturate(0.76 + (density - CloudField(p + float2(-0.15, 0.19))) * 4.0);
                half3 clouds = lerp(_CloudShade.rgb, _CloudLight.rgb, relief);
                return half4(lerp(sky, clouds, cover), 1);
            }
            ENDHLSL
        }
    }
}
