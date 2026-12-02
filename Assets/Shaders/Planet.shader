// Planeta na niebie: nieprzezroczysta, płaskie cieniowanie (low poly) od stałego kierunku światła, poświata na krawędzi, BEZ mgły.
Shader "ToTheStars/Planet"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.55, 0.42, 0.75, 1)
        _LightDir ("Light direction", Vector) = (-0.5, 0.4, -0.6, 0)
        _Brightness ("Brightness", Range(0, 2)) = 1
        _RimColor ("Rim color", Color) = (0.7, 0.8, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+100" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Planet"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _LightDir;
                half _Brightness;
                half4 _RimColor;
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
                float3 n = normalize(i.normalWS);
                half lambert = saturate(dot(n, normalize(-_LightDir.xyz))) * 0.85h + 0.15h;
                half rim = pow(1.0h - saturate(dot(n, normalize(i.viewWS))), 3.0h);
                half3 c = _BaseColor.rgb * lambert * _Brightness + _RimColor.rgb * rim * 0.5h * _Brightness;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
