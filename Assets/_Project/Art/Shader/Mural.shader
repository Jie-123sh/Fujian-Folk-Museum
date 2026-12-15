// 圆厅环绕壁画的实体材质（吃实时灯光，UV 直接采一张长条全景）。
//
// 不用 Textured.shader 的世界空间三平面：那套按米平铺，适合器物与墙面小纹理；
// 壁画是一整幅 360° 长卷，必须严格按墙的柱面 UV 采样，一张图绕完一圈。
// 颜色乘全局 _AmbientTint，换厅时与其它材质一起变色；另留一点自发光，
// 免得远离灯具的廊下段糊成一团黑。
Shader "ShanhaiBamin/Mural"
{
    Properties
    {
        _MainTex ("环绕壁画", 2D) = "white" {}
        _Color ("色调", Color) = (1, 1, 1, 1)
        _Glossiness ("光滑度", Range(0, 1)) = 0.04
        _Emission ("自发光", Range(0, 1)) = 0.16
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
        half _Emission;

        fixed4 _AmbientTint;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
            float3 worldNormal;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 tint = _AmbientTint.rgb;
            if (dot(tint, tint) < 0.0001)
            {
                tint = fixed3(1, 1, 1);
            }

            fixed3 c = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb * tint;

            o.Albedo = c;
            o.Metallic = 0.0;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;
            o.Emission = c * _Emission;
        }
        ENDCG
    }

    FallBack "Diffuse"
}