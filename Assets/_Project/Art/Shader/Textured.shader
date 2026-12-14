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
        _BumpMap ("法线贴图", 2D) = "bump" {}
        _BumpScale ("法线强度", Range(0, 2)) = 0.6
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
        sampler2D _BumpMap;
        half _BumpScale;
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
            INTERNAL_DATA
            float3 worldPos;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            // 写了 o.Normal 之后 Unity 要求 Input 带 INTERNAL_DATA，
            // 之后世界法线必须走 WorldNormalVector 取，不能直接读 IN.worldNormal。
            float3 wn = WorldNormalVector(IN, float3(0, 0, 1));

            fixed3 tint = _AmbientTint.rgb;
            if (dot(tint, tint) < 0.0001)
            {
                tint = fixed3(1, 1, 1);
            }

            // 世界空间三平面投影：按法线的主导轴选投影面
            float3 n = abs(wn);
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

            fixed2 tuv = uv * _Tiling;
            fixed3 tex = tex2D(_MainTex, tuv).rgb;
            fixed3 texCol = lerp(fixed3(1, 1, 1), tex, _TextureStrength);

            // 法线贴图：切线空间解包后交给 surface shader。
            // 注意：网格的切线来自 Primitive 的默认 UV，和我们这里的世界投影不是一套，
            // 所以法线的"方向"并不精确、但起伏幅度是对的；石/土/木这类噪声纹理
            // 用起来是"表面有颗粒"的观感，不会出现明显错方向的高光。强度压到 0.6。
            fixed3 nrm = UnpackNormal(tex2D(_BumpMap, tuv));
            nrm.xy *= _BumpScale;
            o.Normal = normalize(nrm);

            fixed3 albedo = _Color.rgb * tint * texCol;

            half hl = saturate(_Highlight);
            albedo = lerp(albedo, _HighlightColor.rgb, hl * 0.25);

            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), wn));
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
