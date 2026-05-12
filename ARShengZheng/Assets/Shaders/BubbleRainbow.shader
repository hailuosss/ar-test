// URP · 半透明泡泡：彩虹渐变 + 时间变色 + 透明度呼吸 + 菲涅耳光
Shader "Custom/BubbleRainbow"
{
    Properties
    {
        [MainTexture] _MainTex ("主贴图 (可选)", 2D) = "white" {}
        [MainColor] _BaseColor ("基础颜色", Color) = (1, 1, 1, 1)
        // SpriteRenderer / 许多组件通过 _Color（MaterialPropertyBlock）上色，不写进 Shader 的材质改色会变“无用”
        [HideInInspector] _Color ("叠加颜色 (_Color)", Color) = (1, 1, 1, 1)

        _RainbowIntensity ("彩虹叠加强度", Range(0, 1)) = 1
        _HueSpeed ("颜色变化速度", Range(0, 3)) = 0.7
        _GradientScale ("渐变密度", Range(0.5, 8)) = 2.2
        _GradientScroll ("渐变流动速度", Range(-3, 3)) = 0.6

        _AlphaBase ("基础透明度", Range(0, 1)) = 0.45
        _AlphaPulseAmp ("透明度变化幅度", Range(0, 1)) = 0.2
        _AlphaPulseSpeed ("透明度变化速度", Range(0, 8)) = 1.6

        _RimColor ("边缘高光颜色", Color) = (1, 1, 1, 1)
        _RimPower ("边缘范围", Range(0.5, 8)) = 3.0
        _RimStrength ("边缘强度", Range(0, 2)) = 0.9
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "UniversalMaterialType" = "Unlit"
        }
        LOD 200

        Pass
        {
            Name "UniversalForwardBubble"
            Tags { "LightMode" = "UniversalForwardOnly" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half3 viewDirWS : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _BaseColor;
                half4 _Color;
                half _RainbowIntensity;
                half _HueSpeed;
                half _GradientScale;
                half _GradientScroll;
                half _AlphaBase;
                half _AlphaPulseAmp;
                half _AlphaPulseSpeed;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
            CBUFFER_END

            // Unity 语义 HSV→RGB（h∈[0,1]，与 Color.HSVToRGB 一致），避免色相算错整块偏红
            float3 HsvHueToRgb(float h)
            {
                float3 rgb = saturate(abs((frac(float3(h, h, h) + float3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0)) - float3(1.0, 1.0, 1.0));
                return rgb;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs vin = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs nin = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vin.positionCS;
                output.positionWS = vin.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.normalWS = nin.normalWS;
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(vin.positionWS);

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

                // 部分环境下仅用 _TimeParameters 会不可靠；与时间轴 _Time.y 取较大值，避免动画停住导致色相卡死在 0（整面偏红）
                half tAnim = max(_TimeParameters.x, _Time.y);
                half3 gradDir = normalize(float3(0.35, 1.0, 0.2));

                half gradWs = dot(input.positionWS, gradDir);
                // UV 叠加上去：避免世界坐标几乎不变或大平面时整块同一色相（看起来“永远是红”）
                half gradUv = dot(input.uv, float2(1.713, 0.871));
                half hue = frac(gradWs * _GradientScale + gradUv * _GradientScale + tAnim * (_HueSpeed + _GradientScroll));

                half3 rainbow = HsvHueToRgb(hue);

                // _BaseColor = 材质里「基础颜色」；_Color = Inspector 精灵/粒子等顶点色传入
                half3 baseCol = texCol.rgb * _BaseColor.rgb * _Color.rgb;

                half3 rainbowMix = baseCol * lerp(half3(1, 1, 1), rainbow, _RainbowIntensity);

                half3 n = normalize(input.normalWS);
                half3 vd = normalize(input.viewDirWS);
                half rim = pow(1.0h - saturate(dot(n, vd)), _RimPower) * _RimStrength;

                half3 albedo = rainbowMix + _RimColor.rgb * rim;

                half pulse = sin(tAnim * _AlphaPulseSpeed + gradWs * 2.0 + gradUv * 3.14159h) * 0.5h + 0.5h;
                half alpha = _AlphaBase + (pulse - 0.5h) * 2.0h * _AlphaPulseAmp;
                alpha = saturate(alpha) * texCol.a * _BaseColor.a * _Color.a;

                return half4(albedo, alpha);
            }

            ENDHLSL
        }
    }

    FallBack Off
}
