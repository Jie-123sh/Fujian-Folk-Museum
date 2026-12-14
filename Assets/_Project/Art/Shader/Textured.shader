// 带贴图的实体材质。
//
// 和 ShanhaiBamin/Gallery 完全同一套驱动变量（_AmbientTint / _GlobalWetness /
// _Highlight），差别只在底色 = 贴图采样 × _Color，而不是纯 _Color。
//
// 为什么用世界空间三平面投影而不是 UV：
// 器物全是 Primitive 拼的，Cube 的默认 UV 是按面 0..1，模型一缩放贴图就被拉长；
// 三平面投影按世界坐标取纹理，任意缩放、旋转下纹理密度都一致（_Tiling = 1 米重复几次），
// 也不需要给每个部件重排 UV。
Shader "ShanhaiBamin/Textured"
{
    Properties
    {
        _MainTex ("贴图", 2D) = "white" {}
        _Color ("基础色", Color) = (0.78, 0.78, 0.78, 1)
        _Glossiness ("光滑度", Range(0, 1)) = 0.2
        _Metallic ("金属度", Range(0, 1)) = 0.0
        _HighlightColor ("高亮色", Color) = (1.0, 0.85, 0.50, 1)
        _EmissionStrength ("自发光强度", Range(0, 2)) = 0.0
        _Tiling ("每米重复次数", Range(0.1, 8)) = 1.0
        _TextureStrength ("贴图强度", Range(0, 1)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        fixed4 _HighlightColor;
        half _EmissionStrength;
        half _Tiling;
        half _TextureStrength;

        fixed4 _AmbientTint;
        half _GlobalWetness;
        half _Highlight;

        struct Input
        {
            float3 viewDir;
            float3 worldNormal;
            float3 worldPos;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 tint = _AmbientTint.rgb;
            if (dot(tint, tint) < 0.0001)
            {
                tint = fixed3(1, 1, 1);
            }

            // 世界空间三平面投影：按法线的主导轴选投影面
            float3 n = abs(IN.worldNormal);
            float2 uv;
            if (n.y > n.x && n.y > n.z)
            {
                uv = IN.worldPos.xz;
            }
            else if (n.x > n.z)
            {
                uv = IN.worldPos.zy;
            }
            else
            {
                uv = IN.worldPos.xy;
            }

            fixed3 tex = tex2D(_MainTex, uv * _Tiling).rgb;
            fixed3 texCol = lerp(fixed3(1, 1, 1), tex, _TextureStrength);

            fixed3 albedo = _Color.rgb * tint * texCol;

            half hl = saturate(_Highlight);
            albedo = lerp(albedo, _HighlightColor.rgb, hl * 0.25);

            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), normalize(IN.worldNormal)));
            half wet = saturate(_GlobalWetness);
            albedo *= lerp(1.0, 0.72, wet);

            o.Albedo = albedo;
            o.Metallic = _Metallic;
            o.Smoothness = saturate(_Glossiness + wet * 0.35);
            o.Alpha = _Color.a;
            o.Emission = _HighlightColor.rgb * hl * 0.35
                       + albedo * rim * 0.12
                       + albedo * _EmissionStrength;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
