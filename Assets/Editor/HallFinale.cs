using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Core;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 尾厅：四厅走完的收束处。
    ///
    /// 12/13 第三版改法：原来尾厅是借海厅西北那面 4.2 m 切角斜墙做的，
    /// 平面改成 U 形之后，海厅整体搬到东臂，「看完海转身」的那个位置不再是斜墙，
    /// 而且斜墙前面只有 1.5 m 进深，留言台和长凳挤在一起，看着像塞进去的。
    ///
    /// 现在单开一间 14×12 的尾厅，接在海厅南门后面：
    /// 北门进、南门出，西墙是结语墙，东墙挂四厅回顾，中间一张留言台、一条长凳，
    /// 南门出去是一间 4×4 的出馆门斗，尽头一道关着的木门。
    /// 动线到这里就收住了——不用再走 80 米退回去。
    /// </summary>
    public static class HallFinale
    {
        const string MaterialDir = "Assets/_Project/Materials";

        // 尾厅 14×12，中心 (27,35)：x 20..34，z 29..41。墙厚 0.3，内皮比中线缩 0.15
        const float TailX = 30f;
        const float TailZ = 35f;
        const float TailHalfW = 7f;
        const float TailHalfD = 6f;
        const float Inset = 0.15f;

        const float PanelW = 4.4f;
        const float PanelH = 2.5f;
        const float PanelY = 1.95f;
        const float PanelT = 0.06f;

        // 出馆门斗 4×4，中心 (27,24)：z 22..26，北墙接尾厅南门那 3 m 廊
        const float LobbyX = 30f;
        const float LobbyZ = 24f;
        const float LobbyHalf = 2f;
        const float LobbyH = 3.6f;

        static Material matPanel;
        static Material matFrame;
        static Material matStone;
        static Material matDesk;
        static Material matPaper;
        static Material matWall;
        static Material matFloor;
        static Material matCeil;
        static Material matBand;

        public static void BuildAll(Transform museumRoot)
        {
            EnsureMaterials();

            BuildPanel(museumRoot);
            BuildRecap(museumRoot);

            // 地面引导带：北门到南门一条 1.2 m 宽的深色石带，
            // 走过四个厅之后，这条带子把"该往哪走"说清楚，也压住大片空地。
            Box("GuideBand", new Vector3(TailX, 0.004f, TailZ - 1f),
                new Vector3(1.5f, 0.01f, 10.2f), matBand, museumRoot, false);

            // 留言台朝北：从北门进来正对着它，写东西的人挡不住后面看结语墙的
            BuildDesk(museumRoot, new Vector3(TailX - 4.6f, 0f, 32.6f), new Vector3(0f, 0f, 1f));

            // 长凳：贴南墙西段、面朝北。原来斜放在留言台旁边（(26.6, 33.4)），
            // 既横在从北门进来的动线上，又和留言台挤成一堆；贴墙后让出厅心的通道。
            BuildBench(museumRoot, new Vector3(25.2f, 0f, 29.45f), new Vector3(0f, 0f, 1f));

            BuildQiaopi(museumRoot);
            BuildWashLamps(museumRoot);
            BuildPendant(museumRoot);
        }

        // ---------- 结语墙（西墙，朝东）----------

        static void BuildPanel(Transform root)
        {
            var go = new GameObject("FinalePanel");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(TailX - TailHalfW + Inset + PanelT * 0.5f, 0f, TailZ + 1f);
            // 画布可读面在局部 -Z：+Z 朝西（贴墙），-Z 朝东（厅内）
            go.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
            var t = go.transform;

            // 板面：宽沿局部 X（=世界 Z），高沿 Y，厚沿 Z
            Box("Back", new Vector3(0f, PanelY, 0f), new Vector3(PanelW, PanelH, PanelT), matPanel, t, true);
            Box("Frame_T", new Vector3(0f, PanelY + PanelH * 0.5f + 0.02f, 0f), new Vector3(PanelW + 0.1f, 0.04f, PanelT + 0.05f), matFrame, t, false);
            Box("Frame_B", new Vector3(0f, PanelY - PanelH * 0.5f - 0.02f, 0f), new Vector3(PanelW + 0.1f, 0.04f, PanelT + 0.05f), matFrame, t, false);
            Box("Frame_L", new Vector3(-PanelW * 0.5f - 0.02f, PanelY, 0f), new Vector3(0.04f, PanelH + 0.1f, PanelT + 0.05f), matFrame, t, false);
            Box("Frame_R", new Vector3(PanelW * 0.5f + 0.02f, PanelY, 0f), new Vector3(0.04f, PanelH + 0.1f, PanelT + 0.05f), matFrame, t, false);

            // 板下一条石基：板底 0.7 m，直接悬在砖裙上会像贴上去的，
            // 加一条 12 cm 的石基把它"坐"在墙上。
            Box("Base", new Vector3(0f, PanelY - PanelH * 0.5f - 0.06f, 0.02f),
                new Vector3(PanelW + 0.14f, 0.12f, PanelT + 0.12f), matStone, t, true);

            var canvas = MakeCanvas(t, "FinaleCanvas", new Vector2(PanelW, PanelH),
                new Vector3(0f, PanelY, -PanelT * 0.5f - 0.002f), Quaternion.identity);
            var ct = canvas.transform;

            var label = MakeText(ct, "Label", 124, Palette.Hex("#C9B48A"), TextAnchor.UpperLeft);
            var lr = label.rectTransform;
            lr.anchorMin = new Vector2(0f, 0.885f);
            lr.anchorMax = new Vector2(1f, 1f);
            lr.offsetMin = new Vector2(110f, 0f);
            lr.offsetMax = new Vector2(-90f, -14f);
            LocalizedText.Attach(label, "结 语  ·  尾 厅", "FINALE · LAST HALL",
                112, 1.0f, BothLayout.ChineseOnly);

            // 两句大字必须各占一个 Text：中文字体是静态图集，
            // 行高不随 fontSize 放大，写在一段里两行会压成一行。
            var big1 = MakeText(ct, "Big1", 300, Palette.Hex("#EDE6D6"), TextAnchor.UpperLeft);
            var b1 = big1.rectTransform;
            b1.anchorMin = new Vector2(0f, 0.705f);
            b1.anchorMax = new Vector2(1f, 0.875f);
            b1.offsetMin = new Vector2(105f, 0f);
            b1.offsetMax = new Vector2(-80f, 0f);
            // 板宽 4.4 m：中文八字 300 号占 2.4 m，同一句英文 44 字符同号要 5.7 m，
            // 只能降到 200 号。两句都顶对齐，缩小的英文仍与中文同一条起线。
            LocalizedText.Attach(big1, "山不够吃，就下海",
                "When the land runs short, go to sea", 200, 1.0f, BothLayout.ChineseOnly);

            var big2 = MakeText(ct, "Big2", 300, Palette.Hex("#EDE6D6"), TextAnchor.UpperLeft);
            var b2 = big2.rectTransform;
            b2.anchorMin = new Vector2(0f, 0.545f);
            b2.anchorMax = new Vector2(1f, 0.715f);
            b2.offsetMin = new Vector2(105f, 0f);
            b2.offsetMax = new Vector2(-80f, 0f);
            LocalizedText.Attach(big2, "船走再远，也认这个门",
                "However far she sails, this door is home", 195, 1.0f, BothLayout.ChineseOnly);

            // 分隔线：板中心在 y=PanelY，线落在板中线下方 7.5 cm
            Box("Rule", new Vector3(0f, PanelY + 0.075f, -PanelT * 0.5f - 0.008f),
                new Vector3(PanelW - 0.34f, 0.004f, 0.002f), matFrame, t, false);

            // 正文三句各占一行：和上面同一个道理，别指望 \n 的行高会跟着字号走
            string[] lines =
            {
                "四个厅走完，闽南人的日子大概就这两句：",
                "山里的土楼把人聚住，海边的船把人送出去。",
                "过番的人寄回一封信、一笔银，信上第一句多是平安。",
            };
            string[] linesEn =
            {
                "Four halls, and the life of Minnan comes down to two lines:",
                "The tulou held the clan together; the ships sent it out.",
                "Those who went abroad sent silver, and word that they were safe.",
            };
            for (int i = 0; i < lines.Length; i++)
            {
                var body = MakeText(ct, $"Body{i}", 146, Palette.Hex("#DDD5C4"), TextAnchor.UpperLeft);
                var br = body.rectTransform;
                float top = 0.505f - i * 0.105f;
                br.anchorMin = new Vector2(0f, top - 0.095f);
                br.anchorMax = new Vector2(1f, top);
                br.offsetMin = new Vector2(105f, 0f);
                br.offsetMax = new Vector2(-80f, 0f);
                // 一行带宽 0.095 m（238 px），英文只能单行，字号压到 100 才不折行。
                LocalizedText.Attach(body, lines[i], linesEn[i], 100, 1.0f, BothLayout.ChineseOnly);
            }

            // 12/14：脚注原来只离牌底 16 mm，斜着看像被下沿切掉半行，
            // 和正文最后一行的间距又比正文行距小得多。抬到 62 mm，
            // 与正文末行留出约一行的高度。
            var foot = MakeText(ct, "Foot", 112, Palette.Hex("#A79E8C"), TextAnchor.LowerLeft);
            var fr = foot.rectTransform;
            fr.anchorMin = new Vector2(0f, 0f);
            fr.anchorMax = new Vector2(1f, 0.10f);
            fr.offsetMin = new Vector2(105f, 62f);
            fr.offsetMax = new Vector2(-80f, 0f);
            LocalizedText.Attach(foot, "出馆请走南门　·　路上还有没看完的展台",
                "Leave by the south door · there are plinths you have not read yet",
                100, 1.0f, BothLayout.ChineseOnly);
        }

        // ---------- 四厅回顾（东墙，朝西）----------

        static void BuildRecap(Transform root)
        {
            string[] num = { "壹", "贰", "叁", "肆" };
            string[] numEn = { "I", "II", "III", "IV" };
            string[] name = { "山中的家", "一叶山海", "天井里的日子", "向海而生" };
            string[] nameEn = { "Home in the Mountains", "Leaf, Mountain, Sea", "Days by the Skywell", "Born to the Sea" };

            // 挂北墙：从海厅那 4 m 走廊拐进来，抬头就是一路看过的四个单元。
            // 原来挂东墙，进门是侧对着的，得走到厅里回头才看见——回顾的意义就没了。
            // 门洞两侧各 5.35 m，各排两块，中间留出通道。
            float wallZ = TailZ + TailHalfD - Inset - 0.02f;
            // 门洞占 x 28.5..31.5，牌必须落在两侧各 5.35 m 的墙段里，
            // 第一版按 ±1.2 排，两张正好压在门洞上，被切掉一半。
            float[] xs = { TailX - 4.85f, TailX - 3.55f, TailX + 3.55f, TailX + 4.85f };

            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject($"Recap_{i}");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(xs[i], 0f, wallZ);
                // 可读面在局部 -Z：+Z 贴墙（朝北），-Z 朝厅内（朝南）
                go.transform.rotation = Quaternion.identity;
                var t = go.transform;

                // 深底浅字：纸白色 #EFE8D8 挂在 #E0DACD 的白灰墙上，
                // 对比度几乎为零，实机截图里就是两块白纸，字全糊了。
                Box("Back", new Vector3(0f, 1.75f, 0f), new Vector3(0.98f, 1.16f, 0.04f), matPanel, t, true);
                Box("Frame", new Vector3(0f, 1.75f, 0.01f), new Vector3(1.02f, 1.20f, 0.03f), matFrame, t, false);

                var canvas = MakeCanvas(t, "Canvas", new Vector2(0.98f, 1.16f),
                    new Vector3(0f, 1.75f, -0.022f), Quaternion.identity);
                var ct = canvas.transform;

                var big = MakeText(ct, "Num", 96, Palette.Hex("#C9B48A"), TextAnchor.UpperCenter);
                var nr = big.rectTransform;
                nr.anchorMin = new Vector2(0f, 0.62f);
                nr.anchorMax = new Vector2(1f, 1f);
                nr.offsetMin = Vector2.zero;
                nr.offsetMax = new Vector2(0f, -20f);
                LocalizedText.Attach(big, num[i], numEn[i], 96, 0f, BothLayout.ChineseOnly);

                var title = MakeText(ct, "Name", 82, Palette.Hex("#EDE6D6"), TextAnchor.UpperCenter);
                var tr = title.rectTransform;
                tr.anchorMin = new Vector2(0f, 0.20f);
                tr.anchorMax = new Vector2(1f, 0.60f);
                tr.offsetMin = new Vector2(20f, 0f);
                tr.offsetMax = new Vector2(-20f, 0f);
                // 牌只有 0.98 m 宽，英文名最长 21 字符，82 号会顶到框；降到 64 并允许双语态叠两行。
                LocalizedText.Attach(title, name[i], nameEn[i], 64, 1.0f, BothLayout.Stack, 0.70f, 2.0f);
            }
        }

        // ---------- 出馆门斗 ----------

        /// <summary>
        /// 尾厅南门外一间 4×4 的小室。南墙一道关着的木门，门上一块「出 馆」小匾。
        /// 不做真正的门洞：玩家走到这里就该结束了，再放一个能穿过去的洞，
        /// 外面是空的天空盒，反而像没做完。
        /// </summary>
        public static void BuildExitLobby(Transform museumRoot)
        {
            EnsureMaterials();

            var go = new GameObject("ExitLobby");
            go.transform.SetParent(museumRoot, false);
            go.transform.position = new Vector3(LobbyX, 0f, LobbyZ);
            var t = go.transform;

            float w = LobbyHalf * 2f;
            float d = LobbyHalf * 2f;

            Box("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(w, 0.1f, d), matFloor, t, true);
            Box("Ceiling", new Vector3(0f, LobbyH + 0.05f, 0f), new Vector3(w, 0.1f, d), matCeil, t, true);

            // 东西墙
            Box("Wall_W", new Vector3(-LobbyHalf, LobbyH * 0.5f, 0f), new Vector3(0.3f, LobbyH, d + 0.3f), matWall, t, true);
            Box("Wall_E", new Vector3(LobbyHalf, LobbyH * 0.5f, 0f), new Vector3(0.3f, LobbyH, d + 0.3f), matWall, t, true);

            // 北墙：门洞 3.0 宽，接走廊
            float sideDepth = (d - 3.0f) * 0.5f;
            float lintel = LobbyH - 3.4f;
            if (sideDepth > 0.01f)
            {
                Box("Wall_N_W", new Vector3(-(1.5f + sideDepth * 0.5f), LobbyH * 0.5f, LobbyHalf),
                    new Vector3(sideDepth, LobbyH, 0.3f), matWall, t, true);
                Box("Wall_N_E", new Vector3(+(1.5f + sideDepth * 0.5f), LobbyH * 0.5f, LobbyHalf),
                    new Vector3(sideDepth, LobbyH, 0.3f), matWall, t, true);
            }
            if (lintel > 0.01f)
            {
                // 12/14：门楣两端各压进侧墙 0.25、两面各凸 3 cm，接缝落到过梁背后；
                // 底面下沉 4 mm，不再与走廊顶板共面互闪
                float lh = lintel + SceneBuilder.LintelDrop;
                Box("Wall_N_Lintel", new Vector3(0f, 3.4f - SceneBuilder.LintelDrop + lh * 0.5f, LobbyHalf),
                    new Vector3(3.0f + SceneBuilder.LintelOvershoot, lh, 0.3f - SceneBuilder.LintelRecess), matWall, t, true);
            }

            // 南墙：整面实墙，中间嵌一道 2.4 × 2.8 的木门（关着）
            Box("Wall_S_W", new Vector3(-(1.2f + (LobbyHalf - 1.2f) * 0.5f), LobbyH * 0.5f, -LobbyHalf),
                new Vector3(LobbyHalf - 1.2f, LobbyH, 0.3f), matWall, t, true);
            Box("Wall_S_E", new Vector3(+(1.2f + (LobbyHalf - 1.2f) * 0.5f), LobbyH * 0.5f, -LobbyHalf),
                new Vector3(LobbyHalf - 1.2f, LobbyH, 0.3f), matWall, t, true);
            float lhS = (LobbyH - 2.8f) + SceneBuilder.LintelDrop;
            Box("Wall_S_Lintel", new Vector3(0f, 2.8f - SceneBuilder.LintelDrop + lhS * 0.5f, -LobbyHalf),
                new Vector3(2.4f + SceneBuilder.LintelOvershoot, lhS, 0.3f - SceneBuilder.LintelRecess), matWall, t, true);

            // 门扇：两片对开，中间一道缝
            for (int i = -1; i <= 1; i += 2)
            {
                Box("DoorLeaf", new Vector3(i * 0.595f, 1.39f, -LobbyHalf + 0.10f),
                    new Vector3(1.16f, 2.78f, 0.06f), matDesk, t, true);
            }
            Box("DoorKnob", new Vector3(-0.10f, 1.05f, -LobbyHalf + 0.16f),
                new Vector3(0.05f, 0.16f, 0.05f), matFrame, t, false);

            // 门口一块石头门槛
            Box("Threshold", new Vector3(0f, 0.06f, -LobbyHalf + 0.34f),
                new Vector3(2.4f, 0.12f, 0.5f), matStone, t, true);

            // 门楣上一块木匾：「出 馆」。原来只是一层浅色字浮在白墙上，
            // 站在廊里几乎看不见——补一块深色背板，字才有对比。
            //
            // 牌挂在南墙的内侧（local -Z 是南），看的人是打尾厅往南走过来的，
            // 所以画布要落在板的**北面**、并且朝北：局部 +Z 朝墙里（Vector3.back），
            // 可读面 -Z 才朝厅内。原来用 identity 摆在板子南面，
            // 结果是读者看见板的背面，门匾一直是块空木板。
            Box("ExitSignBoard", new Vector3(0f, 3.06f, -LobbyHalf + 0.16f),
                new Vector3(1.5f, 0.42f, 0.03f), matDesk, t, false);
            var canvas = MakeCanvas(t, "ExitSign", new Vector2(1.5f, 0.42f),
                new Vector3(0f, 3.06f, -LobbyHalf + 0.179f), Quaternion.LookRotation(Vector3.back, Vector3.up));
            var txt = MakeText(canvas.transform, "Txt", 132, Palette.Hex("#E8E2D2"), TextAnchor.MiddleCenter);
            var r = txt.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            LocalizedText.Attach(txt, "出　馆", "E X I T", 150, 1.0f, BothLayout.ChineseOnly);

            // 灯：门斗小，一盏吸顶就够
            var lamp = new GameObject("LobbyLamp");
            lamp.transform.SetParent(t, false);
            lamp.transform.position = new Vector3(LobbyX, LobbyH - 0.25f, LobbyZ);
            var li = lamp.AddComponent<Light>();
            li.type = LightType.Point;
            li.range = 6f;
            li.intensity = 1.6f;
            li.color = new Color(1f, 0.92f, 0.80f);
            li.shadows = LightShadows.None;

            BuildTeleportPost(t);
        }

        /// <summary>
        /// 门斗东墙的「回到门厅」传送钮。
        ///
        /// 为什么要它：南门是关死的装饰，观众走到这里已是全馆最深处，
        /// 想再看一遍只能原路穿回 80 多米——那正是这次 U 形改造要消灭的事。
        /// 真馆的出口通向街道，虚拟馆里最接近的等价物是"一步回到入馆那一刻"，
        /// 重新走进一遍动线，恰好也是这个馆想让人反复体验的事。
        ///
        /// 木牌 + 红色圆钮，做法与门厅灯光开关同一套（GazeInteractable 注视 + F）。
        /// </summary>
        static void BuildTeleportPost(Transform lobby)
        {
            var post = new GameObject("TeleportPost");
            post.transform.SetParent(lobby, false);
            // 东墙内皮在 local x = LobbyHalf - 0.15；贴墙挂，牌面朝西对着进门的人
            post.transform.localPosition = new Vector3(LobbyHalf - 0.17f, 0f, -0.72f);
            // 局部 +Z 转向世界 +X（东、插进墙），可读面（-Z）才朝厅内
            post.transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);

            Box("Board", new Vector3(0f, 1.40f, 0f),
                new Vector3(0.54f, 0.82f, 0.05f), matDesk, post.transform, true);

            // 圆钮：黄铜座圈 + 红色凸面。圆柱默认轴是 Y，绕 X 转 90 度让轴指向观众
            var ringMat = LoadSimple("M_TeleRing", Palette.Hex("#8A6A3C"), 0.5f);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Ring";
            ring.transform.SetParent(post.transform, false);
            ring.transform.localPosition = new Vector3(0f, 1.07f, -0.036f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(0.16f, 0.012f, 0.16f);
            var ringMr = ring.GetComponent<MeshRenderer>();
            if (ringMr != null)
            {
                ringMr.sharedMaterial = ringMat;
            }

            var buttonMat = LoadSimple("M_TeleButton", Palette.Hex("#9E3B2C"), 0.55f);
            var button = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            button.name = "Button";
            button.transform.SetParent(post.transform, false);
            button.transform.localPosition = new Vector3(0f, 1.07f, -0.042f);
            button.transform.localScale = new Vector3(0.125f, 0.125f, 0.07f);
            var buttonMr = button.GetComponent<MeshRenderer>();
            if (buttonMr != null)
            {
                buttonMr.sharedMaterial = buttonMat;
            }

            // 牌面文字：标题一块、说明一块。字体图集行高不随字号缩放，多行必须拆
            var title = MakeCanvas(post.transform, "Title", new Vector2(0.54f, 0.16f),
                new Vector3(0f, 1.62f, -0.028f), Quaternion.identity);
            var titleTxt = MakeText(title.transform, "Txt", 96, Palette.Hex("#EFE8D8"), TextAnchor.MiddleCenter);
            Fill(titleTxt, "回到门厅");
            LocalizedText.Attach(titleTxt, "回到门厅", "Return to Entrance", 50, 1.0f, BothLayout.ChineseOnly);

            var sub = MakeCanvas(post.transform, "Sub", new Vector2(0.54f, 0.10f),
                new Vector3(0f, 1.47f, -0.028f), Quaternion.identity);
            var subTxt = MakeText(sub.transform, "Txt", 44, Palette.Hex("#D8CFBC"), TextAnchor.MiddleCenter);
            Fill(subTxt, "按此钮，回到入馆那一刻");
            LocalizedText.Attach(subTxt, "按此钮，回到入馆那一刻", "Press: back to the entrance", 34, 1.0f,
                BothLayout.ChineseOnly);

            var comp = post.AddComponent<ShanhaiBamin.Interaction.TeleportHome>();

            var gaze = post.AddComponent<ShanhaiBamin.Interaction.GazeInteractable>();
            gaze.prompt = "按 [F] 回到门厅";
            gaze.promptEn = "Press [F] to return to the entrance";
            gaze.promptHeight = 0.40f;

            var so = new SerializedObject(gaze);
            so.FindProperty("prompt").stringValue = gaze.prompt;
            so.FindProperty("promptHeight").floatValue = gaze.promptHeight;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(gaze.onActivate, comp.Teleport);
        }

        /// <summary>单行文字把 rect 铺满画布。门斗牌面上所有文字都走这里。</summary>
        static void Fill(Text text, string content)
        {
            var r = text.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            text.text = content;
        }

        // ---------- 侨批 ----------

        /// <summary>
        /// 结语墙两侧各一块侨批原文。结语里那句"信上第一句多是平安"
        /// 需要落到实物上——真迹抄录比再写一段说明更有分量。
        /// 版式照侨批的实际样子：红格信纸、竖写、末尾批注银数。
        /// </summary>
        static void BuildQiaopi(Transform root)
        {
            string[] head = { "侨 批 · 一", "侨 批 · 二" };
            string[][] body =
            {
                new[] { "母亲大人膝下：", "儿在番平平安安，", "附银四元，祈查收。" },
                new[] { "……船期未定，", "儿拟明春归家。", "家中勿念。" },
            };
            // 12/13 深夜：两块侨批原来和结语墙板同一个 x（23.18、板厚 6 cm），
            // 相框直接嵌在板面里，侧面看就是"墙板上贴了两张纸"，远看两块连成一片。
            // 往外挪 10 cm 离开板面，留一道阴影缝；z 再各让 0.5 m，别贴着板边。
            float[] zs = { TailZ - 4.9f, TailZ + 4.1f };
            float x = TailX - TailHalfW + Inset + PanelT + 0.07f;

            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject($"Qiaopi_{i}");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(x, 0f, zs[i]);
                // 可读面在局部 -Z：+Z 贴西墙，-Z 朝厅内（朝东）
                go.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
                var t = go.transform;

                Box("Frame", new Vector3(0f, 1.62f, 0f), new Vector3(0.96f, 1.34f, 0.04f), matFrame, t, true);
                Box("Paper", new Vector3(0f, 1.62f, -0.022f), new Vector3(0.86f, 1.24f, 0.01f), matPaper, t, false);

                var canvas = MakeCanvas(t, "Canvas", new Vector2(0.86f, 1.24f),
                    new Vector3(0f, 1.62f, -0.03f), Quaternion.identity);
                var ct = canvas.transform;

                // 12/14：原来只有浅纸加墨字，暖光一压，纸和墙一个色，远看像块空白的板。
                // 按侨批的实际样子补八道红格竖线，纸色再提亮一档，字压深。
                for (int g = 1; g <= 7; g++)
                {
                    var line = new GameObject($"Grid{g}", typeof(RectTransform));
                    line.transform.SetParent(ct, false);
                    var img = line.AddComponent<Image>();
                    img.color = new Color(0.66f, 0.32f, 0.26f, 0.38f);
                    img.raycastTarget = false;
                    var lrt = line.GetComponent<RectTransform>();
                    lrt.anchorMin = new Vector2(g / 8f, 0.05f);
                    lrt.anchorMax = new Vector2(g / 8f, 0.94f);
                    lrt.offsetMin = new Vector2(-3f, 0f);
                    lrt.offsetMax = new Vector2(3f, 0f);
                }

                var label = MakeText(ct, "Head", 52, Palette.Hex("#8A4A34"), TextAnchor.UpperCenter);
                var lr = label.rectTransform;
                lr.anchorMin = new Vector2(0f, 0.86f);
                lr.anchorMax = new Vector2(1f, 1f);
                lr.offsetMin = new Vector2(20f, 0f);
                lr.offsetMax = new Vector2(-20f, -16f);
                label.text = head[i];

                // 一行一个 Text：中文字体是静态图集，\n 的行高不随字号放大，
                // 三段写在一个 Text 里会压成一行（结语墙踩过一次）。
                for (int l = 0; l < 3; l++)
                {
                    var txt = MakeText(ct, $"Line{l}", 54, Palette.Hex("#231A12"), TextAnchor.UpperLeft);
                    var tr = txt.rectTransform;
                    float top = 0.78f - l * 0.21f;
                    tr.anchorMin = new Vector2(0f, top - 0.19f);
                    tr.anchorMax = new Vector2(1f, top);
                    tr.offsetMin = new Vector2(56f, 0f);
                    tr.offsetMax = new Vector2(-34f, 0f);
                    txt.text = body[i][l];
                }
            }
        }

        // ---------- 顶灯 ----------

        /// <summary>
        /// 尾厅的中央吊灯。尾厅挂在海厅那档冷蓝光下（LightingProfile 只有五档），
        /// 但"从海上回来、回到屋里"应该是暖的——两盏洗墙灯只照墙，
        /// 厅心这片空地还是暗的，桌凳看着像翻倒的。
        /// 灯罩是四片木格，纸面朝下，暖光压到 1.8 的强度，不抢结语墙。
        /// </summary>
        static void BuildPendant(Transform root)
        {
            var go = new GameObject("FinalePendant");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(TailX, 4.25f, TailZ - 0.6f);
            var t = go.transform;

            Box("Shade", Vector3.zero, new Vector3(0.86f, 0.10f, 0.86f), matFrame, t, false);
            Box("Paper", new Vector3(0f, -0.055f, 0f), new Vector3(0.76f, 0.02f, 0.76f), matPaper, t, false);
            Box("Rod", new Vector3(0f, 0.42f, 0f), new Vector3(0.04f, 0.84f, 0.04f), matFrame, t, false);

            var li = go.AddComponent<Light>();
            li.type = LightType.Point;
            li.range = 11f;
            li.intensity = 2.0f;
            li.color = new Color(1f, 0.90f, 0.74f);
            li.shadows = LightShadows.None;
        }

        // ---------- 洗墙灯 ----------

        /// <summary>
        /// 两盏落地洗墙灯，斜着打亮结语墙。
        /// 不做天花内嵌：尾厅层高 5 m、板顶 3.2 m，嵌灯从 5 m 打下来
        /// 会在板面留下一排光斑轮廓；落地灯从 3 m 侧面斜切，板面是匀的。
        /// </summary>
        static void BuildWashLamps(Transform root)
        {
            float panelX = TailX - TailHalfW + Inset + PanelT * 0.5f;
            for (int i = -1; i <= 1; i += 2)
            {
                var go = new GameObject($"FinaleWash_{i}");
                go.transform.SetParent(root, false);
                var pos = new Vector3(panelX + 1.55f, 4.15f, TailZ + 1f + i * 1.25f);
                go.transform.position = pos;
                go.transform.LookAt(new Vector3(panelX, PanelY, TailZ + 1f + i * 0.55f));

                var li = go.AddComponent<Light>();
                li.type = LightType.Spot;
                li.range = 6.5f;
                li.spotAngle = 74f;
                li.intensity = 2.4f;
                li.color = new Color(1f, 0.93f, 0.82f);
                li.shadows = LightShadows.None;

                // 灯体挂在天花下，不做落地立杆——立杆从地面顶到 3 m，
                // 正好戳在板前面，看图就是两根柱子把展墙夹住了。
                Box("Head", pos, new Vector3(0.16f, 0.16f, 0.26f), matStone, root, false);
            }
        }

        // ---------- 留言台 ----------

        static void BuildDesk(Transform root, Vector3 pos, Vector3 face)
        {
            var go = new GameObject("FinaleDesk");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            // +Z 背对厅内：桌面上的牌子与画布可读面都在局部 -Z
            go.transform.rotation = Quaternion.LookRotation(-face.normalized, Vector3.up);
            var t = go.transform;

            // 桌面 1.3 × 0.46，高 0.76（站着手能搭上去）
            Box("Top", new Vector3(0f, 0.745f, 0f), new Vector3(1.30f, 0.03f, 0.46f), matDesk, t, true);
            Box("Skirt", new Vector3(0f, 0.60f, 0f), new Vector3(1.16f, 0.26f, 0.38f), matDesk, t, true);
            for (int i = -1; i <= 1; i += 2)
            {
                Box("Leg", new Vector3(i * 0.52f, 0.30f, 0f), new Vector3(0.06f, 0.60f, 0.36f), matDesk, t, true);
            }

            // 留言簿：摊开的一本，压在台面中间
            Box("Book", new Vector3(-0.12f, 0.775f, 0.04f), new Vector3(0.34f, 0.022f, 0.24f), matPaper, t, false);
            Box("BookSpine", new Vector3(-0.12f, 0.769f, 0.04f), new Vector3(0.02f, 0.010f, 0.24f), matStone, t, false);

            // 笔筒 + 一支斜插的笔
            var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cup.name = "PenCup";
            cup.transform.SetParent(t, false);
            cup.transform.localPosition = new Vector3(0.30f, 0.825f, 0.02f);
            cup.transform.localScale = new Vector3(0.055f, 0.05f, 0.055f);
            cup.GetComponent<MeshRenderer>().sharedMaterial = matDesk;
            Object.DestroyImmediate(cup.GetComponent<Collider>());

            var pen = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pen.name = "Pen";
            pen.transform.SetParent(t, false);
            pen.transform.localPosition = new Vector3(0.315f, 0.885f, 0.015f);
            pen.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            pen.transform.localScale = new Vector3(0.014f, 0.11f, 0.014f);
            pen.GetComponent<MeshRenderer>().sharedMaterial = matStone;
            Object.DestroyImmediate(pen.GetComponent<Collider>());

            // 台前一块铜牌：写"留言"两个字，站远了也看得见这是干什么的
            Box("Sign", new Vector3(0.02f, 0.79f, -0.24f), new Vector3(0.30f, 0.09f, 0.012f), matFrame, t, false);
            var canvas = MakeCanvas(t, "DeskSign", new Vector2(0.28f, 0.07f),
                new Vector3(0.02f, 0.79f, -0.248f), Quaternion.identity);
            var txt = MakeText(canvas.transform, "Txt", 60, Palette.Hex("#2A2723"), TextAnchor.MiddleCenter);
            var r = txt.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            LocalizedText.Attach(txt, "留　言", "MESSAGES", 50, 1.0f, BothLayout.ChineseOnly);
        }

        // ---------- 长凳 ----------

        static void BuildBench(Transform root, Vector3 pos, Vector3 face)
        {
            var go = new GameObject("FinaleBench");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(face.normalized, Vector3.up);
            var t = go.transform;

            Box("Seat", new Vector3(0f, 0.42f, 0f), new Vector3(1.90f, 0.08f, 0.44f), matDesk, t, true);
            for (int i = -1; i <= 1; i += 2)
            {
                Box("Leg", new Vector3(i * 0.78f, 0.19f, 0f), new Vector3(0.09f, 0.38f, 0.38f), matStone, t, true);
            }
            // 靠背在 -Z 一侧略后仰（+Z 是坐着的朝向）
            Box("Back", new Vector3(0f, 0.66f, -0.23f), new Vector3(1.90f, 0.30f, 0.06f), matDesk, t, true)
                .transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
        }

        // ---------- 通用 ----------

        static void EnsureMaterials()
        {
            matPanel = LoadSimple("M_FinalePanel", Palette.Hex("#2A2723"), 0.03f);
            matFrame = LoadSimple("M_FinaleFrame", Palette.Hex("#8A6A3C"), 0.35f);
            matStone = LoadSimple("M_FinaleStone", Palette.Hex("#6F6A60"), 0.10f);
            matDesk = LoadSimple("M_FinaleDesk", Palette.Hex("#6B5238"), 0.28f);
            matPaper = LoadSimple("M_FinalePaper", Palette.Hex("#F8F1DE"), 0.02f);
            // LoadSimple 只在首次创建时写色；纸色改过之后必须每次压一遍，
            // 否则旧材质留在库里，脚本改了色也看不到（12/14 侨批就是这个）。
            if (matPaper != null && matPaper.HasProperty("_Color"))
            {
                matPaper.SetColor("_Color", Palette.Hex("#FBF4E2"));
            }
            matBand = LoadSimple("M_FinaleBand", Palette.Hex("#55524B"), 0.24f);

            // 门斗沿用主馆的墙地顶，免得又多出三套材质对不上色。
            // 顶用走廊那块平顶望板：门斗 4×4、净高 3.65，跟走廊同一类小空间，
            // 厅里那套梁椽贴这么近同样会糊成一片（12/14 走廊顶那件事的同款）。
            matWall = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_SurfWall.mat");
            matFloor = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_SurfFloor.mat");
            matCeil = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_SurfCeilingLow.mat");
            if (matCeil == null)
            {
                // 门斗在 SceneBuilder.EnsureMaterials 之前也可能被单独调用（预览工具），
                // 那时平顶材质还没生成，退回厅里的梁椽顶，不至于掉成白板。
                matCeil = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_SurfCeiling.mat");
            }
        }

        static Material LoadSimple(string name, Color color, float gloss)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                return mat;
            }

            var shader = Shader.Find("ShanhaiBamin/Gallery") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }
            if (mat.HasProperty("_Glossiness"))
            {
                mat.SetFloat("_Glossiness", gloss);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static GameObject Box(string name, Vector3 localPosition, Vector3 size, Material mat,
            Transform parent, bool collide)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null)
            {
                mr.sharedMaterial = mat;
            }

            if (!collide)
            {
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    Object.DestroyImmediate(col);
                }
            }
            return go;
        }

        static GameObject MakeCanvas(Transform parent, string name, Vector2 sizeMeters,
            Vector3 localPosition, Quaternion localRotation)
        {
            var canvasGo = new GameObject(name, typeof(RectTransform));
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = localPosition;
            canvasGo.transform.localRotation = localRotation;

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 7;

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = sizeMeters / 0.001f;
            rect.localScale = Vector3.one * 0.001f;
            return canvasGo;
        }

        static Text MakeText(Transform parent, string name, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = UiFont.Resolve(size);
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }
    }
}
