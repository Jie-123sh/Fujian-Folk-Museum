// 全馆唯一的实体材质 shader。
// 由 EnvironmentStateController 通过 Shader.SetGlobalFloat("_Wetness", x) 驱动，
// 材质本身不持有湿度值，所以改一个全局值，全馆同步。
//
// 关键：_Wetness 故意不写进 Properties。
// 一旦写进去，材质资产里会存一份自己的值，全局 SetGlobalFloat 就会被它盖掉，
// 表现是"手轮转了但材质没反应"，而且极难查。
Shader "SunkenArchive/Wetness"
{
    Properties
    {
        _Color ("基础色", Color) = (0.78, 0.78, 0.78, 1)
        _Glossiness ("干燥光滑度", Range(0, 1)) = 0.32
        _Metallic ("金属度", Range(0, 1)) = 0.0

        [Header(Wet Behaviour)]
        _WetDarkening ("浸湿后变暗幅度", Range(0, 0.9)) = 0.45
        _WetSmoothnessBoost ("浸湿后光滑度增量", Range(0, 1)) = 0.45
        _WetRimColor ("湿润边缘色", Color) = (0.35, 0.55, 0.6, 1)
        _WetRimStrength ("湿润边缘强度", Range(0, 1)) = 0.45
        _DustTint ("出水后的尘土色", Color) = (0.95, 0.93, 0.88, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        half _WetDarkening;
        half _WetSmoothnessBoost;
        fixed4 _WetRimColor;
        half _WetRimStrength;
        fixed4 _DustTint;

        // 全局量：不声明在 Properties 里
        float _Wetness;

        struct Input
        {
            float3 viewDir;
            float3 worldNormal;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float w = saturate(_Wetness);

            // 1) 底色：越湿越暗。水下东西看着发闷，这是最省事的真实感来源。
            fixed3 albedo = _Color.rgb * (1.0 - w * _WetDarkening);

            // 2) 出水档加一层极淡的尘土色，和"被水泡了几百年"对上
            albedo = lerp(albedo * _DustTint.rgb, albedo, w);

            o.Albedo = albedo;
            o.Metallic = _Metallic;
            o.Smoothness = saturate(lerp(_Glossiness, _Glossiness + _WetSmoothnessBoost, w));
            o.Alpha = _Color.a;

            // 3) 湿润边缘：视线越掠射、越湿，轮廓越亮。
            //    这一条是低多边形风格的关键——它替代了贴图能给的细节。
            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), normalize(IN.worldNormal)));
            half rimFactor = pow(rim, 3.0) * w * _WetRimStrength;
            o.Albedo = lerp(o.Albedo, _WetRimColor.rgb, rimFactor);
        }
        ENDCG
    }

    FallBack "Diffuse"
}
