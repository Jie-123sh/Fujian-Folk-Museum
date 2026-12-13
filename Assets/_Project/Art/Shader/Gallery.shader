// 全馆唯一的实体材质 shader。
// 由 LightingDirector 通过 Shader.SetGlobalColor("_AmbientTint", c) 驱动，
// 材质本身不持有厅的颜色，所以换厅时全馆材质自动同步。
//
// 关键：_AmbientTint 和 _Highlight 都故意不写进 Properties。
// 一旦写进去，材质资产会存一份自己的值，全局 Set 与 MaterialPropertyBlock 都会被它盖掉，
// 表现是"走进山厅但器物还是白的"，而且极难查。
Shader "ShanhaiBamin/Gallery"
{
    Properties
    {
        _Color ("基础色", Color) = (0.78, 0.78, 0.78, 1)
        _Glossiness ("光滑度", Range(0, 1)) = 0.2
        _Metallic ("金属度", Range(0, 1)) = 0.0
        _HighlightColor ("高亮色", Color) = (1.0, 0.85, 0.50, 1)
        _EmissionStrength ("自发光强度", Range(0, 2)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        // 双面渲染。现在的器物全由基本几何体拼成、是封闭的，关不关剔除结果一样；
        // 但后面要导入下载的模型（纸伞的伞面、船帆、布幔这类单面网格），
        // 不关剔除就会从背面看穿，模型像破了洞。开着只是多画一层背面，
        // 全馆面数不到两万，代价可以忽略。
        Cull Off

        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        fixed4 _HighlightColor;
        half _EmissionStrength;

        // 全局量：Shader.SetGlobalColor 写入，不声明在 Properties 里
        fixed4 _AmbientTint;

        // 全局量：Shader.SetGlobalFloat 写入，0 = 干，1 = 湿。
        // 不写进 Properties 的理由同 _AmbientTint：写进去材质会存一份自己的值，
        // 21 件器物的材质各自盖住全局值，退潮时只有一部分变干，排查极慢。
        half _GlobalWetness;

        // 材质实例量：MaterialPropertyBlock 写入，不声明在 Properties 里
        half _Highlight;

        struct Input
        {
            float3 viewDir;
            float3 worldNormal;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            // 没设置过全局色时它是 (0,0,0)，会把所有东西压成黑色，这里兜一下
            fixed3 tint = _AmbientTint.rgb;
            if (dot(tint, tint) < 0.0001)
            {
                tint = fixed3(1, 1, 1);
            }

            // 1) 底色 = 器物固有色 × 所在厅的环境色。
            //    只用一个乘算就能让海厅整体偏蓝、厝厅整体偏红，不需要给每件器物做两套材质。
            fixed3 albedo = _Color.rgb * tint;

            // 2) 悬停高亮：整体往高亮色偏一点，同时加自发光
            half hl = saturate(_Highlight);
            albedo = lerp(albedo, _HighlightColor.rgb, hl * 0.25);

            // 3) 边缘光：低多边形在暗环境里靠它保住轮廓。
            //    这是替代贴图细节最省的一条，也是全馆视觉统一的关键。
            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), normalize(IN.worldNormal)));

            // 4) 潮气：湿的石头与木头颜色更深、反光更强。乘一个全局系数，
            //    全馆材质一次改完，不需要给每件器物做干湿两套材质。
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
