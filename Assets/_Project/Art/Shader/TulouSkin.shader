// 土楼模型的两张大面：夯土环墙、青瓦坡顶。
//
// 为什么不用 Assets/_Project/Art/Shader/Textured.shader（馆里器物通用那支）：
// 它走世界空间三平面投影，对"缩放过的方块"是对的，对回转面是错的——
//
//   1. 竖直圆墙：三平面按 |n.x| / |n.z| 谁大挑投影面，绕一圈会换四次轴，
//      接缝处的噪声相位跳一下，墙面上一道竖痕；更糟的是贴图被平面投影，
//      斜侧光下设色被"拉"成一片黄油。
//   2. 锥形瓦顶：三平面取 (x,z)，瓦垄就成了平行于世界 X 轴的一排直线，
//      绕着圆顶走一圈就是"压型钢板"。这个错被误诊了三轮（换过固有色、
//      换过贴图、加过正弦起伏），根因一直在投影方式上。
//
// 回转面本来就有天然柱面 UV：Arc() 里 u = 绕角、v = 截面沿高度。
// 所以这里改成**直接吃网格 UV**，两个图案都按 UV 算：
//
//   图案 0 夯土墙：夯层按 v 分层（实物每版 34 cm，1:24 → 1.9 cm），
//                  层缝一道暗线、缝下一条浅浆口，加草筋、竖向模板缝、墙脚返潮。
//   图案 1 青瓦顶：瓦垄按 u 分列（径向，顺坡走水），瓦排按 v 分行（沿半径成圈），
//                  垄沟压暗、垄背提亮，檐口一排瓦口比坡面亮。
//
// 细到亚像素的图案必须有抗锯齿，否则远看是一片噪点闪（VR 里尤其晃眼）。
// 这里用 fwidth 算"一个像素跨了多细的图案"，跨过去了就把图案淡回平均值，
// 于是近看是瓦、远看是青灰的一片，中间不会出现摩尔纹。
Shader "ShanhaiBamin/TulouSkin"
{
    Properties
    {
        // 表面着色器的 uv_MainTex 只在存在同名贴图属性时才生成；
        // 没有它 IN.uv_MainTex 是未定义的，整面会渲成一块死色（ArtPlate 踩过）。
        _MainTex ("-", 2D) = "white" {}
        _Color ("主色", Color) = (0.84, 0.62, 0.36, 1)
        _Tint2 ("次色（层缝/瓦沟）", Color) = (0.30, 0.23, 0.15, 1)
        _Glossiness ("光滑度", Range(0, 1)) = 0.05
        _Pattern ("图案 0夯土墙 1青瓦顶", Float) = 0
        _Layer ("夯层数（墙脚→墙顶）", Float) = 57
        _Channel ("瓦垄数（一圈）", Float) = 1005
        _Course ("瓦排数（檐→脊）", Float) = 2.6
        _ArcMeters ("u 方向实际长度（米）", Float) = 7.54
        _HeightMeters ("v 方向实际长度（米）", Float) = 1.085
        _Detail ("细节强度", Range(0, 2)) = 1.0
        _EmissionStrength ("自发光强度", Range(0, 2)) = 0.0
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
        fixed4 _Tint2;
        half _Glossiness;
        float _Pattern;
        float _Layer;
        float _Channel;
        float _Course;
        float _ArcMeters;
        float _HeightMeters;
        half _Detail;
        half _EmissionStrength;

        // 和馆里其它着色器同一套全局量：走进哪个厅就被染成那个厅的调子
        fixed4 _AmbientTint;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
            float3 worldNormal;
        };

        float hash11(float n)
        {
            return frac(sin(n * 12.9898) * 43758.5453);
        }

        float hash21(float2 p)
        {
            return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
        }

        float vnoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = hash21(i);
            float b = hash21(i + float2(1.0, 0.0));
            float c = hash21(i + float2(0.0, 1.0));
            float d = hash21(i + float2(1.0, 1.0));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        float fbm(float2 p)
        {
            float s = 0.0;
            float a = 0.5;
            for (int k = 0; k < 4; k++)
            {
                s += vnoise(p) * a;
                p *= 2.03;
                a *= 0.5;
            }
            return s / 0.9375;
        }

        // ---------- 图案 0：夯土环墙 ----------

        fixed3 EarthSkin(float2 uv)
        {
            float2 m = float2(uv.x * _ArcMeters, uv.y * _HeightMeters);

            // 夯层的接缝不是一条直线：模板本身不直，夯完全拆走，接缝顺着墙微微起伏。
            // 先用噪声把层坐标推歪一点，等距的横线才会散成"人夯出来的"。
            float warp = (fbm(float2(m.x * 2.6, 1.7)) - 0.5) * 0.55
                       + (vnoise(float2(m.x * 9.0, 5.3)) - 0.5) * 0.20;
            float ly = uv.y * _Layer + warp;
            float li = floor(ly);
            float lf = frac(ly);
            // 抗锯齿要把细节关干净：留一条半透明的过渡带，在层线正好一格一像素的
            // 中距离上会出现一道一道忽隐忽现的锯齿。
            float layerAA = 1.0 - saturate((fwidth(ly) - 0.30) / 0.40);

            // 一版夯土是一整圈土，层内颜色差不多，只有层与层之间差一点
            fixed3 c = _Color.rgb * (0.94 + hash11(li) * 0.08 * layerAA);
            // 同一版夯土在墙这一头拍得实、那一头拍得虚，沿墙还有长度上的不匀
            c *= 0.95 + vnoise(float2(m.x * 4.0, li * 3.1)) * 0.10;

            // 缝：压暗一道；紧挨着缝下有一条夯头拍出的亮棱。
            // 缝的深浅沿墙变化——有的地方拍得实，有的地方已经开了口。
            float jointMask = 0.30 + 0.70 * vnoise(float2(m.x * 13.0, li));
            float joint = smoothstep(0.955, 1.0, lf) * layerAA * jointMask;
            float lip = (smoothstep(0.70, 0.93, lf) - smoothstep(0.93, 1.0, lf))
                      * layerAA * jointMask;
            c = lerp(c, _Tint2.rgb, joint * 0.58);
            c *= 1.0 + lip * 0.10;

            // 三层噪声：淋雨返碱的大块不匀、斑驳的中频、砂土颗粒的细粒。
            // 只有大块不匀没有颗粒，墙面就是一块层压板。
            c *= 0.80 + fbm(m * 1.4) * 0.42;
            c *= 0.86 + fbm(m * 5.5) * 0.30;
            c *= 0.90 + vnoise(m * 46.0) * 0.20;

            // 雨痕：从檐口顺着墙往下淌的一道一道。土墙最认得出来的老化痕迹
            // 就是这些深浅不一的竖条，没有它，墙就是一块刷了漆的板。
            float st = vnoise(float2(uv.x * 240.0, 4.3)) * 0.62
                     + vnoise(float2(uv.x * 85.0, 8.1)) * 0.38;
            c *= 1.0 - smoothstep(0.52, 0.92, st) * smoothstep(0.10, 0.55, uv.y) * 0.20;

            // 竖向模板缝：夯一版要拆装一次模板，每隔一段留一道细缝
            float fx = frac(uv.x * 26.0);
            float seam = 1.0 - smoothstep(0.0, 0.022, min(fx, 1.0 - fx));
            c *= 1.0 - seam * 0.12;

            // 砂土颗粒：1:24 下草筋只有 2 mm，做出来是一块块浅色小方片，
            // 反而像墙上贴了纸屑。改成极细的深浅抖一点，远了看不见、近了不发假。
            c *= 0.95 + vnoise(m * 130.0) * 0.10;

            // 墙脚返潮：贴近石脚一圈土是湿的、发灰发暗，这道深色把人眼"钉"在地面上
            c *= lerp(0.62, 1.0, saturate(uv.y / 0.19));
            // 檐下常年晒不到，往上压暗一档，墙顶才不会亮成一条白边
            c *= lerp(1.0, 0.82, smoothstep(0.90, 1.0, uv.y));

            return c;
        }

        // ---------- 图案 1：青瓦坡顶 ----------

        fixed3 TileSkin(float2 uv)
        {
            float2 m = float2(uv.x * _ArcMeters, uv.y * _HeightMeters);

            // 瓦垄：径向，顺坡走水。一圈上千垄，近看是一排细沟，
            // 远看淡成一片青灰——靠 fwidth 把亚像素的沟抹平（不是靠 mipmap，
            // 这个图案没有贴图，硬画下去就是一片摩尔纹）。
            float x = uv.x * _Channel;
            float ci = floor(x);
            float fx = frac(x);
            float aaX = 1.0 - saturate((fwidth(x) - 0.35) / 0.55);

            // 垄背亮、垄沟暗：小青瓦一仰一覆，覆瓦的背对着天
            float back = 1.0 - abs(fx - 0.5) * 2.0;
            fixed3 c = _Color.rgb * lerp(0.90, lerp(0.58, 1.20, back), aaX);
            c *= lerp(1.0, 0.92 + hash11(ci) * 0.16, aaX);

            // 瓦排：沿半径成圈的一道搭接线。实物每排瓦长 22 cm，
            // 1:24 下 9 mm——檐口到脊一共 63 排。
            // 瓦排的接缝也不是正圆：铺瓦是一排一排往上叠，叠到哪算哪，
            // 整圈会有一点点起伏。等距的正圆是车出来的，不是瓦。
            float y = uv.y * _Course + (fbm(float2(m.x * 2.8, 11.3)) - 0.5) * 0.40;
            float fy = frac(y);
            float cj = floor(y);
            float aaY = 1.0 - saturate((fwidth(y) - 0.35) / 0.55);
            c *= lerp(1.0, 0.94 + hash21(float2(cj, 7.3)) * 0.12, aaY);
            c = lerp(c, _Tint2.rgb, smoothstep(0.88, 1.0, fy) * aaY * 0.28);

            // 成片色差：同一窑同一批的瓦偏深偏浅，几垄连在一起变，
            // 不是一垄一个随机数（那样是噪点，不是旧瓦）。
            c *= 0.84 + fbm(m * 2.0) * 0.30;
            c *= 0.93 + fbm(m * 7.0) * 0.12;
            c *= 0.90 + vnoise(m * 40.0) * 0.16;

            // 檐口一排瓦口：实物近檐口要压几列砖防风掀瓦，
            // 这一条亮边也是"屋顶有厚度"的唯一线索——没有它，檐口就是一道黑剪影。
            return c * lerp(1.0, 1.07, smoothstep(0.984, 0.999, uv.y));
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 tint = _AmbientTint.rgb;
            if (dot(tint, tint) < 0.0001)
            {
                tint = fixed3(1, 1, 1);
            }

            fixed3 c = (_Pattern < 0.5) ? EarthSkin(IN.uv_MainTex) : TileSkin(IN.uv_MainTex);
            c = lerp(_Color.rgb, c, _Detail);

            fixed3 albedo = c * tint;

            float3 n = normalize(IN.worldNormal);
            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), n));

            o.Albedo = albedo;
            o.Metallic = 0.0;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;
            o.Emission = albedo * rim * 0.10 + albedo * _EmissionStrength;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
