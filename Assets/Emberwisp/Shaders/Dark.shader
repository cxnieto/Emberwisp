Shader "Emberwisp/Dark"
{
    Properties
    {
        _Lamp ("Lamp xy, radius", Vector) = (0, 0, 3, 0)
        _Amount ("Amount", Range(0, 1)) = 0
        _Night ("Night", Color) = (0.03, 0.02, 0.04, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        ZWrite Off Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Lamp, _Night;
            float _Amount;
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
                float d = length(i.p - _Lamp.xy) / max(_Lamp.z, 0.01);
                return float4(_Night.rgb, smoothstep(0.35, 1.15, d) * _Amount);
            }
            ENDHLSL
        }
    }
}
