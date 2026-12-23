using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Environment;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.Player;
using ShanhaiBamin.Shop;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.Demo
{
    /// <summary>
    /// 介绍片 v2.0（2026-12-21 大纲）的 8 段分镜。
    ///
    /// 与 12/15 版的区别不在机位，在时间轴：整片 280 s，一句话一个镜头，
    /// 50 条英文旁白由 Tools/gen_film_narration.py 出，时间码写死在 §5.3。
    /// 所以这里的每一段都按"段内绝对秒"排拍子：At(t) 等到段内第 t 秒，
    /// 拍子与旁白时间码对齐，段末对齐到目标帧数（At(Total - PadEnd) 之后
    /// Run() 还会补 8 帧，加回来正好是整数秒）。
    ///
    /// 机位动作与旁白并行：镜头动作用 StartCoroutine 起，本协程只等字幕与拍子。
    /// </summary>
    public partial class DemoFilm
    {
        /// <summary>Run() 在分镜结束后固定补录 8 帧；段末提前这么多秒收尾，总帧数才对得上。</summary>
        const float PadEnd = 8f / 30f;

        float filmT0;
        bool filmClockSet;

        TextMesh tagMesh;
        TextMesh tagShadow;
        TextMesh cardTitle;
        TextMesh cardSub;
        Renderer fadeQuad;

        // ---------- 时间轴 ----------

        IEnumerator At(float t)
        {
            if (!filmClockSet)
            {
                filmT0 = Time.time;
                filmClockSet = true;
            }

            while (Time.time - filmT0 < t)
            {
                ApplyPose();
                yield return null;
            }
        }

        // ---------- 屏上字 / 字卡 / 淡出 ----------

        /// <summary>
        /// 走完再瞄：WalkTo 收尾会把 wantYaw 改回行进方向，
        /// 并行起 LookAt 会被这一步覆盖（结算面板就是这么跑到画面右边的）。
        /// </summary>
        IEnumerator WalkThenLook(Vector3[] path, float walkTime, Vector3 target, float turnTime)
        {
            yield return StartCoroutine(WalkPath(path, walkTime));
            yield return StartCoroutine(LookAt(target, turnTime));
        }

        void BuildTag()
        {
            if (tagMesh != null)
            {
                return;
            }

            var root = new GameObject("FilmTag");
            root.transform.SetParent(head, false);
            root.transform.localPosition = new Vector3(0f, 0.315f, 1.10f);
            root.transform.localRotation = Quaternion.identity;

            tagShadow = MakeTextMesh(root.transform, "TagShadow", 48, 0.0034f,
                new Color(0.02f, 0.02f, 0.03f, 0.88f), new Vector3(0.0012f, -0.0026f, 0.0012f));
            tagMesh = MakeTextMesh(root.transform, "Tag", 48, 0.0034f,
                new Color(0.99f, 0.93f, 0.79f), new Vector3(0f, 0f, -0.0012f));

            Tint(tagMesh, 0f);
            Tint(tagShadow, 0f);
        }

        /// <summary>屏上字：厅名 / 器物名 / 数字。不压字幕，走屏幕上方一点。</summary>
        IEnumerator TagRoutine(string text, float hold)
        {
            if (subMode == "none" && tagMesh == null)
            {
                yield break;
            }

            BuildTag();

            tagMesh.text = text ?? "";
            tagShadow.text = tagMesh.text;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.25f;
                Tint(tagMesh, t);
                Tint(tagShadow, t * 0.85f);
                yield return null;
            }

            float rest = hold - 0.25f;
            while (rest > 0f)
            {
                rest -= Time.deltaTime;
                yield return null;
            }

            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.35f;
                Tint(tagMesh, 1f - t);
                Tint(tagShadow, (1f - t) * 0.85f);
                yield return null;
            }

            Tint(tagMesh, 0f);
            Tint(tagShadow, 0f);
        }

        void TagNow(string text, float hold)
        {
            if (subMode == "none" || subMode == "post")
            {
                return;
            }

            StartCoroutine(TagRoutine(text, hold));
        }

        void BuildCard()
        {
            if (cardTitle != null)
            {
                return;
            }

            var root = new GameObject("FilmCard");
            root.transform.SetParent(head, false);
            root.transform.localPosition = new Vector3(0f, 0.055f, 1.35f);
            root.transform.localRotation = Quaternion.identity;

            cardTitle = MakeTextMesh(root.transform, "Title", 128, 0.0074f,
                new Color(0.97f, 0.93f, 0.84f), new Vector3(0f, 0f, 0f));
            cardSub = MakeTextMesh(root.transform, "Sub", 44, 0.0032f,
                new Color(0.82f, 0.78f, 0.68f), new Vector3(0f, -0.115f, 0f));

            Tint(cardTitle, 0f);
            Tint(cardSub, 0f);
        }

        /// <summary>大字卡：片名 / 片尾署名。主行大、副行小，整块居中。</summary>
        IEnumerator CardRoutine(string title, string sub, float hold)
        {
            if (subMode == "post")
            {
                // 片名 / 片尾字卡也交给后期 ASS，整片只留一套排版
                yield return null;
                yield break;
            }

            BuildCard();

            cardTitle.text = title ?? "";
            cardSub.text = sub ?? "";

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.6f;
                Tint(cardTitle, t);
                Tint(cardSub, t * 0.95f);
                yield return null;
            }

            float rest = hold - 0.6f;
            while (rest > 0f)
            {
                rest -= Time.deltaTime;
                yield return null;
            }
        }

        void BuildFade()
        {
            if (fadeQuad != null)
            {
                return;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "FilmFade";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.32f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(1.4f, 0.9f, 1f);

            var mat = new Material(Shader.Find("Sprites/Default")) { name = "M_FilmFade" };
            mat.color = new Color(0f, 0f, 0f, 0f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.GetComponent<Renderer>().receiveShadows = false;

            fadeQuad = go.GetComponent<Renderer>();
        }

        IEnumerator Fade(float from, float to, float duration)
        {
            BuildFade();
            var mat = fadeQuad.sharedMaterial;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.05f, duration);
                mat.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, Mathf.Clamp01(t)));
                yield return null;
            }
            mat.color = new Color(0f, 0f, 0f, to);
        }

        // ---------- 00 · 序章（门厅，24 s + 片头 4 s 冷开另拼） ----------

        IEnumerator Seg01EntranceV2()
        {
            rig.position = new Vector3(0f, 0f, -4.2f);
            SetYawPitch(0f, 0f);

            // 0.0–0.5 黑场：一声磬落在这里，画面还没亮
            var savedMask = cam.cullingMask;
            var savedFlags = cam.clearFlags;
            var savedBg = cam.backgroundColor;
            cam.cullingMask = 0;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            yield return At(0.5f);

            // 0.5–5.5 灯亮，缓推向馆名匾
            cam.cullingMask = savedMask;
            cam.clearFlags = savedFlags;
            cam.backgroundColor = savedBg;

            StartCoroutine(WalkTo(new Vector3(0f, 0f, -0.8f), 4.4f));
            StartCoroutine(LookAt(new Vector3(0f, 2.62f, 4.9f), 1.0f));

            // 0:09.85 论点句
            yield return At(5.85f);
            yield return Subtitles("八山一水一分田",
                "In Fujian, they say it's eight mountains, one river, and one field.", 4.2f);
            TagNow("8 mountains · 1 river · 1 field", 3.2f);

            // 0-2 后半：半步横移看全景
            yield return At(6.2f);
            StartCoroutine(TurnTo(-24f, 0f, 2.6f));
            yield return At(8.8f);
            StartCoroutine(TurnTo(0f, 0f, 2.6f));

            // 0-3 导览图：动线点亮 → 俯视地图
            yield return At(11.5f);
            StartCoroutine(TurnTo(-88f, 0f, 1.2f));
            StartCoroutine(WalkTo(new Vector3(-3.55f, 0f, 0.30f), 2.2f));
            yield return Subtitles("一条线走完：从山，到海",
                "You walk it in one line — from the hills down to the sea.", 3.2f);

            yield return At(13.2f);
            StartCoroutine(LookAt(new Vector3(-5.82f, 1.90f, 0.30f), 1.0f));
            TagNow("Map · overhead plan", 3.0f);

            yield return At(13.6f);
            var map = FindActive<MapPanel>();
            if (map != null)
            {
                map.Toggle();
                yield return At(15.9f);
                map.Toggle();
            }

            // 0-4 走近弹卡 → 退半步 → 语言三态 → 转身进北通道
            yield return At(17.4f);
            StartCoroutine(WalkTo(new Vector3(-4.62f, 0f, 0.30f), 1.2f));
            yield return Subtitles("走到图前，卡片自己弹出来",
                "Come up to the map and a card opens by itself.", 2.6f);

            yield return At(18.4f);
            InfoPanel.Suppressed = false;
            InfoPanel.HideAll();

            yield return At(19.4f);
            InfoPanel.Suppressed = true;
            InfoPanel.HideAll();
            StartCoroutine(WalkTo(new Vector3(-3.35f, 0f, 0.30f), 1.1f));
            StartCoroutine(TurnTo(-88f, 0f, 0.9f));

            yield return At(21.1f);
            StartCoroutine(TurnTo(0f, 0f, 0.9f));
            yield return Subtitles("中文 · English · 双语",
                "Chinese, English, or both.", 1.9f);
            TagNow("中文 · English · 双语", 2.4f);

            if (LanguageDirector.Instance != null)
            {
                yield return At(21.6f);
                LanguageDirector.Instance.Set(LanguageMode.Chinese);
                yield return At(22.2f);
                LanguageDirector.Instance.Set(LanguageMode.Both);
                yield return At(22.8f);
                LanguageDirector.Instance.Set(LanguageMode.English);
            }

            yield return At(23.0f);
            StartCoroutine(WalkTo(new Vector3(0f, 0f, 2.6f), 1.0f));

            yield return At(24f - PadEnd);
        }

        // ---------- 01 · 山厅（44 s） ----------

        IEnumerator Seg02MountainV2()
        {
            rig.position = new Vector3(0f, 0f, 9.6f);
            SetYawPitch(0f, 0f);

            StartCoroutine(WalkTo(new Vector3(0f, 0f, 11.6f), 2.4f));

            yield return At(0.9f);
            TagNow("Mountain Hall · 山厅", 3.0f);

            yield return At(1.2f);
            yield return Subtitles("先从山里说起", "Let's start in the mountains.", 1.7f);

            yield return At(3.0f);
            StartCoroutine(LookAt(new Vector3(0f, 0.82f, 15f), 0.9f));

            // 1-2 土楼全貌，绕东半圈
            yield return At(5.4f);
            StartCoroutine(WalkPath(new[]
            {
                new Vector3(1.55f, 0f, 12.50f),
                new Vector3(2.75f, 0f, 14.20f),
                new Vector3(2.55f, 0f, 15.95f),
                new Vector3(1.45f, 0f, 17.00f),
                new Vector3(0f, 0f, 17.45f),
            }, 6.4f));
            yield return Subtitles("这是土楼：三四层、几十间房，中间一个天井",
                "This is a tulou: three or four floors, dozens of rooms, one courtyard.", 4.8f);

            yield return At(10.9f);
            yield return Subtitles("一整个宗族，住在里面",
                "A whole clan lived in it.", 1.6f);

            // 1-3 细节：夯土收分、卵石墙脚
            yield return At(13.0f);
            StartCoroutine(WalkTo(new Vector3(0f, 0f, 16.95f), 1.1f));
            StartCoroutine(LookAt(new Vector3(0f, 0.62f, 16.76f), 1.4f));

            yield return At(13.5f);
            TagNow("Ø 3.1 m · H 1.44 m", 3.2f);
            yield return Subtitles("夯土墙，木模里一层层夯实",
                "Rammed earth, pounded solid in timber formwork.", 3.0f);

            yield return At(16.9f);
            StartCoroutine(LookAt(new Vector3(0f, 0.12f, 16.74f), 1.5f));

            yield return At(17.6f);
            yield return Subtitles("一天夯一层，干透了再上一层",
                "One layer a day; the next only once it was dry.", 3.2f);

            // 1-4 夯杵：拿起来、翻过来
            var rammer = FindInspectable("Artifact_Rammer");
            if (rammer != null)
            {
                Vector3 rp = rammer.transform.position;
                Vector3 flat = new Vector3(rp.x, 0f, rp.z);
                Vector3 stand = flat + (new Vector3(0f, 0f, 15f) - flat).normalized * 1.75f;

                yield return At(21.0f);
                StartCoroutine(WalkTo(stand, 2.2f));
                StartCoroutine(LookAt(new Vector3(rp.x, rp.y + 0.55f, rp.z), 1.0f));

                yield return At(22.4f);
                TagNow("Inspect · 检视", 2.6f);
                yield return Subtitles("拿起来，翻过来看",
                    "Pick it up and turn it over.", 1.7f);

                yield return At(23.4f);
                rammer.SetInspectView(1.05f, -0.03f);
                yield return HandRaise(true);
                yield return At(23.7f);
                rammer.BeginInspect();
                yield return At(24.5f);
                for (int i = 0; i < 24; i++)
                {
                    rammer.RotateInspect(-5.5f, 0f);
                    yield return null;
                }

                yield return At(26.0f);
                yield return Subtitles("想看多久都行",
                    "You can hold it as long as you like.", 1.8f);

                yield return At(28.0f);
                rammer.EndInspect();
                yield return At(28.6f);
                yield return HandRaise(false);
            }

            // 1-5 擂茶钵：杵转两圈，茶糊浮上来
            yield return At(29.4f);
            StartCoroutine(WalkPath(new[]
            {
                new Vector3(-0.95f, 0f, 17.78f),
                new Vector3(0.95f, 0f, 17.78f),
                new Vector3(1.95f, 0f, 16.64f),
            }, 2.6f));

            yield return At(30.7f);
            StartCoroutine(LookAt(new Vector3(3.37f, 1.20f, 17.83f), 0.9f));

            yield return At(31.0f);
            TagNow("Turn · 摇转", 2.6f);
            yield return Subtitles("茶叶、花生、芝麻、薄荷，就着钵杵磨",
                "Tea leaves, peanuts, sesame and mint, ground against the bowl with that pestle.", 4.6f);

            var pestle = FindCrank("Pestle");
            if (pestle != null)
            {
                yield return At(31.8f);
                yield return HandRaise(true);
                for (int i = 0; i < 8; i++)
                {
                    pestle.TurnStep(38f);
                    yield return Wait(0.22f);
                }
            }

            yield return At(35.8f);
            TagNow("Lei cha · 擂茶", 2.6f);
            yield return Subtitles("冲上热水，就是擂茶",
                "Add hot water, and you have lei cha.", 2.6f);

            // 1-6 拉回来，转身去茶厅
            yield return At(38.8f);
            StartCoroutine(LookAt(new Vector3(0f, 1.00f, 15f), 1.3f));
            if (pestle != null)
            {
                yield return At(39.2f);
                yield return HandRaise(false);
            }

            yield return At(40.6f);
            yield return Subtitles("擂茶是谈事之前先端上来的",
                "It's served before anyone talks business.", 2.2f);

            yield return At(41.8f);
            StartCoroutine(TurnTo(0f, 0f, 1.0f));

            yield return At(44f - PadEnd);
        }

        // ---------- 02 · 茶厅（38 s） ----------

        IEnumerator Seg03TeaV2()
        {
            rig.position = new Vector3(1.95f, 0f, 16.64f);
            SetYawPitch(180f, 0f);

            // 2-1 走廊八幅纸本画
            yield return At(0.2f);
            StartCoroutine(WalkPath(new[]
            {
                new Vector3(0.85f, 0f, 19.20f),
                new Vector3(0.20f, 0f, 21.20f),
                new Vector3(0.40f, 0f, 22.20f),
            }, 4.4f));

            yield return At(0.5f);
            yield return Subtitles("走廊上这几幅纸本画，已经把故事说了一半",
                "Those paintings on the way in are already telling the story.", 3.0f);

            yield return At(3.6f);
            StartCoroutine(TurnTo(80f, 0f, 1.0f));

            yield return At(4.8f);
            StartCoroutine(TurnTo(0f, 0f, 0.9f));

            // 2-2 入茶厅定场：顶光、炭焙烟气
            yield return At(5.6f);
            StartCoroutine(WalkTo(new Vector3(0f, 0f, 26.4f), 2.6f));

            yield return At(6.0f);
            TagNow("Tea Hall · 茶厅", 3.0f);
            yield return Subtitles("一片茶叶还不是茶",
                "A tea leaf isn't tea yet.", 1.7f);

            yield return At(8.7f);
            StartCoroutine(LookAt(new Vector3(0f, 2.40f, 36.6f), 1.2f));
            yield return Subtitles("得先过火",
                "It has to go through fire first.", 2.1f);

            // 2-3 焙笼：摇一转，炭火亮起来
            yield return At(11.6f);
            StartCoroutine(WalkTo(new Vector3(-1.34f, 0f, 27.72f), 1.5f));
            StartCoroutine(LookAt(new Vector3(-2.58f, 1.15f, 28.96f), 1.0f));

            yield return At(12.5f);
            TagNow("Turn · 摇转", 2.4f);
            yield return Subtitles("摇一转焙笼，炭火就亮起来",
                "Turn the roaster and the coals brighten.", 2.2f);

            var roaster = FindCrank("Artifact_TeaRoaster");
            if (roaster != null)
            {
                yield return At(13.3f);
                yield return HandRaise(true);
                for (int i = 0; i < 6; i++)
                {
                    roaster.TurnStep(42f);
                    yield return Wait(0.20f);
                }

                yield return At(15.9f);
                yield return Subtitles("每隔几分钟，叶子就要翻一次",
                    "The leaves get turned every few minutes.", 2.4f);

                yield return At(18.4f);
                yield return HandRaise(false);
            }

            // 2-4 建盏：×1.8 看兔毫
            yield return At(18.6f);
            StartCoroutine(WalkPath(new[]
            {
                new Vector3(-0.60f, 0f, 29.80f),
                new Vector3(-0.60f, 0f, 31.90f),
                new Vector3(-1.34f, 0f, 32.76f),
            }, 3.0f));
            StartCoroutine(LookAt(new Vector3(-2.58f, 1.14f, 34.00f), 1.0f));

            yield return At(19.8f);
            TagNow("Jian tea bowl · 建盏", 2.8f);
            yield return Subtitles("这是建盏",
                "This is a Jian tea bowl.", 1.7f);

            var bowl = FindInspectable("Artifact_JianBowl");
            if (bowl != null)
            {
                yield return At(20.9f);
                bowl.SetInspectView(0.45f, -0.02f);
                yield return HandRaise(true);
                yield return At(21.2f);
                bowl.BeginInspect();
                yield return At(21.9f);
                for (int i = 0; i < 20; i++)
                {
                    bowl.RotateInspect(5.5f, 1.0f);
                    yield return null;
                }

                for (int i = 0; i < 14; i++)
                {
                    bowl.SetInspectScale(Mathf.Lerp(1f, 1.8f, (i + 1) / 14f));
                    yield return null;
                }

                yield return At(22.4f);
                yield return Subtitles("釉上这些纹路，叫兔毫",
                    "Those streaks in the glaze are hare's fur.", 2.4f);

                yield return At(24.2f);
                TagNow("×1.8", 2.4f);

                yield return At(25.9f);
                yield return Subtitles("窑里自己长出来的，谁也定不了款式",
                    "They form in the kiln, and nobody can order them.", 2.6f);

                yield return At(29.0f);
                bowl.EndInspect();
                yield return At(29.4f);
                yield return HandRaise(false);
            }

            // 2-5 盏沿高光 → 转身出厅
            yield return At(31.4f);
            StartCoroutine(LookAt(new Vector3(-2.58f, 1.30f, 34.0f), 1.0f));

            yield return At(31.6f);
            yield return Subtitles("大半靠火与水",
                "Most of it is fire and water.", 2.0f);

            yield return At(34.0f);
            StartCoroutine(TurnTo(0f, 0f, 1.0f));
            yield return Subtitles("剩下那一分，靠一双很稳的手",
                "The rest is a very steady hand.", 2.0f);

            yield return At(38f - PadEnd);
        }

        // ---------- 03 · 厝厅（34 s） ----------

        IEnumerator Seg04CourtV2()
        {
            rig.position = new Vector3(0f, 0f, 41.0f);
            SetYawPitch(0f, 0f);

            StartCoroutine(WalkTo(new Vector3(0f, 0f, 49.4f), 5.2f));

            yield return At(0.9f);
            TagNow("Minnan House Hall · 厝厅", 3.0f);

            yield return At(5.2f);
            yield return Subtitles("在闽南，房子不是买来的",
                "In Minnan, you didn't buy a house.", 2.2f);

            yield return At(8.4f);
            yield return Subtitles("是一辈子盖起来的",
                "You built it — a good one took a lifetime.", 2.6f);

            // 3-2 天井仰视
            yield return At(9.6f);
            StartCoroutine(LookAt(new Vector3(0f, 5.40f, 53.0f), 1.4f));

            yield return At(11.2f);
            StartCoroutine(TurnTo(0f, 0f, 1.0f));

            // 3-3 烟炙红砖：贴近横移
            yield return At(11.4f);
            StartCoroutine(WalkTo(new Vector3(2.47f, 0f, 50.15f), 1.6f));
            StartCoroutine(LookAt(new Vector3(3.744f, 1.16f, 48.68f), 1.2f));

            yield return At(11.6f);
            TagNow("Smoke-cured red brick · 烟炙红砖", 3.2f);
            yield return Subtitles("烟炙红砖：松柴烟气熏出两道深色，没有两块是一样的红",
                "Smoke-cured red brick. Two dark streaks from pine ash, and no two the same red.", 5.6f);

            // 3-4 燕尾脊：拿起来翻看
            yield return At(17.6f);
            StartCoroutine(WalkTo(new Vector3(-2.47f, 0f, 50.15f), 2.2f));
            StartCoroutine(LookAt(new Vector3(-3.744f, 1.32f, 48.68f), 1.0f));

            var ridge = FindInspectable("Artifact_SwallowRidge");
            if (ridge != null)
            {
                yield return At(18.6f);
                TagNow("Swallowtail ridge · 燕尾脊", 3.2f);
                yield return Subtitles("把脊头提起来，两端像燕子的尾巴",
                    "Lift the ridge. It splits at both ends like a swallow's tail.", 4.2f);

                yield return At(19.4f);
                ridge.SetInspectView(1.15f, -0.06f);
                yield return HandRaise(true);
                yield return At(19.7f);
                ridge.BeginInspect();
                yield return At(20.4f);
                for (int i = 0; i < 18; i++)
                {
                    ridge.RotateInspect(-5.0f, 1.2f);
                    yield return null;
                }

                yield return At(24.0f);
                yield return Subtitles("旧制是官宦人家才用的，泉州却一家一顶",
                    "Old custom kept it for officials; Quanzhou put one on every house.", 4.0f);

                yield return At(28.4f);
                ridge.EndInspect();
                yield return At(28.9f);
                yield return HandRaise(false);
            }

            // 3-5 屋檐剪影对天光，出厅
            yield return At(29.2f);
            StartCoroutine(LookAt(new Vector3(-3.744f, 2.60f, 48.68f), 1.1f));

            yield return At(29.4f);
            yield return Subtitles("尾巴翘得越高，话就说得越响",
                "The higher the tail, the louder the claim.", 2.2f);

            yield return At(30.6f);
            StartCoroutine(TurnTo(0f, 0f, 0.9f));
            StartCoroutine(WalkTo(new Vector3(0f, 0f, 52.4f), 2.8f));

            yield return At(34f - PadEnd);
        }

        // ---------- 04 · 海厅（48 s，波峰） ----------

        IEnumerator Seg05SeaV2()
        {
            rig.position = new Vector3(8.20f, 0f, 53.00f);
            SetYawPitch(90f, 0f);

            // 4-1 东廊 → 入海厅定场
            yield return At(0.2f);
            StartCoroutine(WalkTo(new Vector3(20.60f, 0f, 53.00f), 5.4f));

            yield return At(0.5f);
            yield return Subtitles("这是福建的另一半——住在水上的那一半",
                "This is the other half of Fujian — the part that lives on the water.", 3.8f);

            yield return At(6.0f);
            TagNow("Sea Hall · 海厅", 3.0f);

            // 4-2 沿船身横移：船首 → 船尾
            yield return At(6.2f);
            StartCoroutine(WalkPath(new[]
            {
                new Vector3(24.20f, 0f, 53.60f),
                new Vector3(27.30f, 0f, 54.40f),
                new Vector3(28.60f, 0f, 55.60f),
            }, 5.0f));
            StartCoroutine(LookAt(new Vector3(30f, 1.20f, 57.3f), 1.4f));

            yield return At(6.7f);
            yield return Subtitles("这是福船：尖底、水密隔舱，船头朝着海",
                "It's a Fujian sea-going junk: a sharp bottom, sealed holds, and the bow turned to the sea.", 5.2f);

            // 4-3 水密隔舱剖面 + 十二帆位
            yield return At(11.6f);
            StartCoroutine(LookAt(new Vector3(30.4f, 0.85f, 57.3f), 1.2f));

            yield return At(15.6f);
            TagNow("Watertight bulkheads · 水密隔舱", 3.2f);
            yield return Subtitles("舱与舱之间是封死的",
                "The holds are sealed off from each other.", 2.0f);

            yield return At(19.2f);
            TagNow("12 sails", 2.4f);
            yield return Subtitles("一两个舱漏水，其余照样是干的",
                "Stove in one or two, and the rest stay dry.", 2.9f);

            // 4-4 妈祖像
            yield return At(21.4f);
            StartCoroutine(WalkTo(new Vector3(31.65f, 0f, 50.60f), 3.2f));
            StartCoroutine(LookAt(new Vector3(33.6f, 1.40f, 50.6f), 1.6f));

            yield return At(24.7f);
            TagNow("Mazu · 妈祖", 3.0f);
            yield return Subtitles("船出海之前，人先来拜妈祖",
                "Before a boat leaves, people pray to Mazu.", 2.7f);

            yield return At(28.45f);
            yield return Subtitles("不少人还带一尊小的上船",
                "Many carry a small image aboard.", 2.0f);

            // 4-5 手轮：退潮 → 看水线 → 回涨
            yield return At(30.4f);
            StartCoroutine(WalkPath(new[]
            {
                new Vector3(31.30f, 0f, 52.20f),
                new Vector3(32.40f, 0f, 55.20f),
                new Vector3(33.35f, 0f, 57.55f),
            }, 4.4f));
            StartCoroutine(LookAt(new Vector3(33.55f, 1.40f, 59.6f), 1.2f));

            yield return At(31.6f);
            yield return Subtitles("转这个手轮，潮就退下去",
                "Turn that wheel and the tide goes out.", 2.1f);

            var wheel = FindCrank("Wheel");
            if (wheel != null)
            {
                yield return At(33.2f);
                yield return HandRaise(true);
                for (int i = 0; i < 10; i++)
                {
                    wheel.TurnStep(46f);
                    yield return Wait(0.18f);
                }

                yield return At(35.2f);
                yield return Subtitles("往回一转，水又升回来",
                    "Turn it back, and the water comes up again.", 2.5f);

                yield return At(36.8f);
                StartCoroutine(LookAt(new Vector3(30f, 0.60f, 54.0f), 1.4f));

                yield return At(39.4f);
                yield return Subtitles("看墙上那道水线",
                    "Watch the line on the wall.", 1.5f);

                yield return At(39.9f);
                StartCoroutine(LookAt(new Vector3(33.55f, 1.40f, 59.6f), 0.9f));

                yield return At(40.8f);
                for (int i = 0; i < 5; i++)
                {
                    wheel.TurnStep(-46f);
                    yield return Wait(0.22f);
                }

                yield return At(43.2f);
                yield return HandRaise(false);
            }

            // 4-6 缓拉全景，转身去尾厅
            yield return At(44.1f);
            StartCoroutine(LookAt(new Vector3(30f, 1.70f, 66f), 1.4f));
            yield return Subtitles("山给了家，海给了路",
                "The mountains gave a home. The sea gave a road.", 3.6f);

            yield return At(46.0f);
            StartCoroutine(TurnTo(180f, 0f, 1.4f));

            yield return At(48f - PadEnd);
        }

        // ---------- 05 · 尾厅（18 s） ----------

        IEnumerator Seg06FinaleV2()
        {
            rig.position = new Vector3(30f, 0f, 42.0f);
            SetYawPitch(180f, 0f);

            StartCoroutine(WalkTo(new Vector3(30f, 0f, 37.0f), 3.6f));

            yield return At(0.6f);
            TagNow("Finale Hall · 尾厅", 3.0f);

            yield return At(4.0f);
            StartCoroutine(LookAt(new Vector3(30f, 1.55f, 41f), 1.2f));

            // 5-2 结语墙：读墙上的原文
            yield return At(4.9f);
            yield return Subtitles("山不够吃，就下海 / 船走再远，也认这个门",
                "When the land runs short, go to sea. However far she sails, this door is home.", 5.8f);

            yield return At(6.4f);
            StartCoroutine(TurnTo(90f, 0f, 1.4f));

            // 5-3 横移到东墙回顾牌再折回，画面渐暗
            yield return At(11.4f);
            StartCoroutine(TurnTo(0f, 0f, 2.2f));
            yield return At(13.6f);
            StartCoroutine(TurnTo(90f, 0f, 2.0f));

            yield return At(15.6f);
            StartCoroutine(Fade(0f, 0.85f, 1.8f));

            yield return At(18f - PadEnd);
        }

        // ---------- 06 · 寄售店（28 s） ----------

        IEnumerator Seg07ShopV2()
        {
            rig.position = new Vector3(32.9f, 0f, 35.2f);
            SetYawPitch(90f, 0f);

            StartCoroutine(WalkTo(new Vector3(34.15f, 0f, 35.2f), 2.6f));

            yield return At(0.7f);
            TagNow("Shop · 寄售店", 3.0f);
            yield return Subtitles("看上的，可以带一件走",
                "Whatever you liked, you can take it home with you.", 2.7f);

            yield return At(4.6f);
            StartCoroutine(LookAt(new Vector3(36.05f, 1.05f, 35.2f), 0.9f));

            yield return At(5.8f);
            yield return Subtitles("拿一件，丢进篮子",
                "Pick one up, and drop it in the basket.", 2.2f);

            var basket = FindObjectOfType<ShoppingBasket>(true);
            var items = FindObjectsOfType<ShopItem>(true);

            // 260 + 120 + 18 = ¥398，和旁白里的数字对得上
            string[] picks = { "福船模型", "漆线雕小盘", "蓝衫书签" };
            float start = 6.4f;
            foreach (var name in picks)
            {
                var item = System.Array.Find(items, x => x.displayName == name);
                if (item == null)
                {
                    Debug.LogWarning($"[DemoFilm] 货架上没有 {name}");
                    continue;
                }

                yield return At(start);
                StartCoroutine(LookAt(item.transform.position + new Vector3(0f, 0.05f, 0f), 0.7f));
                yield return At(start + 0.5f);
                yield return HandRaise(true);
                yield return At(start + 0.9f);

                if (basket == null || !basket.CollectForDemo(item))
                {
                    Debug.LogWarning($"[DemoFilm] {name} 没能收进篮子");
                }

                yield return At(start + 1.9f);
                yield return HandRaise(false);
                start += 3.2f;
            }

            // 6-3 结算台：三件 ¥398，付款
            var counter = FindObjectOfType<CheckoutCounter>(true);

            // 结算面板必须落在画面正中：瞄「Basket · total」那行字的矩形中心。
            // 面板挂在一整面墙大小的 Canvas 上，Canvas 自己的中心是空的，
            // 照 Canvas 瞄会把真正有字的板顶到画面右边缘。
            Vector3 payTarget = new Vector3(36.0f, 1.72f, 30.70f);
            if (counter != null)
            {
                // 柜台正中立着一只漆盘，正好压在清单那行字上。把面板整体抬高 12 cm，
                // 让文字从盘子上沿露出来（面板本来就悬在柜台上方，抬高看不出破绽）。
                var panelCanvas = counter.GetComponentInChildren<Canvas>(true);
                if (panelCanvas != null)
                {
                    panelCanvas.transform.position += new Vector3(0f, 0.12f, 0f);
                }

                Vector3? hit = null;
                foreach (var label in counter.GetComponentsInChildren<Text>(true))
                {
                    string s = label.text ?? "";
                    if (!s.Contains("Basket") && !s.Contains("¥"))
                    {
                        continue;
                    }

                    var rt = label.transform as RectTransform;
                    if (rt == null)
                    {
                        continue;
                    }

                    var corners = new Vector3[4];
                    rt.GetWorldCorners(corners);
                    Vector3 c = (corners[0] + corners[1] + corners[2] + corners[3]) * 0.25f;
                    hit = c;
                    Debug.Log($"[DemoFilm] 结算面板字块 {s.Substring(0, Mathf.Min(18, s.Length))} @{c} → 瞄准 {hit.Value}");
                    break;
                }

                if (hit.HasValue)
                {
                    payTarget = hit.Value;
                }
            }

            yield return At(16.4f);

            // 走完再瞄：WalkTo 收尾那一帧会把 wantYaw 改回行进方向，
            // 边走边瞄会被覆盖掉，面板就被顶到画面右边。
            // 站位改成面板正前方 1.6 m，朝向直接对着面板所在的那条轴线。
            StartCoroutine(WalkThenLook(new[]
            {
                new Vector3(34.60f, 0f, 33.70f),
                new Vector3(36.00f, 0f, 32.80f),
            }, 2.2f, payTarget, 0.9f));

            yield return At(17.8f);
            yield return Subtitles("三件，三百九十八，付好了",
                "Three pieces, ¥398 — paid.", 3.6f);

            yield return At(18.4f);
            yield return HandRaise(true);

            yield return At(19.6f);
            if (counter != null)
            {
                counter.Checkout();
            }

            yield return At(20.4f);
            Debug.Log($"[DemoFilm] 结款镜头 pos={rig.position} yaw={curYaw:F1} want={wantYaw:F1} 瞄准={payTarget}");
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    Debug.Log($"[DemoFilm] 主相机 {cam.name} pos={cam.transform.position} euler={cam.transform.eulerAngles} fov={cam.fieldOfView}");
                    RaycastHit hitInfo;
                    if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hitInfo, 12f))
                    {
                        Debug.Log($"[DemoFilm] 画面中心命中 {hitInfo.collider.name} @{hitInfo.point}");
                    }
                }
            }

            yield return At(21.4f);
            TagNow("Paid ¥398", 3.0f);

            yield return At(25.0f);
            yield return HandRaise(false);

            yield return At(28f - PadEnd);
        }

        // ---------- 07 · 出馆（42 s） ----------

        IEnumerator Seg08ClosingV2()
        {
            rig.position = new Vector3(35.2f, 0f, 32.9f);
            SetYawPitch(180f, 0f);

            // 分段录制一段一个进程，收藏是静态类，不补种子手机里是空的
            SeedFavorites("Artifact_Rammer", "Artifact_JianBowl", "Artifact_SwallowRidge",
                "Artifact_MazuStatue", "Artifact_FishingNet");

            // 7-1 沿原路快步回门斗
            yield return At(0.2f);
            StartCoroutine(WalkPath(new[]
            {
                new Vector3(33.8f, 0f, 31.6f),
                new Vector3(30.4f, 0f, 30.0f),
                new Vector3(30.0f, 0f, 26.8f),
                new Vector3(30.45f, 0f, 23.7f),
            }, 4.2f));

            yield return At(0.6f);
            yield return Subtitles("现在，沿来路走回去",
                "Now let's walk back the way we came.", 2.2f);

            // 7-2 传送点回门厅
            yield return At(5.6f);
            StartCoroutine(LookAt(new Vector3(31.83f, 1.15f, 23.28f), 0.9f));

            yield return At(6.7f);
            yield return Subtitles("累了就走传送点，一步回门厅",
                "Tired? The teleport point here takes you back to the entrance.", 4.0f);

            yield return At(7.6f);
            yield return HandRaise(true);

            yield return At(8.2f);
            var tp = FindObjectOfType<TeleportHome>(true);
            if (tp != null)
            {
                tp.Teleport();
                yield return At(8.7f);
                SetYawPitch(0f, 0f);
            }

            yield return At(9.6f);
            yield return HandRaise(false);

            // 7-3 灯光总开关：一拉全暗，再开；切夜景
            yield return At(9.8f);
            StartCoroutine(TurnTo(-88f, 0f, 0.9f));
            StartCoroutine(WalkTo(new Vector3(-4.45f, 0f, -1.80f), 2.2f));
            StartCoroutine(LookAt(new Vector3(-5.84f, 1.35f, -1.80f), 0.9f));

            yield return At(12.6f);
            yield return Subtitles("一个开关，管着全馆的灯",
                "One switch runs every light in the building.", 2.2f);

            var ls = FindObjectOfType<LightSwitch>(true);
            if (ls != null)
            {
                yield return At(13.4f);
                ls.Set(false);
                yield return At(15.3f);
                ls.Set(true);
            }

            yield return At(16.4f);
            yield return Subtitles("还有夜景，想看过瘾了再走",
                "And there's a night mode, if you want to see it after dark.", 3.0f);

            var amb = FindObjectOfType<AmbienceSwitcher>(true);
            if (amb != null)
            {
                yield return At(16.6f);
                amb.Toggle();
            }

            // 7-4 手机：这一趟拿起的器物都在
            yield return At(19.0f);
            StartCoroutine(TurnTo(0f, 0f, 0.9f));
            StartCoroutine(WalkTo(new Vector3(-2.2f, 0f, 0.6f), 2.0f));
            StartCoroutine(LookAt(new Vector3(0f, 2.55f, 4.9f), 0.9f));

            yield return At(19.7f);
            StartCoroutine(HandRaise(true));
            var phone = FindActive<PhonePanel>();
            if (phone != null)
            {
                phone.Toggle();
                yield return At(21.0f);
                phone.Step(1);
                yield return At(22.4f);
                phone.Step(1);
            }

            yield return At(20.2f);
            yield return Subtitles("你拿起来过的，都还在手机里",
                "Everything you picked up is still sitting in your phone.", 2.7f);

            yield return At(24.4f);
            if (phone != null)
            {
                phone.Toggle();
            }
            yield return At(25.4f);
            yield return HandRaise(false);

            // 7-5 夜间门厅后拉，片名
            yield return At(26.4f);
            StartCoroutine(LookAt(new Vector3(0f, 2.62f, 4.9f), 1.6f));
            StartCoroutine(WalkTo(new Vector3(0f, 0f, -3.0f), 4.2f));

            yield return At(27.8f);
            yield return Subtitles("自己来走一趟",
                "Come and walk it yourself.", 1.5f);

            yield return At(30.2f);
            StartCoroutine(CardRoutine("SHANHAI BAMIN", "A Fujian Folk Museum in VR", 5.6f));

            // 7-6 片尾字卡叠在定格画面上
            yield return At(36.0f);
            StartCoroutine(CardRoutine("SHANHAI BAMIN",
                "Jie Shihan · Li Chuang · Huang Zhengqi · Liu Zuyao\n" +
                "github.com/Jie-123sh/Fujian-Folk-Museum\n" +
                "Unity 2022.3 · Meta Quest", 6.0f));

            yield return At(42f - PadEnd);
        }
    }
}

