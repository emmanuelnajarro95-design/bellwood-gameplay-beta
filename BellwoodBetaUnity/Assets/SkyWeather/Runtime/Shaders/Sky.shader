Shader "SkyWeather/Sky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.22, 0.48, 0.85, 1)
        _HorizonColor ("Horizon Color", Color) = (0.70, 0.82, 0.94, 1)
        _SkyGroundColor ("Ground Color", Color) = (0.15, 0.18, 0.15, 1)

        _SunDirection ("Sun Direction", Vector) = (0, 0.707, -0.707, 0)
        _SunDiscColor ("Sun Disc Color", Color) = (1, 0.95, 0.85, 1)
        _SunSize ("Sun Disc Size", Range(0.005, 0.2)) = 0.04

        _MoonDirection ("Moon Direction", Vector) = (0, -0.707, 0.707, 0)
        _MoonDiscColor ("Moon Disc Color", Color) = (0.85, 0.90, 1.0, 1)
        _MoonSize ("Moon Disc Size", Range(0.005, 0.2)) = 0.035

        _StarIntensity ("Star Intensity", Range(0, 2)) = 1.0
        _NightFactor ("Night Factor", Range(0, 1)) = 0.0

        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.1
        _CloudsEnabled ("Clouds Enabled (0=No, 1=Yes)", Float) = 1.0
        _WindOffset ("Wind Offset", Vector) = (0, 0, 0, 0)
        _LightningFlash ("Lightning Flash", Range(0, 2)) = 0.0
        _SkyFogColor ("Fog Color", Color) = (0.65, 0.78, 0.90, 1)
        _SkyFogBlend ("Fog in the Sky", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "SkyWeatherSkybox"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldDir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ZenithColor;
                float4 _HorizonColor;
                float4 _SkyGroundColor;

                float4 _SunDirection;
                float4 _SunDiscColor;
                float _SunSize;

                float4 _MoonDirection;
                float4 _MoonDiscColor;
                float _MoonSize;

                float _StarIntensity;
                float _NightFactor;

                float _CloudCoverage;
                float _CloudsEnabled;
                float4 _WindOffset;
                float _LightningFlash;
                float4 _SkyFogColor;
                float _SkyFogBlend;
            CBUFFER_END

            // Cheap pseudo-random hash that generates stars without a texture
            float StarHash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            // Simple, cheap procedural noise for clouds in spherical coordinates
            float CloudNoise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);

                float n00 = frac(sin(dot(i, float2(12.9898, 78.233))) * 43758.5453);
                float n10 = frac(sin(dot(i + float2(1.0, 0.0), float2(12.9898, 78.233))) * 43758.5453);
                float n01 = frac(sin(dot(i + float2(0.0, 1.0), float2(12.9898, 78.233))) * 43758.5453);
                float n11 = frac(sin(dot(i + float2(1.0, 1.0), float2(12.9898, 78.233))) * 43758.5453);

                float nx0 = lerp(n00, n10, f.x);
                float nx1 = lerp(n01, n11, f.x);
                return lerp(nx0, nx1, f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // Single-pass instanced VR: each eye gets its index.
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.worldDir = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 dir = normalize(input.worldDir);

                // 1. Base gradient zenith - horizon - ground
                float y = dir.y;
                half3 skyColor;
                if (y >= 0.0)
                {
                    float horizonFactor = pow(1.0 - y, 2.5);
                    skyColor = lerp(_ZenithColor.rgb, _HorizonColor.rgb, horizonFactor);
                }
                else
                {
                    float groundFactor = saturate(-y * 2.0);
                    skyColor = lerp(_HorizonColor.rgb, _SkyGroundColor.rgb, groundFactor);
                }

                // 2. Sun disc
                float sunDot = dot(dir, normalize(_SunDirection.xyz));
                if (sunDot > 0.0)
                {
                    float sunDist = 1.0 - sunDot;
                    float sunRadius = _SunSize * 0.05;
                    float sunEdge = sunRadius * 0.4;
                    float sunHalo = sunRadius * 4.0;

                    // Sharp core and soft halo
                    float disc = 1.0 - smoothstep(sunRadius - sunEdge, sunRadius + sunEdge, sunDist);
                    float halo = (1.0 - smoothstep(0.0, sunHalo, sunDist)) * 0.35;
                    skyColor += _SunDiscColor.rgb * (disc * 1.5 + halo);
                }

                // 3. Moon disc
                float moonDot = dot(dir, normalize(_MoonDirection.xyz));
                if (moonDot > 0.0)
                {
                    float moonDist = 1.0 - moonDot;
                    float moonRadius = _MoonSize * 0.05;
                    float moonEdge = moonRadius * 0.3;
                    float moonHalo = moonRadius * 3.0;

                    float moonDisc = 1.0 - smoothstep(moonRadius - moonEdge, moonRadius + moonEdge, moonDist);
                    float moonHaloAmount = (1.0 - smoothstep(0.0, moonHalo, moonDist)) * 0.25;
                    skyColor += _MoonDiscColor.rgb * (moonDisc * 1.2 + moonHaloAmount) * _NightFactor;
                }

                // 4. Night stars computed procedurally with a spherical hash
                if (_NightFactor > 0.05 && y > 0.05)
                {
                    float3 gridPos = floor(dir * 180.0);
                    float h = StarHash(gridPos);
                    // Only a small fraction of the cells have a star
                    if (h > 0.992)
                    {
                        float brightness = pow((h - 0.992) / 0.008, 2.0);
                        float horizonFade = saturate(y * 3.0);
                        skyColor += half3(0.9, 0.95, 1.0) * (brightness * _StarIntensity * _NightFactor * horizonFade);
                    }
                }

                // 5. 2D cloud layer (only when enabled and above the horizon)
                if (_CloudsEnabled > 0.5 && y > 0.02)
                {
                    // Flat projection onto the sky dome
                    float2 cloudUv = (dir.xz / max(0.1, y + 0.2)) * 0.6 + _WindOffset.xz;
                    float r1 = CloudNoise(cloudUv * 2.5);
                    float r2 = CloudNoise(cloudUv * 5.0 + float2(1.7, 3.2));
                    float fbm = r1 * 0.65 + r2 * 0.35;

                    float threshold = 1.0 - _CloudCoverage;
                    float cloudDensity = saturate((fbm - threshold) / max(0.05, 1.0 - threshold));
                    cloudDensity = smoothstep(0.1, 0.85, cloudDensity);

                    // Cloud lighting (bright by day, dark or moonlit at night)
                    half3 cloudColor = lerp(half3(0.1, 0.12, 0.18), half3(0.92, 0.93, 0.95), saturate(1.0 - _NightFactor * 0.8));
                    if (_LightningFlash > 0.01)
                    {
                        cloudColor += half3(0.8, 0.85, 1.0) * _LightningFlash;
                    }

                    float edgeFade = saturate(y * 4.0);
                    skyColor = lerp(skyColor, cloudColor, cloudDensity * edgeFade * 0.88);
                }

                // 6. Fog: Unity fog does not tint the skybox, so the horizon is blended with the fog color here.
                if (_SkyFogBlend > 0.001)
                {
                    float fogHeight = pow(1.0 - saturate(y), 3.0);
                    skyColor = lerp(skyColor, _SkyFogColor.rgb, saturate(_SkyFogBlend * fogHeight + (y < 0.0 ? _SkyFogBlend : 0.0)));
                }

                // 7. Ambient lightning flash
                if (_LightningFlash > 0.01)
                {
                    skyColor += half3(0.35, 0.40, 0.55) * _LightningFlash;
                }

                return half4(skyColor, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
