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
        _StarBrightness ("Night star brightness", Range(0,3)) = 1.2
        _MilkyWayStrength ("Milky Way strength", Range(0,1)) = 0.4
        _CloudSpeed ("Cloud motion multiplier", Range(0,4)) = 1.6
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
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon, _Zenith, _CloudLight, _CloudShade, _Ground;
                float4 _CloudWind, _SunDirection, _SunColor;
                float4 _MoonDirection;
                float _CloudPhase, _SunVisibility, _SunRadius, _MoonVisibility;
                float _StarBrightness, _MilkyWayStrength, _CloudSpeed;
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
                float2 cell=floor(p), f=frac(p); f=f*f*(3.0-2.0*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
                    lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }

            float Hash3(float3 p)
            {
                p=frac(p*0.1031);p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }

            float SpaceNoise(float3 p)
            {
                float3 cell=floor(p),f=frac(p);f=f*f*(3.0-2.0*f);
                return lerp(lerp(lerp(Hash3(cell),Hash3(cell+float3(1,0,0)),f.x),
                    lerp(Hash3(cell+float3(0,1,0)),Hash3(cell+float3(1,1,0)),f.x),f.y),
                    lerp(lerp(Hash3(cell+float3(0,0,1)),Hash3(cell+float3(1,0,1)),f.x),
                    lerp(Hash3(cell+float3(0,1,1)),Hash3(cell+1),f.x),f.y),f.z);
            }

            half3 StarLayer(float2 uv,float face,float scale,float density)
            {
                float2 p=uv*scale, cell=floor(p);
                float seed=Hash(cell+face*47.3);
                float2 starPosition=.2+.6*float2(Hash(cell+face*13.1+19.7),Hash(cell+face*31.7+7.2));
                float sizeSeed=Hash(cell+face*29.1+117.3);
                float radius=lerp(.014,.09,pow(sizeSeed,4.0));
                float pixel=clamp(max(fwidth(p).x,fwidth(p).y),.015,.18);
                float star=(1.0-smoothstep(radius,radius+pixel,length(frac(p)-starPosition)))*step(1.0-density,seed);
                float twinkle=.93+.07*sin(_Time.y*1.4+seed*127.0);
                half3 tint=lerp(half3(.68,.80,1),half3(1,.88,.73),Hash(cell+face+73.1));
                return tint*star*lerp(.15,1.7,pow(sizeSeed,3.0))*twinkle;
            }

            half3 NightSky(float3 direction)
            {
                // Cube projection keeps stars fixed in the sky, with no pole stretching.
                float3 a=abs(direction);float2 uv;float face;
                if(a.x>=a.y && a.x>=a.z){uv=direction.zy/a.x;face=direction.x>0?0:1;}
                else if(a.y>=a.z){uv=direction.xz/a.y;face=direction.y>0?2:3;}
                else{uv=direction.xy/a.z;face=direction.z>0?4:5;}
                uv=uv*.5+.5;
                half3 stars=StarLayer(uv,face,150,.032)+StarLayer(uv+17.3,face,290,.004)*.48;
                float latitude=dot(direction,normalize(float3(.35,.65,.67)));
                float band=exp(-latitude*latitude/0.019);
                float dust=SpaceNoise(direction*19.0+7.4);
                float detail=SpaceNoise(direction*53.0+31.2);
                float glow=band*(.18+.62*dust)*(.55+.45*detail);
                float darkRift=smoothstep(.32,.68,dust);
                half3 galaxy=lerp(half3(.10,.15,.24),half3(.19,.13,.23),detail)*glow*lerp(.32,1.0,darkRift);
                return stars*_StarBrightness+galaxy*_MilkyWayStrength;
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
                float family=Hash(cell+94.1);
                // Compact puffs, broad banks and tall crowns share the low-poly shading.
                q*=family<.33?float2(.98,1.5):family>.72?float2(1.3,.75):float2(1,1);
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
                float2 drift = clock * _CloudWind.xy * 0.19 * _CloudSpeed;
                float2 nearDeck = CloudDeck(p + float2(8.4, 2.7) + drift);
                float2 farDeck = CloudDeck(p * 1.42 + float2(41.2, 15.1) + drift * 0.65) * 0.43;
                float2 clouds = farDeck + nearDeck - farDeck * nearDeck.y;
                float2 wispyUV=p*float2(.72,3.8)+float2(17.3,51.2)+drift*.32;
                float wisps=smoothstep(.57,.80,Noise(wispyUV)+Noise(wispyUV*2.7)*.18)*.26;
                clouds=float2(wisps*.78,wisps)+clouds*(1.0-wisps);
                float cover = clouds.y * smoothstep(0.035, 0.24, direction.y);
                half3 cloudColor = lerp(_CloudShade.rgb, _CloudLight.rgb, saturate(clouds.x / max(clouds.y, 0.001)));
                float alignment = dot(direction, normalize(_SunDirection.xyz));
                float disc = smoothstep(cos(_SunRadius * 1.15), cos(_SunRadius * 0.90), alignment);
                float halo = pow(saturate(alignment), 320.0) * 0.20;
                float transmission = 1.0 - cover * 0.94;
                half3 color = lerp(sky, cloudColor, cover);
                float night=1.0-smoothstep(-.15,.25,normalize(_SunDirection.xyz).y);
                float aboveHorizon=smoothstep(.015,.20,direction.y);
                if(night>.001 && aboveHorizon>.001)
                    color+=NightSky(direction)*night*aboveHorizon*(1.0-cover);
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
