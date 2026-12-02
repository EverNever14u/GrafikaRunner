// Hologram podglądu dasha: przezroczysty, z poświatą na krawędziach (fresnel), widoczny także przez przeszkody (ZTest Always).
Shader "ToTheStars/Hologram"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.35, 0.95, 1, 0.38)
        _RimStrength ("Rim strength", Range(0, 2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Hologram"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _RimStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.viewWS = GetWorldSpaceViewDir(p.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half rim = 1.0h - saturate(abs(dot(normalize(i.normalWS), normalize(i.viewWS))));
                half4 c = _BaseColor;
                c.rgb += rim * _RimStrength * 0.6h;
                c.a = saturate(c.a * (0.6h + rim * _RimStrength * 1.5h));
                return c;
            }
            ENDHLSL
        }
    }
}
