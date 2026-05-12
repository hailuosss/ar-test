// Built-in 管线：高对比、动漫/赛璐璐风格
// 反照率(Albedo)=漫反射主色，通常用 Tiling/贴图；与“金属 PBR 的粗反照”同名不同语境，这里指主色贴图 + 可选调高光

Shader "Custom/AnimeStylized"
{
    Properties
    {
        _Color ("整体染色", Color) = (1,1,1,1)
        _MainTex ("反照率 / 主色 (Albedo)", 2D) = "white" {}
        [Normal] _BumpMap ("法线贴图 (Normal Map)", 2D) = "bump" {}
        _BumpScale ("法线强度", Range(0, 2)) = 1
        _AlbedoSaturation ("主色饱和度 (更高更鲜艳)", Range(0.5, 2)) = 1.45
        _OutputSaturation ("成图饱和度 (提亮后的整体鲜艳度)", Range(1, 1.5)) = 1.12
        _ShadowSteps ("明暗阶梯数 (越大越细腻)", Range(1, 8)) = 3
        _ShadowColor ("暗部色 (乘在反照率上)", Color) = (0.35, 0.4, 0.55, 1)
        _MidBoost ("亮部提对比", Range(0, 0.4)) = 0.1
        _StylizedSpecColor ("高光颜色", Color) = (1,1,1,1)
        _Glossiness ("高光锐利度 (越大越细)", Range(1, 256)) = 64
        _StylizedSpecInt ("高光强度", Range(0, 2)) = 0.5
        _RimColor ("边缘光", Color) = (0.55, 0.75, 1, 1)
        _RimPower ("边缘范围", Range(0.5, 8)) = 2.5
        _RimStrength ("边缘强度", Range(0, 2)) = 0.4
        _GradBlend ("整体渐变混合", Range(0, 1)) = 0.35
        _GradColorA ("渐变颜色 A (沿 t=0 一侧)", Color) = (1, 0.9, 0.95, 1)
        _GradColorB ("渐变颜色 B (沿 t=1 一侧)", Color) = (0.8, 0.92, 1, 1)
        _GradObjectVsWorld ("0物体空间 1世界空间 (中间值靠左)", Range(0, 1)) = 0
        _GradDir ("渐变方向 XYZ", Vector) = (0, 1, 0, 0)
        _GradScale ("沿方向缩放 (色带疏密, 大则密)", Range(0, 2)) = 1
        _GradBias ("沿方向平移 (整体滑向 A 或 B)", Range(-1, 1)) = 0

    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf AnimeStylized fullforwardshadows vertex:vert
        #pragma target 3.0

        #include "UnityCG.cginc"

        sampler2D _MainTex;
        sampler2D _BumpMap;
        half4 _Color;
        half _BumpScale;
        half _ShadowSteps;
        half4 _ShadowColor;
        half _MidBoost;
        half4 _StylizedSpecColor;
        half _Glossiness;
        half _StylizedSpecInt;
        half4 _RimColor;
        half _RimPower;
        half _RimStrength;
        half _AlbedoSaturation;
        half _OutputSaturation;
        half _GradBlend;
        half4 _GradColorA;
        half4 _GradColorB;
        half _GradObjectVsWorld;
        float4 _GradDir;
        half _GradScale;
        half _GradBias;

        inline half3 ApplySaturation(half3 c, half sat)
        {
            half lum = dot(c, half3(0.2126729, 0.7151522, 0.0721750));
            return lerp(lum.xxx, c, sat);
        }

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 viewDir;
            float3 localPos;
            float3 worldPos;
        };

        void vert(inout appdata_tan v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.localPos = v.vertex.xyz;
            o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            half4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = ApplySaturation(c.rgb, _AlbedoSaturation);
            if (_GradBlend > 0.001h)
            {
                float3 p = (_GradObjectVsWorld < 0.5f) ? IN.localPos : IN.worldPos;
                float3 gdir = _GradDir.xyz;
                gdir = (dot(gdir, gdir) > 1e-5f) ? normalize(gdir) : float3(0, 1, 0);
                half t = (half)dot(p, gdir) * _GradScale + _GradBias;
                t = saturate(t);
                half3 grad = lerp(_GradColorA.rgb, _GradColorB.rgb, t);
                o.Albedo = lerp(o.Albedo, o.Albedo * grad, _GradBlend);
            }
            o.Alpha = c.a;
            o.Gloss = _Glossiness;
            o.Specular = _StylizedSpecInt;

            half3 n = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            n.xy *= _BumpScale;
            o.Normal = n;
        }

        // 阶跃明暗 + 锐高光 + 边缘光
        half4 LightingAnimeStylized(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half3 n = normalize(s.Normal);
            half3 l = normalize(lightDir);
            half3 v = normalize(viewDir);
            half ndl = dot(n, l) * 0.5h + 0.5h;
            // 阶梯
            half steps = max(1.0h, (half)_ShadowSteps);
            half k = floor(ndl * steps) / steps;
            k = clamp(k + _MidBoost, 0, 1);
            // 与暗部色混合
            half3 albedo = s.Albedo;
            half3 baseLit = lerp(_ShadowColor.rgb * albedo, albedo, k);

            // Blinn-Phong 条带高光
            half3 h = normalize(l + v);
            half ndh = saturate(dot(n, h));
            half specMask = pow(ndh, s.Gloss) * s.Specular;
            specMask *= s.Specular > 0.001h;
            half3 spec = _StylizedSpecColor.rgb * specMask;

            // 边缘
            half rim = 1.0h - saturate(dot(n, v));
            rim = pow(rim, _RimPower) * _RimStrength;
            half3 rimCol = _RimColor.rgb * rim * albedo;

            half3 lightC = _LightColor0.rgb;
            half3 direct = (baseLit * lightC) + (spec * lightC) + rimCol;
            direct *= (atten);
            // 自暗面保留少量非光照底色，避免全黑
            direct += albedo * 0.04h;

            direct = ApplySaturation(direct, _OutputSaturation);

            return half4(direct, s.Alpha);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
