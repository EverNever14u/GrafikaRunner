// Niebo w stylu minimalistycznym: gradient zenit → horyzont, pod horyzontem jednolity kolor mgły (brak „pustki” pod światem),
// duża tarcza słońca (HDR → bloom) przycięta do horyzontu i miękka poświata. Kolory ustawia DayCycleDirector z DayCycleModel.
Shader "ToTheStars/Sky"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.3, 0.6, 0.78, 1)
        _HorizonColor ("Horizon (= fog)", Color) = (0.82, 0.9, 0.92, 1)
        [HDR] _SunColor ("Sun disc (HDR)", Color) = (6, 5.8, 5.3, 1)
        _SunDirection ("Direction towards the sun", Vector) = (0, 0.3, 1, 0)
        _SunSize ("Sun disc radius [deg]", Float) = 3.5
        _HaloSize ("Halo radius [deg]", Float) = 28
        _HaloStrength ("Halo strength", Range(0, 1)) = 0.6
        _GradientPower ("Horizon → zenith curve", Range(0.1, 2)) = 0.45
        _Exposure ("Exposure", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Sky"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _SunColor;
                float4 _SunDirection;
                float _SunSize;
                float _HaloSize;
                half _HaloStrength;
                half _GradientPower;
                half _Exposure;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.direction = input.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.direction);
                float3 sunDir = normalize(_SunDirection.xyz);

                // gradient: horyzont (= mgła) → zenit; pod horyzontem kolor mgły
                half up = saturate(dir.y);
                half3 color = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(up, _GradientPower));

                float angle = degrees(acos(clamp(dot(dir, sunDir), -1.0, 1.0)));
                half sunMax = max(max(_SunColor.r, _SunColor.g), max(_SunColor.b, 1e-3));
                half3 sunTint = _SunColor.rgb / sunMax;

                // poświata: rośnie, gdy słońce zbliża się do horyzontu (w nocy jej nie ma), łagodnie gaśnie pod horyzontem
                half halo = pow(saturate(1.0 - angle / max(_HaloSize, 1e-3)), 3.0);
                half haloFade = smoothstep(-0.15, 0.05, sunDir.y) * smoothstep(-0.06, 0.03, dir.y);
                color += sunTint * halo * _HaloStrength * haloFade;

                // tarcza słońca: wyraźna krawędź (low poly), ostro przycięta do horyzontu — słońce wschodzi zza horyzontu
                half disc = 1.0 - smoothstep(_SunSize - 0.12, _SunSize + 0.12, angle);
                half aboveHorizon = smoothstep(-0.002, 0.002, dir.y);
                color = lerp(color, _SunColor.rgb, disc * aboveHorizon);

                return half4(color * _Exposure, 1.0);
            }
            ENDHLSL
        }
    }
}
