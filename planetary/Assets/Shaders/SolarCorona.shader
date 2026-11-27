Shader "Custom/SolarCorona"
{
    Properties
    {
        [HDR] _InnerCorona ("Inner Corona Color", Color) = (2.2, 0.75, 0.08, 1)
        _OuterCorona ("Outer Haze Color", Color) = (0.45, 0.09, 0.01, 1)
        _Falloff ("Glow Falloff", Range(1.0, 10.0)) = 4.2
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            float4 _InnerCorona;
            float4 _OuterCorona;
            float _Falloff;

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv * 2.0 - 1.0; // [-1, 1] centered
                return o;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float r = length(input.uv);
                if (r > 1.0) discard;

                float glow = pow(saturate(1.0 - r), _Falloff);
                float3 col = lerp(_OuterCorona.rgb, _InnerCorona.rgb, glow) * glow;
                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }
}