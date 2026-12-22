Shader "Emberwisp/Cloth"
{
    Properties
    {
        _Center ("Centre", Color) = (1, 0.77, 0.38, 1)
        _Edge ("Edge", Color) = (0.77, 0.33, 0.19, 1)
        _Lamp ("Lamp xy, radius, strength", Vector) = (0, 0, 2, 1)
        _LampColor ("Lamp colour", Color) = (1, 0.85, 0.5, 1)
        _Sway ("Sway", Float) = 1
        _Flash ("Flash", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        ZWrite Off Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Center, _Edge, _Lamp, _LampColor;
            float _Sway, _Flash;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.p = w.xy;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.p;
                float d = length((p - float2(0, 0.4)) / float2(11, 7.2));
                float3 c = lerp(_Center.rgb, _Edge.rgb, saturate(d));
                float fold = sin(p.x * 1.3 + sin(p.y * 0.6 + _Time.y * 0.35 * _Sway) * 1.4 + _Time.y * 0.2 * _Sway);
                c *= 1 + 0.035 * fold;
                float2 weave = sin(p * 170);
                c *= 1 + 0.018 * (weave.x + weave.y);
                float l = length(p - _Lamp.xy) / max(_Lamp.z, 0.01);
                c += _LampColor.rgb * exp(-l * l) * _Lamp.w * 0.45;
                c += _Flash;
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
