Shader "Custom/AntiPhaseField"
{
    Properties
    {
        [HDR] _FieldColor ("Field Color", Color) = (2.0, 0.3, 0.2, 1)
        _Fade ("Fade", Range(0, 1)) = 1
        _BaseAlpha ("Base Alpha", Range(0, 1)) = 0.15
        _LineCount ("Scan Line Count", Float) = 12
        _ScrollSpeed ("Scroll Speed", Float) = 0.3
        _FresnelPower ("Edge Glow Power", Float) = 3
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _FieldColor;
                half _Fade;
                half _BaseAlpha;
                half _LineCount;
                half _ScrollSpeed;
                half _FresnelPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 n = normalize(IN.normalWS);

                // glowing edges (abs() so the back faces glow too)
                half fresnel = pow(1.0 - saturate(abs(dot(n, viewDir))), _FresnelPower);

                // scan lines that slide upward, based on world height so spacing stays even at any scale
                half sweep = frac(IN.positionWS.y * _LineCount + _Time.y * _ScrollSpeed * _LineCount);
                half band = smoothstep(0.6, 1.0, 1.0 - abs(sweep - 0.5) * 2.0);

                half alpha = saturate(_BaseAlpha + band * 0.25 + fresnel * 0.6) * _Fade;
                return half4(_FieldColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}