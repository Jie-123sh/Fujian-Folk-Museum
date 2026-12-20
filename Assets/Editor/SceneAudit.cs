using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using ShanhaiBamin.Exhibits;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 场景接线自检。菜单：Shanhai Bamin/3. 检查接线。
    ///
    /// 为什么要有这个：展台、器物、交互组件全部由脚本生成，
    /// 少挂一个 XRGrabInteractable 或者 info 资产忘了绑，在编辑器里完全看不出来——
    /// 场景照样能打开、能走，只有真拿起来才发现没反应。
    /// 头显上排查一次要接数据线、重新打包，成本极高，所以先在编辑器里点一遍。
    ///
    /// 判据直接抄《大纲》5.1 与 9.3 的验收表。
    /// </summary>
    public static class SceneAudit
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";

        [MenuItem("Shanhai Bamin/3. 检查接线", false, 30)]
        public static void Run()
        {
            var report = Audit();
            EditorUtility.DisplayDialog("接线自检", report, "好");
        }

        /// <summary>批处理入口。</summary>
        public static void AuditBatch()
        {
            Audit();
        }

        static string Audit()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError($"[SceneAudit] 找不到 {ScenePath}");
                return "场景不存在";
            }

            EditorSceneManager.OpenScene(ScenePath);

            var sb = new StringBuilder();
            var all = new List<GameObject>();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                Collect(root.transform, all);
            }

            int plinths = 0, artifacts = 0, grabbable = 0, crank = 0, labelHost = 0, heroes = 0;
            int missing = 0;

            foreach (var go in all)
            {
                if (go.name.StartsWith("Plinth_"))
                {
                    plinths++;
                }

                if (go.name == "InspectLabel" && go.GetComponent<InspectLabelPanel>() != null)
                {
                    labelHost++;
                }

                // 主角大件（福船复原、土楼剖面）：不可抓取是设计决定，不是缺陷。
                // 判据只看走近讲解链路接没接上，抓取三件套对它们豁免。
                if (go.name.StartsWith("Hero_"))
                {
                    heroes++;
                    var heroProblems = new List<string>();
                    if (go.GetComponent<Collider>() == null) heroProblems.Add("缺 Collider");
                    // 环绕件（土楼）把触发器与卡片挂在子物体上，按整棵子树找
                    if (go.GetComponentInChildren<ProximityTrigger>(true) == null) heroProblems.Add("缺 ProximityTrigger");
                    // 福船这类改成"旁边立牌讲解"的（ExhibitPoint.cardless），走近不弹任何东西
                    var heroPoint = go.GetComponentInChildren<ExhibitPoint>(true);
                    if (heroPoint == null) heroProblems.Add("缺 ExhibitPoint");
                    else if (!heroPoint.cardless && go.GetComponentInChildren<NameTag>(true) == null) heroProblems.Add("缺 NameTag");
                    if (go.GetComponent<XRGrabInteractable>() != null) heroProblems.Add("大件不该可抓取");
                    if (Find<Rigidbody>(go) != null) heroProblems.Add("大件不该有 Rigidbody");

                    if (heroProblems.Count > 0)
                    {
                        missing++;
                        sb.AppendLine($"  ✗ {go.name}：{string.Join("、", heroProblems)}");
                    }
                    continue;
                }

                if (!go.name.StartsWith("Artifact_"))
                {
                    continue;
                }

                artifacts++;

                // 摇转件的抓取组件挂在子物体上（擂茶钵的杵就是单独一节），
                // 所以判据要看整棵子树，不能只看根节点。
                // 注意不能用 ??：UnityEngine.Object 重载了 ==，?? 只看真正的 null，
                // 已销毁的对象会被当成"有值"，反而漏判。
                var grab = Find<XRGrabInteractable>(go);
                var inspect = Find<Inspectable>(go);
                var handCrank = Find<HandCrank>(go);
                var rb = Find<Rigidbody>(go);

                if (grab != null) grabbable++;
                if (handCrank != null) crank++;

                var problems = new List<string>();
                if (go.GetComponent<Collider>() == null) problems.Add("缺 Collider");
                if (rb == null) problems.Add("缺 Rigidbody");
                if (grab == null) problems.Add("缺 XRGrabInteractable");
                if (go.GetComponent<ProximityTrigger>() == null) problems.Add("缺 ProximityTrigger");
                var exhibit = go.GetComponent<ExhibitPoint>();
                if (exhibit == null) problems.Add("缺 ExhibitPoint");
                else if (!exhibit.cardless && go.GetComponent<NameTag>() == null) problems.Add("缺 NameTag");
                if (inspect == null && handCrank == null) problems.Add("既不可检视也不可摇转");

                if (inspect != null)
                {
                    var so = new SerializedObject(inspect);
                    var infoProp = so.FindProperty("info");
                    if (infoProp == null || infoProp.objectReferenceValue == null)
                    {
                        problems.Add("Inspectable.info 未绑定");
                    }
                }

                // 一条硬约定：检视与摇转不能同时挂，两套逻辑会抢器物姿态
                if (inspect != null && handCrank != null)
                {
                    problems.Add("同时挂了 Inspectable 与 HandCrank");
                }

                if (problems.Count > 0)
                {
                    missing++;
                    sb.AppendLine($"  ✗ {go.name}：{string.Join("、", problems)}");
                }
            }

            sb.AppendLine($"展台 {plinths} / 器物 {artifacts} / 可抓取 {grabbable} / 摇转 {crank} / 铭牌宿主 {labelHost} / 主角大件 {heroes}");
            sb.AppendLine($"有问题的器物 {missing} 件");

            // 12/12 起加的东西：展签、茶糊、器物音效、墙地顶材质、器物摆放。
            // 老判据一条都碰不到它们，所以单独一段。
            int extra = AuditExtras(all, sb);
            if (extra > 0)
            {
                sb.AppendLine($"新增项问题 {extra} 处");
            }

            // 走近自动弹卡：触发半径太小，玩家走到卡片贴脸的位置才触发，
            // 一进范围就被 TooClose 收起，观感等于"走近不出卡"。
            // 卡片立在展台前 0.95 m，半径 2.4 以上才留得出一段能读字的位置。
            int narrowCards = 0;
            foreach (var go in all)
            {
                var trig = go.GetComponent<ProximityTrigger>();
                if (trig == null || go.GetComponent<InfoPanel>() == null)
                {
                    continue;
                }
                if (trig.Radius < 2.4f)
                {
                    narrowCards++;
                    sb.AppendLine($"  ✗ {go.name} 触发半径 {trig.Radius:0.0} m，走近弹卡至少要 2.4 m");
                }
            }
            missing += narrowCards;

            if (plinths != 20)
            {
                sb.AppendLine($"  ✗ 展台数应为 20，实际 {plinths}");
            }
            if (labelHost == 0)
            {
                sb.AppendLine("  ✗ 场景里没有 InspectLabel，拿起器物不会出铭牌");
            }

            // —— 双语链路 ——
            // 三个条件少一个，英文态就是"按钮在、卡不变"或"卡翻了一半"。
            // 这几条不在旧判据里，靠人进 Play 按 L 才发现太慢。
            int langBad = AuditLanguage(all, sb);
            missing += langBad;

            string body = sb.ToString();
            if (missing == 0 && extra == 0 && plinths == 20 && labelHost > 0)
            {
                Debug.Log("[SceneAudit] 通过\n" + body);
            }
            else
            {
                Debug.LogWarning("[SceneAudit] 有问题\n" + body);
            }

            return body;
        }

        /// <summary>
        /// 双语链路：总控在、门厅有牌、每个展位的卡都有成句的英文。
        /// 缺英文的卡不会报错，只会在英文态静默退回中文——这种"看起来没事"的缺口
        /// 必须由自检点出来，否则演示当天才发现一半的卡还是中文。
        /// </summary>
        static int AuditLanguage(List<GameObject> all, StringBuilder sb)
        {
            int bad = 0;
            int points = 0, withEn = 0;
            LanguageDirector director = null;
            LanguagePlaque plaque = null;

            foreach (var go in all)
            {
                if (director == null)
                {
                    director = go.GetComponent<LanguageDirector>();
                }
                if (plaque == null)
                {
                    plaque = go.GetComponent<LanguagePlaque>();
                }
            }

            if (director == null)
            {
                sb.AppendLine("  ✗ 没有 LanguageDirector：L 键与语言牌都改不动语言态");
                bad++;
            }
            if (plaque == null)
            {
                sb.AppendLine("  ✗ 门厅没有 LanguagePlaque：头显里无法切语言（键盘在头显里按不到）");
                bad++;
            }
            else if (plaque.optionZh == null || plaque.optionEn == null || plaque.optionBoth == null)
            {
                sb.AppendLine("  ✗ 语言牌的三行选项没绑全，牌面不会高亮当前态");
                bad++;
            }

            foreach (var go in all)
            {
                var point = go.GetComponent<ExhibitPoint>();
                if (point == null)
                {
                    continue;
                }
                points++;

                var so = new SerializedObject(point);
                var prop = so.FindProperty("info");
                var info = prop != null ? prop.objectReferenceValue as InspectableInfo : null;
                if (info == null)
                {
                    sb.AppendLine($"  ✗ {go.name} 的 ExhibitPoint 没绑 info");
                    bad++;
                    continue;
                }

                if (info.HasEnglish)
                {
                    withEn++;
                }
                else
                {
                    sb.AppendLine($"  ✗ {go.name} 的卡缺英文（{info.displayName}），英文态会整张退回中文");
                    bad++;
                }
            }

            // 环境文字牌：章节牌、墙图版、馆名匾、导览图、结语牌、门斗牌……
            // 这些不是 InspectableInfo，走 LocalizedLabel。少译一块，观众切到英文时那面墙就还是中文。
            var labels = Object.FindObjectsOfType<LocalizedLabel>(true);
            int signs = 0, signsEn = 0;
            foreach (var l in labels)
            {
                if (string.IsNullOrEmpty(l.chinese))
                {
                    continue;
                }
                signs++;
                if (!string.IsNullOrEmpty(l.english))
                {
                    signsEn++;
                }
                else
                {
                    sb.AppendLine($"  ✗ 牌子 {l.transform.parent.parent?.name}/{l.name} 没填英文");
                    bad++;
                }
            }

            sb.AppendLine($"语言：总控 {(director != null ? "有" : "缺")} / 语言牌 {(plaque != null ? "有" : "缺")}"
                          + $" / 展位 {points} 个，英文齐 {withEn} 个 / 环境牌 {signs} 块，英文齐 {signsEn} 块");
            return bad;
        }

        /// <summary>
        /// 12/12 新增项。返回问题数，问题行追加到 sb。
        /// 只读，不改场景。
        /// </summary>
        static int AuditExtras(List<GameObject> all, StringBuilder sb)
        {
            int bad = 0;
            int plateOk = 0, withAudio = 0, hovered = 0, pasteOk = 0;
            var plinths = new List<Renderer>();
            foreach (var go in all)
            {
                if (go.name.StartsWith("Plinth_") && go.GetComponent<Renderer>() != null)
                {
                    plinths.Add(go.GetComponent<Renderer>());
                }
            }

            sb.AppendLine("—— 12/12 新增项 ——");

            foreach (var go in all)
            {
                // 展签：info 与牌子都绑了，画布已建在场景里，两行字非空
                var label = go.GetComponent<PlateLabel>();
                if (label != null)
                {
                    var so = new SerializedObject(label);
                    var canvas = FindByName(go.transform, "PlateCanvas");
                    string nameText = ReadText(canvas, "Name");
                    string metaText = ReadText(canvas, "Meta");

                    bool ok = so.FindProperty("info").objectReferenceValue != null
                           && so.FindProperty("plate").objectReferenceValue != null
                           && canvas != null
                           && !string.IsNullOrEmpty(nameText)
                           && !string.IsNullOrEmpty(metaText);

                    if (ok)
                    {
                        plateOk++;
                    }
                    else
                    {
                        bad++;
                        sb.AppendLine($"  ✗ 展签 {Path(go)}：画布{(canvas == null ? "未建" : "已建")}，" +
                                      $"名「{nameText}」，注「{metaText}」");
                    }
                }

                if (!go.name.StartsWith("Artifact_"))
                {
                    continue;
                }

                // 展点卡片：info / panel 两个引用缺一个，走近就没卡片
                var ep = go.GetComponent<ExhibitPoint>();
                if (ep != null)
                {
                    var so = new SerializedObject(ep);
                    if (so.FindProperty("info").objectReferenceValue == null)
                    {
                        bad++;
                        sb.AppendLine($"  ✗ {Path(go)}：ExhibitPoint.info 未绑定");
                    }
                    if (so.FindProperty("nameTag").objectReferenceValue == null)
                    {
                        bad++;
                        sb.AppendLine($"  ✗ {Path(go)}：ExhibitPoint.nameTag 未绑定");
                    }
                }

                // 器物音效：挂了 AudioSource 却没 clip，运行时会空转一路
                var sources = go.GetComponentsInChildren<AudioSource>(true);
                foreach (var src in sources)
                {
                    if (src.clip == null)
                    {
                        bad++;
                        sb.AppendLine($"  ✗ {Path(src.gameObject)}：AudioSource 没有 clip");
                    }
                }
                if (sources.Length > 0)
                {
                    withAudio++;
                }

                // 悬停描边
                var hover = Find<HoverHighlight>(go);
                if (hover != null)
                {
                    var soHover = new SerializedObject(hover);
                    var arr = soHover.FindProperty("targets");
                    if (arr == null || arr.arraySize == 0)
                    {
                        bad++;
                        sb.AppendLine($"  ✗ {Path(go)}：HoverHighlight.targets 是空的");
                    }
                    else
                    {
                        hovered++;
                    }
                }

                // 茶糊：三个引用缺一个，摇转就没有产物
                var paste = Find<PasteReveal>(go);
                if (paste != null)
                {
                    var soPaste = new SerializedObject(paste);
                    bool ok = soPaste.FindProperty("crank").objectReferenceValue != null
                           && soPaste.FindProperty("paste").objectReferenceValue != null
                           && soPaste.FindProperty("pasteRenderer").objectReferenceValue != null;
                    if (ok)
                    {
                        pasteOk++;
                    }
                    else
                    {
                        bad++;
                        sb.AppendLine($"  ✗ {Path(go)}：PasteReveal 的 crank / paste / pasteRenderer 没绑全");
                    }
                }

                // 摆放：器物整体包围盒对最近那个展台的台面
                bad += AuditPlacement(go, plinths, sb);
            }

            // 墙 / 地 / 顶：有没有掉回默认材质，或者材质丢了
            int surfWall = 0, surfFloor = 0, surfCeil = 0, lostMat = 0;
            foreach (var go in all)
            {
                var r = go.GetComponent<Renderer>();
                if (r == null)
                {
                    continue;
                }
                if (r.sharedMaterial == null)
                {
                    lostMat++;
                    bad++;
                    sb.AppendLine($"  ✗ {Path(go)}：材质丢失（会显示成洋红）");
                    continue;
                }
                string shName = r.sharedMaterial.shader.name;
                bool isSurf = shName == "ShanhaiBamin/Surface";
                bool isWallPaper = shName == "ShanhaiBamin/HallWall";
                if (!isSurf && !isWallPaper)
                {
                    continue;
                }
                // 厝厅天井后顶板叫 Ceiling_W/E/S/N，圆厅顶板也是圆盘改名的可能性留在这里
                if (go.name == "Floor" || go.name.StartsWith("Floor_"))
                {
                    if (isSurf) surfFloor++;
                }
                else if (go.name == "Ceiling" || go.name.StartsWith("Ceiling_"))
                {
                    // 天花可用 Surface（旧木板顶）或 HallWall（2026-12-17 各厅主题顶面）
                    if (isSurf || isWallPaper) surfCeil++;
                }
                else if (go.name.StartsWith("Wall_") || go.name.StartsWith("ArcWall") || go.name.StartsWith("Arc_") || go.name.StartsWith("Cut_") || go.name.StartsWith("Lintel_"))
                {
                    if (isSurf || isWallPaper) surfWall++;
                }
            }

            // 头显入口：没有 XR Origin 就没有跟踪，也没有能用的主相机
            int xrOrigins = 0;
            foreach (var go in all)
            {
                if (go.name.StartsWith("XR Origin"))
                {
                    xrOrigins++;
                }
            }

            // 两套 rig 必须由 PlayerRigSwitcher 二选一：同时启用会出现两个 MainCamera
            // 抢 Camera.main、两个 AudioListener 叠加，而且相机来源不确定。
            bool rigWired = false;
            var switcher = Object.FindObjectOfType<ShanhaiBamin.Player.PlayerRigSwitcher>(true);
            if (switcher != null)
            {
                var soSwitcher = new SerializedObject(switcher);
                var soDesktop = soSwitcher.FindProperty("desktopRig");
                var soXr = soSwitcher.FindProperty("xrRig");
                rigWired = soDesktop != null && soXr != null
                           && soDesktop.objectReferenceValue != null
                           && soXr.objectReferenceValue != null;
            }

            sb.AppendLine($"展签 {plateOk} 块正常 / 器物带音效 {withAudio} 件 / 悬停描边 {hovered} 件 / 茶糊 {pasteOk} 个");
            sb.AppendLine($"新表面：墙 {surfWall} / 地 {surfFloor} / 顶 {surfCeil}");
            sb.AppendLine($"XR Origin {xrOrigins} 个 / 玩家切换器 {(rigWired ? "已接线" : "缺")}");

            // 头显里没有键盘：视线交互必须还有手柄扳机或注视停留这条腿，
            // 只留 F 键的话，检视、收藏、开关在头显里全部按不动，而场景照样全绿。
            bool gazeWired = false;
            int gazeHosts = 0;
            foreach (var gpc in Object.FindObjectsOfType<ShanhaiBamin.UI.GazePromptController>(true))
            {
                gazeHosts++;
                var soGaze = new SerializedObject(gpc);
                var soTrigger = soGaze.FindProperty("useControllerTrigger");
                var soDwell = soGaze.FindProperty("dwellSeconds");
                bool triggerOn = soTrigger != null && soTrigger.boolValue;
                float dwell = soDwell != null ? soDwell.floatValue : 0f;
                if (triggerOn || dwell > 0.2f)
                {
                    gazeWired = true;
                }
            }
            sb.AppendLine($"视线交互 {gazeHosts} 处 / VR 输入 {(gazeWired ? "扳机+停留 已开" : "只有键盘")}");

            // 手机 / 地图面板：头显里没有 P / M 键，面键映射必须开着
            bool panelsWired = true;
            int panelHosts = 0;
            foreach (var phone in Object.FindObjectsOfType<ShanhaiBamin.UI.PhonePanel>(true))
            {
                panelHosts++;
                var soPanel = new SerializedObject(phone);
                var prop = soPanel.FindProperty("useControllerButtons");
                if (prop != null && !prop.boolValue)
                {
                    panelsWired = false;
                }
            }
            foreach (var map in Object.FindObjectsOfType<ShanhaiBamin.UI.MapPanel>(true))
            {
                panelHosts++;
                var soPanel = new SerializedObject(map);
                var prop = soPanel.FindProperty("useControllerButtons");
                if (prop != null && !prop.boolValue)
                {
                    panelsWired = false;
                }
            }
            sb.AppendLine($"手机/地图面板 {panelHosts} 处 / VR 面键 {(panelsWired ? "X 手机 · Y/B 翻页 · A 地图 已开" : "只有键盘 P/M")}");
            if (panelHosts > 0 && !panelsWired)
            {
                bad++;
                sb.AppendLine("  ✗ 手机/地图只认键盘 P/M，头显里打不开也翻不了页");
            }

            // 潮汐：手轮在、海面接上、声源接上，三样缺一样「改变环境」就只剩转轮子空转
            var tide = Object.FindObjectOfType<ShanhaiBamin.Environment.TideDirector>(true);
            bool tideWheel = false, tideSea = false, tideAudio = false;
            if (tide != null)
            {
                var soTide = new SerializedObject(tide);
                var pWheel = soTide.FindProperty("wheel");
                var pSea = soTide.FindProperty("seaPlane");
                var pSeaR = soTide.FindProperty("seaRenderer");
                var pAudio = soTide.FindProperty("seaAudio");
                tideWheel = pWheel != null && pWheel.objectReferenceValue != null;
                tideSea = pSea != null && pSea.objectReferenceValue != null
                          && pSeaR != null && pSeaR.objectReferenceValue != null;
                tideAudio = pAudio != null && pAudio.objectReferenceValue != null;
            }
            sb.AppendLine($"潮汐 {(tide != null ? "有总控" : "缺")} / 手轮 {(tideWheel ? "已接" : "缺")}"
                          + $" / 海面与材质 {(tideSea ? "已接" : "缺")} / 浪声 {(tideAudio ? "已接" : "缺")}");

            if (tide == null || !tideWheel || !tideSea)
            {
                bad++;
                sb.AppendLine("  ✗ 潮汐链路不全：手轮或海面没接上，转手轮海面不会动，「改变环境」变成空转");
            }
            else if (!tideAudio)
            {
                sb.AppendLine("  ⚠ 潮汐没接海浪声源：水面、雾、材质会变，声音不跟着变");
            }

            // 文创店：商品、篮子、结算台三件套。少一样 rubric 的「加入购物篮」就没得演示
            var shopItems = Object.FindObjectsOfType<ShanhaiBamin.Shop.ShopItem>(true);
            var basket = Object.FindObjectOfType<ShanhaiBamin.Shop.ShoppingBasket>(true);
            var counter = Object.FindObjectOfType<ShanhaiBamin.Shop.CheckoutCounter>(true);
            int homeless = 0, priceless = 0;
            foreach (var item in shopItems)
            {
                if (item.home == null) homeless++;
                if (item.price <= 0f) priceless++;
            }
            sb.AppendLine($"文创店 商品 {shopItems.Length} 件 / 篮子 {(basket != null ? "有" : "缺")}"
                          + $" / 结算台 {(counter != null ? "有" : "缺")}"
                          + $" / 无原位 {homeless} 件 / 无价格 {priceless} 件");

            if (shopItems.Length < 5 || basket == null || counter == null)
            {
                bad++;
                sb.AppendLine("  ✗ 文创店不全：商品不足 5 件或篮子/结算台缺失，选择物体这条无法演示");
            }
            if (homeless > 0 || priceless > 0)
            {
                bad++;
                sb.AppendLine("  ✗ 有商品缺原位或价格：结算后回不去货架，或总价算成 0");
            }

            if (surfFloor == 0 || surfCeil == 0 || surfWall == 0)
            {
                bad++;
                sb.AppendLine("  ✗ 墙 / 地 / 顶没走 ShanhaiBamin/Surface 或 HallWall，表面改造没落到场景上");
            }
            if (xrOrigins == 0)
            {
                // 这条不计进 bad：它不是接线错误，是整条头显链路还没开始
                sb.AppendLine("  ⚠ 场景里没有 XR Origin，20 个接近触发器找不到玩家，走近不会弹卡片也不会响");
            }
            else if (!rigWired)
            {
                bad++;
                sb.AppendLine("  ✗ 有 XR Origin 但没有 PlayerRigs 切换器（或缺 desktopRig / xrRig 引用），"
                              + "桌面与头显两套相机会同时抢 MainCamera");
            }

            if (gazeHosts == 0)
            {
                bad++;
                sb.AppendLine("  ✗ 主相机上没有 GazePromptController，展签悬停与检视全都不触发");
            }
            else if (!gazeWired)
            {
                bad++;
                sb.AppendLine("  ✗ 视线交互只认键盘 F，头显里检视 / 收藏 / 开关都按不动（10+10 分的交互项）");
            }

            // 入馆序：馆名匾、导览图墙、开馆磬。三样少一样，门厅就没有"介绍环节"。
            GameObject plaque = null, guide = null, bell = null;
            foreach (var go in all)
            {
                if (go.name == "IntroTitlePlaque") plaque = go;
                else if (go.name == "IntroGuideBoard") guide = go;
                else if (go.name == "IntroBell") bell = go;
            }

            if (plaque == null)
            {
                bad++;
                sb.AppendLine("  ✗ 门厅没有馆名匾 IntroTitlePlaque");
            }
            else
            {
                string t = ReadText(plaque.transform, "Title");
                string s = ReadText(plaque.transform, "Sub");
                if (string.IsNullOrEmpty(t) || string.IsNullOrEmpty(s))
                {
                    bad++;
                    sb.AppendLine($"  ✗ 馆名匾画布未生成或文字为空：「{t}」「{s}」");
                }
            }

            if (guide == null)
            {
                bad++;
                sb.AppendLine("  ✗ 门厅没有导览图墙 IntroGuideBoard");
            }
            else
            {
                string body = ReadText(guide.transform, "Body");
                if (string.IsNullOrEmpty(body))
                {
                    bad++;
                    sb.AppendLine("  ✗ 导览图文字带未生成或为空");
                }

                var ep = guide.GetComponent<ExhibitPoint>();
                if (ep == null)
                {
                    bad++;
                    sb.AppendLine("  ✗ 导览图墙没挂 ExhibitPoint，走近不出欢迎卡");
                }
                else
                {
                    var so = new SerializedObject(ep);
                    if (so.FindProperty("info").objectReferenceValue == null ||
                        so.FindProperty("nameTag").objectReferenceValue == null)
                    {
                        bad++;
                        sb.AppendLine("  ✗ 导览图墙的 info / nameTag 没绑全");
                    }
                }

                int planBlocks = 0;
                foreach (Transform child in guide.transform)
                {
                    if (child.name.StartsWith("Hall_") || child.name.StartsWith("Corr_") ||
                        child.name == "Plan_Sea" || child.name == "PlanMarker")
                    {
                        planBlocks++;
                    }
                }
                if (planBlocks < 15)
                {
                    bad++;
                    sb.AppendLine($"  ✗ 导览图平面块只有 {planBlocks} 个，应为 15（六厅加出馆门斗、六条走廊、海面、红点）");
                }
            }

            if (bell == null || bell.GetComponent<AudioSource>()?.clip == null)
            {
                bad++;
                sb.AppendLine("  ✗ 开馆磬 IntroBell 不存在或没有音频");
            }

            // 海厅北缘封口：石栏可见、隐形挡墙有碰撞体没渲染器。
            // 缺了它玩家从敞开的北面走出去，掉穿无碰撞的海面落进虚空。
            GameObject seaCurb = null, seaBlocker = null;
            foreach (var go in all)
            {
                if (go.name == "SeaEdgeCurb") seaCurb = go;
                else if (go.name == "SeaEdgeBlocker") seaBlocker = go;
            }
            if (seaCurb == null || seaCurb.GetComponent<Renderer>() == null ||
                seaCurb.GetComponent<Collider>() == null)
            {
                bad++;
                sb.AppendLine("  ✗ 海厅北缘观海石栏 SeaEdgeCurb 缺失或没有渲染/碰撞");
            }
            if (seaBlocker == null || seaBlocker.GetComponent<BoxCollider>() == null ||
                seaBlocker.GetComponent<Renderer>() != null)
            {
                bad++;
                sb.AppendLine("  ✗ 海厅北缘隐形挡墙 SeaEdgeBlocker 缺失、没有 BoxCollider 或不该带渲染器");
            }

            // 厝厅东墙通柜：柜体 + 五片玻璃 + 六块托板 + 柜后背景壁。
            // 少一样说明构建中断，展厅东墙会退回成一面空墙。
            GameObject vitrine = null;
            foreach (var go in all)
            {
                if (go.name == "VitrineWall_Z3")
                {
                    vitrine = go;
                    break;
                }
            }
            if (vitrine == null)
            {
                bad++;
                sb.AppendLine("  ✗ 厝厅北墙通柜 VitrineWall_Z3 不存在");
            }
            else
            {
                int glass = 0, pads = 0, mural = 0;
                foreach (var t in vitrine.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("Glass_")) glass++;
                    else if (t.name.StartsWith("Pad_")) pads++;
                    else if (t.name == "Mural_Panel") mural++;
                }
                if (glass < 5 || pads < 8 || mural < 1)
                {
                    bad++;
                    sb.AppendLine($"  ✗ 通柜缺件：玻璃 {glass}/5、托板 {pads}/8、背景壁 {mural}/1");
                }

                // 碰撞体方向哨：整柜沿局部 Z 建长（6.4 m），局部 X 是进深。
                // 判据取两个水平轴的较小值当进深（<1.5 m）。一旦有人把世界包围盒
                // 尺寸不换算直接塞给转过 90° 的根，长宽会对调，进深变成 6 m——
                // 柜前一条空气墙（12/13 实机就是这么中招的）。
                var vcol = vitrine.GetComponent<BoxCollider>();
                if (vcol == null)
                {
                    bad++;
                    sb.AppendLine("  ✗ 通柜缺碰撞体，玩家会走进柜子");
                }
                else
                {
                    float depth = Mathf.Min(vcol.size.x, vcol.size.z);
                    float length = Mathf.Max(vcol.size.x, vcol.size.z);
                    if (depth > 1.5f || depth < 0.2f || length < 4f)
                    {
                        bad++;
                        sb.AppendLine($"  ✗ 通柜碰撞体尺寸异常（进深 {depth:F2} / 长 {length:F2} m），柜前会有空气墙");
                    }
                }
            }

            // 四厅入口的单元说明牌：展览的第一叙事层级，缺一块观众就不知道这一厅在讲什么
            var missingChapters = new List<string>();
            foreach (var id in new[] { "Z1", "Z2", "Z3", "Z4" })
            {
                var chapter = GameObject.Find($"HallChapter_{id}");
                if (chapter == null || chapter.transform.Find("ChapterCanvas") == null)
                {
                    missingChapters.Add(id);
                }
            }
            if (missingChapters.Count > 0)
            {
                bad++;
                sb.AppendLine($"  ✗ 单元说明牌缺失：{string.Join("、", missingChapters)}");
            }

            // 墙面图版 12 块：茶厅工序 6 / 茶路 4 / 厝厅材料 2。
            // 少一块就是一面墙退回空白——12/13 之前正是"地面满、墙上空"。
            // 厝厅从 3 块减到 2 块：东墙开了通海厅的门洞，西墙让给沿墙通柜，
            // 只剩门洞两侧各 1.9 m。
            int wallPanels = 0;
            foreach (var go in all)
            {
                if (go.name.StartsWith("TeaCraft_") || go.name.StartsWith("TeaRoad_") ||
                    go.name.StartsWith("HouseCraft_"))
                {
                    if (go.transform.Find("Canvas") != null)
                    {
                        wallPanels++;
                    }
                }
            }
            if (wallPanels < 12)
            {
                bad++;
                sb.AppendLine($"  ✗ 墙面图版 {wallPanels}/12（茶厅工序 6 + 茶路 4 + 厝厅材料 2）");
            }

            // 尾厅：结语墙 + 四厅回顾 + 留言台 + 长凳 + 出馆门斗。
            // U 形动线靠这一段收住——缺了出馆门斗，观众走到尾厅南门就是一面墙，
            // 又变成"看完不知道往哪走"。
            var finale = GameObject.Find("FinalePanel");
            if (finale == null || finale.transform.Find("FinaleCanvas") == null)
            {
                bad++;
                sb.AppendLine("  ✗ 尾厅结语墙 FinalePanel / FinaleCanvas 缺失");
            }
            else
            {
                bool desk = GameObject.Find("FinaleDesk") != null;
                bool bench = GameObject.Find("FinaleBench") != null;
                if (!desk || !bench)
                {
                    bad++;
                    sb.AppendLine($"  ✗ 尾厅缺件：留言台 {(desk ? "有" : "缺")}、长凳 {(bench ? "有" : "缺")}");
                }

                int recap = 0;
                for (int i = 0; i < 4; i++)
                {
                    var r = GameObject.Find($"Recap_{i}");
                    if (r != null && r.transform.Find("Canvas") != null)
                    {
                        recap++;
                    }
                }
                if (recap < 4)
                {
                    bad++;
                    sb.AppendLine($"  ✗ 尾厅四厅回顾 {recap}/4");
                }
            }

            // 出馆门斗：北墙接尾厅南门那 3 m 廊，南墙一道关着的木门。
            var lobby = GameObject.Find("ExitLobby");
            if (lobby == null || lobby.transform.Find("ExitSign") == null)
            {
                bad++;
                sb.AppendLine("  ✗ 出馆门斗 ExitLobby / ExitSign 缺失，动线在尾厅断头");
            }

            // 传送钮：南门是装饰，死路的解法全靠它。牌和组件缺一个就等于没做
            if (lobby != null)
            {
                var post = lobby.transform.Find("TeleportPost");
                var comp = post != null ? post.GetComponent<ShanhaiBamin.Interaction.TeleportHome>() : null;
                if (comp == null)
                {
                    bad++;
                    sb.AppendLine("  ✗ 门斗传送钮 TeleportPost 缺失或没挂 TeleportHome，出馆仍是死路");
                }
            }

            // 远景板：海厅北望与厝厅天井各一块。
            // 这两处原来抬头/远望都是一块相机背景色，看不出海也看不出天；
            // 板子或贴图掉了不会有任何报错，只是画面悄悄退回纯色，所以单列一条。
            foreach (var boardName in new[] { "SeaBackdrop", "SkywellSky" })
            {
                GameObject board = null;
                foreach (var go in all)
                {
                    if (go.name == boardName)
                    {
                        board = go;
                        break;
                    }
                }

                if (board == null)
                {
                    bad++;
                    sb.AppendLine($"  ✗ 缺远景板 {boardName}（海厅北望 / 厝厅天井会退回相机背景色）");
                    continue;
                }

                var bmr = board.GetComponent<MeshRenderer>();
                var bmat = bmr != null ? bmr.sharedMaterial : null;
                if (bmat == null || bmat.GetTexture("_MainTex") == null)
                {
                    bad++;
                    sb.AppendLine($"  ✗ 远景板 {boardName} 没有贴图");
                }
            }

            bad += AuditPath(sb);

            return bad;
        }

        /// <summary>
        /// 动线连通性：沿参观路径取点，逐点验"脚下有地板、身位里没墙"。
        ///
        /// 为什么要这条：U 形平面的门洞是按厅的相对位置算的，只要有一处门洞
        /// 和走廊对不上（比如尾厅中心 27、海厅南门 30），走廊就直接怼在实墙上，
        /// 而截图从厅里看完全正常——只有走进那条廊才发现过不去。
        /// 采样点按参观顺序排，一处断掉后面的都会报，方便定位。
        /// </summary>
        static int AuditPath(StringBuilder sb)
        {
            var pts = new (string name, Vector3 p)[]
            {
                ("门厅", new Vector3(0f, 0f, 0f)),
                ("门厅—山厅走廊", new Vector3(0f, 0f, 7f)),
                ("山厅", new Vector3(0f, 0f, 15f)),
                ("山厅—茶厅走廊", new Vector3(0f, 0f, 23f)),
                ("茶厅", new Vector3(0f, 0f, 34f)),
                ("茶厅—厝厅走廊", new Vector3(0f, 0f, 45f)),
                ("厝厅", new Vector3(0f, 0f, 53f)),
                ("厝厅东门", new Vector3(8f, 0f, 53f)),
                ("东廊中段", new Vector3(14f, 0f, 53f)),
                ("海厅西门", new Vector3(20f, 0f, 53f)),
                ("海厅", new Vector3(30f, 0f, 52f)),
                ("海厅南门", new Vector3(30f, 0f, 45f)),
                ("海厅—尾厅走廊", new Vector3(30f, 0f, 43f)),
                ("尾厅北门", new Vector3(30f, 0f, 41f)),
                ("尾厅", new Vector3(30f, 0f, 35f)),
                ("尾厅南门", new Vector3(30f, 0f, 29f)),
                ("尾厅—门斗走廊", new Vector3(30f, 0f, 27.5f)),
                ("出馆门斗", new Vector3(30f, 0f, 24f)),
            };

            int bad = 0;
            foreach (var t in pts)
            {
                var eye = new Vector3(t.p.x, 1.0f, t.p.z);

                // 脚下要有地板：从 1 m 高向下打，命中面得是地面高度
                if (!Physics.Raycast(eye, Vector3.down, out var hit, 1.6f) || hit.point.y > 0.3f)
                {
                    bad++;
                    sb.AppendLine($"  ✗ 动线断在「{t.name}」：脚下没有地板");
                    continue;
                }

                // 身位里不能有墙：0.7 × 1.0 × 0.7 的盒子，够一个人过就行
                var hits = Physics.OverlapBox(new Vector3(t.p.x, 1.2f, t.p.z),
                    new Vector3(0.35f, 0.5f, 0.35f), Quaternion.identity);
                foreach (var c in hits)
                {
                    if (c.name.StartsWith("Wall") || c.name.StartsWith("Cut_"))
                    {
                        bad++;
                        sb.AppendLine($"  ✗ 动线被墙挡住：「{t.name}」处的 {c.name}");
                        break;
                    }
                }
            }

            if (bad == 0)
            {
                sb.AppendLine($"  ✓ 动线连通：{pts.Length} 个采样点全部有地板、无遮挡");
            }

            return bad;
        }

        /// <summary>器物包围盒与台面：悬空、下穿、超出台面。</summary>
        static int AuditPlacement(GameObject artifact, List<Renderer> plinths, StringBuilder sb)
        {
            if (plinths.Count == 0)
            {
                return 0;
            }

            var renderers = artifact.GetComponentsInChildren<Renderer>(true);
            bool any = false;
            Bounds b = default;
            foreach (var r in renderers)
            {
                if (!r.enabled || r is ParticleSystemRenderer)
                {
                    continue;
                }
                if (!any)
                {
                    b = r.bounds;
                    any = true;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }
            if (!any)
            {
                return 0;
            }

            Renderer best = null;
            float bestD = float.MaxValue;
            foreach (var p in plinths)
            {
                Vector3 c = p.bounds.center;
                float d = (c.x - b.center.x) * (c.x - b.center.x) + (c.z - b.center.z) * (c.z - b.center.z);
                if (d < bestD)
                {
                    bestD = d;
                    best = p;
                }
            }

            Bounds t = best.bounds;
            int bad = 0;

            float gap = b.min.y - t.max.y;
            if (gap > 0.03f)
            {
                bad++;
                sb.AppendLine($"  ✗ {Path(artifact)} 悬空：最低点比台面高 {gap * 100f:0} cm（台 {best.name}）");
            }
            else if (gap < -0.03f)
            {
                bad++;
                sb.AppendLine($"  ✗ {Path(artifact)} 下穿：最低点比台面低 {-gap * 100f:0} cm（台 {best.name}）");
            }

            float overX = Mathf.Max(b.max.x - t.max.x, t.min.x - b.min.x);
            float overZ = Mathf.Max(b.max.z - t.max.z, t.min.z - b.min.z);
            float over = Mathf.Max(overX, overZ);
            if (over > 0.03f)
            {
                bad++;
                sb.AppendLine($"  ✗ {Path(artifact)} 超出台面 {over * 100f:0} cm（台 {best.name}，器物 {b.size.x:0.00}×{b.size.z:0.00} m，台 {t.size.x:0.00}×{t.size.z:0.00} m）");
            }

            return bad;
        }

        static Transform FindByName(Transform t, string name)
        {
            if (t.name == name)
            {
                return t;
            }
            for (int i = 0; i < t.childCount; i++)
            {
                var hit = FindByName(t.GetChild(i), name);
                if (hit != null)
                {
                    return hit;
                }
            }
            return null;
        }

        static string ReadText(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }
            var text = FindByName(root, childName)?.GetComponent<UnityEngine.UI.Text>();
            return text == null ? null : text.text;
        }

        static string Path(GameObject go)
        {
            string p = go.name;
            for (var t = go.transform.parent; t != null; t = t.parent)
            {
                p = t.name + "/" + p;
            }
            return p;
        }

        /// <summary>先看自己，再看子树（含未激活）。</summary>
        static T Find<T>(GameObject go) where T : Component
        {
            var own = go.GetComponent<T>();
            if (own != null)
            {
                return own;
            }
            return go.GetComponentInChildren<T>(true);
        }

        static void Collect(Transform t, List<GameObject> sink)        {
            sink.Add(t.gameObject);
            for (int i = 0; i < t.childCount; i++)
            {
                Collect(t.GetChild(i), sink);
            }
        }
    }
}
