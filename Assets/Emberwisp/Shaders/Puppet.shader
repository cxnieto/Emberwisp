Shader "Emberwisp/Puppet"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _Rim ("Rim colour", Color) = (0.93, 0.33, 0.2, 1)
        _RimSize ("Rim size in pixels", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        ZWrite Off Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            float4 _Rim;
            float _RimSize;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                if (_RimSize <= 0) return c;
                float a = 0;
                for (int k = 0; k < 12; k++)
                {
                    float s, t;
                    sincos(k * 0.5235988, s, t);
                    float2 o = float2(s, t) * _MainTex_TexelSize.xy;
                    a = max(a, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + o * _RimSize).a);
                    a = max(a, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + o * _RimSize * 0.55).a);
                }
                a *= i.color.a;
                float alpha = c.a + a * (1 - c.a);
                return float4(lerp(_Rim.rgb, c.rgb, c.a / max(alpha, 0.001)), alpha);
            }
            ENDHLSL
        }
    }
}
