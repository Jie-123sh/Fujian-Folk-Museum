// 展柜玻璃。Built-in 管线的 Surface shader，半透明 + 只在掠射角加强，
// 这样正对看几乎透明、斜着看才看得出有块玻璃——全屏均匀半透明会糊住展品。
//
// 参数经验值（12/13 截图调）：底透明度 0.05 太淡没有玻璃感，0.16 又会糊住器物，
// 最后取 0.05 底 + 掠射最多再加 0.22，正视仍然能看清展品细节。
Shader "ShanhaiBamin/Glass"
{
    Properties
    {
        _Color ("玻璃色", Color) = (0.70, 0.80, 0.85, 0.05)
        _Glossiness ("光滑度", Range(0, 1)) = 0.95
        _Metallic ("金属度", Range(0, 1)) = 0.0
        _RimPower ("边缘增强", Range(0.5, 8)) = 3.5
        _RimStrength ("边缘强度", Range(0, 1)) = 0.15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0

        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        half _RimPower;
        half _RimStrength;

        struct Input
        {
            float3 viewDir;
            float3 worldNormal;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 v = normalize(IN.viewDir);
            float3 n = normalize(IN.worldNormal);
            float rim = 1.0 - saturate(dot(v, n));

            o.Albedo = _Color.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = saturate(_Color.a + pow(rim, _RimPower) * _RimStrength);

            // 极轻的自发光，让玻璃边缘在暗厅里也能看见轮廓
            o.Emission = _Color.rgb * (_Color.a * 0.3 + pow(rim, _RimPower) * 0.10);
        }
        ENDCG
    }

    FallBack "Transparent/Diffuse"
}
