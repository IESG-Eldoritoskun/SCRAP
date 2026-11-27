Shader "SCRAP/Cloud Sky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.66, 0.71, 0.76, 1)
        _Zenith ("Zenith", Color) = (0.21, 0.37, 0.56, 1)
        _CloudLight ("Cloud highlights", Color) = (0.91, 0.91, 0.87, 1)
        _CloudShade ("Cloud shadows", Color) = (0.45, 0.49, 0.55, 1)
        _Ground ("Ground haze", Color) = (0.39, 0.43, 0.45, 1)
        _CloudWind ("Cloud wind", Vector) = (0.030, 0.010, 0, 0)
        _CloudPhase ("Cloud time offset", Float) = 0
        _SunDirection ("Sun direction", Vector) = (0.383, 0.643, -0.663, 0)
        [HDR] _SunColor ("Sun color", Color) = (3.4, 2.9, 2.1, 1)
        _SunVisibility ("Sun visibility", Range(0,1)) = 1
        _SunRadius ("Sun angular radius", Range(0.003,0.025)) = 0.011
        _MoonDirection ("Moon direction", Vector) = (0.736, 0.358, -0.575, 0)
        _MoonVisibility ("Moon visibility", Range(0,1)) = 0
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
                float4 _CloudWind, _SunDirection, _SunColor;
                float4 _MoonDirection;
                float _CloudPhase, _SunVisibility, _SunRadius, _MoonVisibility;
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

            // A lobe is a polygon seen from below. Its triangular sectors have flat lighting.
            float2 CloudLobe(float2 p, float2 radius, float pixelSize, float seed, float elevation)
            {
                float2 q = p / radius;
                float2 a = abs(q);
                float edge = max(a.y, dot(a, float2(0.86, 0.50)));
                float width = clamp(pixelSize / min(radius.x, radius.y), 0.008, 0.045);
                float mask = 1.0 - smoothstep(0.985 - width, 0.985 + width, edge);
                float sector = floor((atan2(q.y, q.x + 0.0001) + 3.141593) * 1.2732395 + 0.5);
                float angle = (sector - 4.0) * 0.7853982;
                float2 normal = float2(cos(angle), sin(angle));
                float2 sun = normalize(_SunDirection.xz + float2(0.0001, 0.0001));
                float light = saturate(elevation + dot(normal, sun) * 0.19 + (seed - 0.5) * 0.16);
                return float2(light * mask, mask);
            }

            float2 CloudDeck(float2 p)
            {
                float2 cell = floor(p);
                float seed = Hash(cell + 11.7);
                float2 shape = float2(lerp(0.68, 1.0, seed), lerp(0.48, 1.0, Hash(cell + 52.6)));
                float2 center = float2(0.5, 0.5) + (float2(Hash(cell + 19.4), Hash(cell + 23.1)) - 0.5) * 0.14;
                float2 q = (frac(p) - center) / shape;
                float tilt = (Hash(cell + 57.2) - 0.5) * 0.38;
                q.y += q.x * tilt;
                // Derivatives of the continuous projection avoid seams at cell boundaries.
                float2 footprint = fwidth(p);
                float pixelSize = max(footprint.x / shape.x, footprint.y / shape.y);
                float2 lower = CloudLobe(q - float2(0.032, -0.060), float2(0.34, 0.14), pixelSize, seed, 0.35);
                float2 left = CloudLobe(q - float2(-0.21, 0.01), float2(0.18, 0.125), pixelSize, seed, 0.49);
                float2 crown = CloudLobe(q - float2(-0.045, 0.09), float2(0.235, 0.195), pixelSize, seed, 0.70);
                float2 right = CloudLobe(q - float2(0.22, 0.022), float2(0.178, 0.142), pixelSize, seed, 0.56);
                float2 group = lower + left - lower * left.y;
                group = group + right - group * right.y;
                group = group + crown - group * crown.y;
                return group * step(0.43, seed);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(direction.y), 0.56));
                sky = lerp(sky, _Ground.rgb, smoothstep(0.0, 0.28, -direction.y));
                float2 p = direction.xz / max(0.18, direction.y + 0.14) * float2(1.24, 1.68);
                float clock = _Time.y + _CloudPhase;
                float2 drift = clock * _CloudWind.xy * 0.19;
                float2 nearDeck = CloudDeck(p + float2(8.4, 2.7) + drift);
                float2 farDeck = CloudDeck(p * 1.42 + float2(41.2, 15.1) + drift * 0.65) * 0.43;
                float2 clouds = farDeck + nearDeck - farDeck * nearDeck.y;
                float cover = clouds.y * smoothstep(0.035, 0.24, direction.y);
                half3 cloudColor = lerp(_CloudShade.rgb, _CloudLight.rgb, saturate(clouds.x / max(clouds.y, 0.001)));
                float alignment = dot(direction, normalize(_SunDirection.xyz));
                float disc = smoothstep(cos(_SunRadius * 1.15), cos(_SunRadius * 0.90), alignment);
                float halo = pow(saturate(alignment), 320.0) * 0.20;
                float transmission = 1.0 - cover * 0.94;
                half3 color = lerp(sky, cloudColor, cover);
                color += _SunColor.rgb * (disc + halo) * transmission * _SunVisibility;
                float moonAlignment = dot(direction, normalize(_MoonDirection.xyz));
                float moonDisc = smoothstep(cos(0.016), cos(0.013), moonAlignment);
                float moonHalo = pow(saturate(moonAlignment), 620.0) * 0.06;
                color += half3(0.52, 0.63, 0.81) * (moonDisc + moonHalo) * transmission * _MoonVisibility;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
