Shader "Skybox/ProceduralStarfield"
{
    Properties
    {
        [Header(Background)]
        _BackgroundColor ("Space Color", Color) = (0, 0, 0, 1)

        [Header(Star Layer 1 Dense Faint)]
        _Density1 ("Grid Density 1", Float) = 65.0
        _StarSize1 ("Max Star Radius 1", Range(0.01, 0.25)) = 0.065
        _Brightness1 ("Brightness 1", Float) = 1.4
        _Probability1 ("Spawn Chance 1", Range(0.0, 1.0)) = 0.45

        [Header(Star Layer 2 Medium)]
        _Density2 ("Grid Density 2", Float) = 32.0
        _StarSize2 ("Max Star Radius 2", Range(0.01, 0.25)) = 0.085
        _Brightness2 ("Brightness 2", Float) = 2.8
        _Probability2 ("Spawn Chance 2", Range(0.0, 1.0)) = 0.35

        [Header(Star Layer 3 Bright Giants)]
        _Density3 ("Grid Density 3", Float) = 14.0
        _StarSize3 ("Max Star Radius 3", Range(0.01, 0.25)) = 0.11
        _Brightness3 ("Brightness 3", Float) = 5.0
        _Probability3 ("Spawn Chance 3", Range(0.0, 1.0)) = 0.20

        [Header(Color and Twinkle)]
        _ColorSaturation ("Color Saturation", Range(0.0, 1.5)) = 0.85
        _TwinkleSpeed ("Twinkle Speed", Float) = 1.2
        _TwinkleAmount ("Twinkle Amount", Range(0.0, 1.0)) = 0.25
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir    : TEXCOORD0;
            };

            float4 _BackgroundColor;

            float _Density1, _StarSize1, _Brightness1, _Probability1;
            float _Density2, _StarSize2, _Brightness2, _Probability2;
            float _Density3, _StarSize3, _Brightness3, _Probability3;

            float _ColorSaturation;
            float _TwinkleSpeed;
            float _TwinkleAmount;

            // Deterministic 3D hash returning 3 pseudo-random floats in [0, 1]
            float3 Hash33(float3 p)
            {
                p = float3(
                    dot(p, float3(127.1, 311.7, 74.7)),
                    dot(p, float3(269.5, 183.3, 246.1)),
                    dot(p, float3(113.5, 271.9, 124.6))
                );
                return frac(sin(p) * 43758.5453123);
            }

            // Realistic stellar color ramp from temperature value t in [0, 1]
            float3 GetStarColor(float t)
            {
                float3 redOrange = float3(1.00, 0.45, 0.22); // M/K class
                float3 warmGold  = float3(1.00, 0.82, 0.55); // G class
                float3 pureWhite = float3(1.00, 0.98, 0.96); // F/A class
                float3 blueWhite = float3(0.62, 0.80, 1.00); // B/O class

                float3 col;
                if (t < 0.25)
                    col = lerp(redOrange, warmGold, t / 0.25);
                else if (t < 0.65)
                    col = lerp(warmGold, pureWhite, (t - 0.25) / 0.40);
                else
                    col = lerp(pureWhite, blueWhite, (t - 0.65) / 0.35);

                return lerp(float3(1.0, 1.0, 1.0), col, _ColorSaturation);
            }

            float3 EvaluateStarLayer(float3 dir, float density, float maxRadius, float brightness, float probability, float seedOffset)
            {
                float3 p = dir * density + seedOffset;
                float3 cellId = floor(p);
                float3 cellLocal = frac(p);

                float3 colAccum = 0.0;

                // Search 3x3x3 neighbor cells so stars near cell boundaries are never clipped
                [unroll]
                for (int z = -1; z <= 1; z++)
                {
                    [unroll]
                    for (int y = -1; y <= 1; y++)
                    {
                        [unroll]
                        for (int x = -1; x <= 1; x++)
                        {
                            float3 neighbor = float3(x, y, z);
                            float3 id = cellId + neighbor;
                            float3 rnd = Hash33(id);

                            // Cull empty cells based on spawn probability
                            if (rnd.x > probability)
                                continue;

                            // Randomize position inside cell (padded slightly from edges)
                            float3 starPos = neighbor + lerp(0.15, 0.85, rnd);
                            float dist = length(starPos - cellLocal);

                            // Vary star radius and intensity per star
                            float sizeFactor = lerp(0.35, 1.0, frac(rnd.y * 17.31));
                            float radius = maxRadius * sizeFactor;

                            if (dist < radius)
                            {
                                // Crisp core + soft circular falloff
                                float normDist = dist / radius;
                                float core = smoothstep(1.0, 0.15, normDist);
                                core = pow(core, 2.2);

                                float twinkle = 1.0 - _TwinkleAmount * (0.5 + 0.5 * sin(_Time.y * _TwinkleSpeed + rnd.z * 62.83));
                                float lum = brightness * sizeFactor * core * twinkle;

                                float3 starCol = GetStarColor(frac(rnd.x * 31.7 + rnd.y * 13.1));
                                colAccum += starCol * lum;
                            }
                        }
                    }
                }

                return colAccum;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.viewDir = input.positionOS.xyz;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.viewDir);

                float3 color = _BackgroundColor.rgb;
                color += EvaluateStarLayer(dir, _Density1, _StarSize1, _Brightness1, _Probability1, 0.0);
                color += EvaluateStarLayer(dir, _Density2, _StarSize2, _Brightness2, _Probability2, 19.37);
                color += EvaluateStarLayer(dir, _Density3, _StarSize3, _Brightness3, _Probability3, 47.83);

                return float4(color, 1.0);
            }
            ENDHLSL
        }
    }
}