Shader "Custom/SolarSurface"
{
    Properties
    {
        [HDR] _CoreColor ("Hot Yellow-Orange Core", Color) = (3.2, 1.45, 0.12, 1)
        [HDR] _DarkCellColor ("Cooler Orange Convection", Color) = (1.6, 0.32, 0.02, 1)
        [HDR] _RimColor ("Bright Limb / Chromosphere", Color) = (4.5, 1.8, 0.2, 1)

        _NoiseScale ("Plasma Cell Scale", Float) = 6.5
        _ScrollSpeed ("Boiling Speed", Float) = 0.22
        _Displacement ("Edge Ripple Amount", Range(0.0, 0.05)) = 0.012
        _RimPower ("Limb Glow Tightness", Range(0.5, 8.0)) = 2.6
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 localPos   : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 viewDirWS  : TEXCOORD2;
            };

            float4 _CoreColor;
            float4 _DarkCellColor;
            float4 _RimColor;
            float _NoiseScale;
            float _ScrollSpeed;
            float _Displacement;
            float _RimPower;

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                return lerp(
                    lerp(
                        lerp(Hash31(i + float3(0,0,0)), Hash31(i + float3(1,0,0)), f.x),
                        lerp(Hash31(i + float3(0,1,0)), Hash31(i + float3(1,1,0)), f.x),
                        f.y),
                    lerp(
                        lerp(Hash31(i + float3(0,0,1)), Hash31(i + float3(1,0,1)), f.x),
                        lerp(Hash31(i + float3(0,1,1)), Hash31(i + float3(1,1,1)), f.x),
                        f.y),
                    f.z);
            }

            float FBM(float3 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += amp * ValueNoise3D(p);
                    p = p * 2.03 + float3(13.1, 7.4, 5.2);
                    amp *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;

                // Subtle organic edge boiling
                float3 dir = normalize(input.positionOS.xyz);
                float wave = FBM(dir * _NoiseScale + _Time.y * _ScrollSpeed * 1.5);
                float3 displacedOS = input.positionOS.xyz + input.normalOS * ((wave - 0.5) * _Displacement);

                output.positionCS = TransformObjectToHClip(displacedOS);
                output.localPos = dir;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(displacedOS));
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 p = normalize(input.localPos) * _NoiseScale;
                float t = _Time.y * _ScrollSpeed;

                // Two counter-drifting fBm layers for boiling granulation
                float n1 = FBM(p + float3(t, t * 0.6, -t * 0.4));
                float n2 = FBM(p * 1.65 - float3(t * 0.5, -t * 0.8, t * 0.7) + n1 * 1.4);
                float heat = saturate(n2 * 1.35 - 0.15);

                float3 surfaceCol = lerp(_DarkCellColor.rgb, _CoreColor.rgb, heat);

                // Bright chromosphere rim around the silhouette edge
                float ndotv = saturate(dot(normalize(input.normalWS), normalize(input.viewDirWS)));
                float rim = pow(1.0 - ndotv, _RimPower);
                surfaceCol += _RimColor.rgb * rim;

                return float4(surfaceCol, 1.0);
            }
            ENDHLSL
        }
    }
}