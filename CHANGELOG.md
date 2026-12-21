# 更新日志

本文件记录 2026-12-13 这一轮对展厅的补充：玻璃展柜、展品资料、灯光系统、以及三套运行时界面。
每条都对应一次 git 提交，按提交顺序排列。

---

## 2026-12-21　收藏手机 / 俯视地图补头显面键

已知待办里的「手柄映射」只剩 P / M：`PhonePanel` 和 `MapPanel` 此前只认键盘，
头显里既打不开也翻不了收藏页（方向键、滚轮、鼠标在头显里都没有）。

- 新增 `Assets/_Project/Scripts/UI/ControllerPanelInput.cs`：走 `UnityEngine.XR.InputDevices`
  的通用 usage（和 `GazePromptController` 同一套做法，不依赖工程里不存在的 Input Action Asset）。
  按键避让已占用的扳机（检视/收藏）、左摇杆按下（收藏）、摇杆轴（移动/转向），只用面键：
  - 左手 X：开合收藏手机
  - 左手 Y / 右手 B：上一件 / 下一件收藏
  - 右手 A：开合俯视地图
- `PhonePanel.cs`：Update 里接上手柄开合与翻页；头显里页脚提示换成 `X 收起`、`B / Y 翻页`，
  空收藏提示里的 `[G]` / `[F]` 换成 `[左摇杆按]` / `[扳机]`。桌面键盘 P / 方向键不变。
- `MapPanel.cs`：Update 里接上右手 A 开合；头显里底部提示换成 `按 A 收起`。桌面 M 键不变。
- `SceneAudit.cs`：新增判据——手机/地图面板的 `useControllerButtons` 被关掉时报错
  （场景里 4 处面板：桌面相机与 XR 相机各一套）。
- 自检输出：`手机/地图面板 4 处 / VR 面键 X 手机 · Y/B 翻页 · A 地图 已开`。
- 最终检查修复：面键改为边沿触发，手机/地图组件各自保存上一帧状态；按住 X/A 不再每帧开合，
  按住 Y/B 不再每帧翻页。
- `TideSelfTest`：退尽水位在复位前捕获，日志不再把退尽误打印成 `-0.15`。
- 检查记录见 `CHECK_LOG_2026-12-21.md`（中文）与 `CHECK_LOG_2026-12-21_EN.md`（英文）。

---

## 2026-12-15（提交前）　交付目录重整 + 24 GB 截帧序列清理

`05_Final_Project` 原来 30 GB，其中 24.4 GB 是录制留下的 PNG 帧序列（三版共约 2.5 万张、
1920×1080 每帧约 1 MB）。三版 mp4 都已验收，帧只是编码中间件，已全部删除：清理后整个
`05_Final_Project` 为 5.1 GB。逐段帧数（= 时长凭据）记在 `_logs/2026-12-15/frame_manifest.txt`，
提交包里对应的是 `03_Submission/05_视频/分段清单.md`。

删除前先确认过：`Builds/` 已在 `.gitignore` 里、`git ls-files Builds` 为 0 条，删帧不影响仓库。

### 交付目录从 6 个散目录合并成 7 个编号目录

原来 `build/` `deck/` `package/` `to_submit/` `screenshots/` `video*/` 各存一份，其中
`to_submit/` 里的 Report.pdf、RunInstructions.pdf 与 `build/` 下的逐字节相同（md5 核对过），
`build/山海八闽民俗馆_演示`（7 页）也已被 11 页新版取代。现在按用途编号：

```
03_Submission/
├─ 01_报告/ 02_运行说明/ 03_演示材料/ 04_构建/
├─ 05_视频/{双语字幕_bilingual, 全英文_english, 无字幕_nosub}
├─ 06_截图/（100 张，按厅分 8 组）
├─ 07_源码/
└─ _旧版本（可删）/（重复的 PDF 与 7 页旧 deck，未删，待确认）
```

`tools/film_encode.sh` 的默认输出随之改到 `05_视频/双语字幕_bilingual`，`--src en|none`
直接映射到对应目录；工程根目录 27 个散落 `.log` 收进 `_logs/2026-12-15/`。

---

## 2026-12-15（凌晨 2 点）　三版片子：双语字幕 / 全英文 / 无字幕

交付要三份：带中英双语字幕的一份、**连场内文字也全英文**的一份、以及纯画面不带字幕的一份。
三份来自同一份 exe，靠两条启动参数切换：

```
Museum.exe -autofilm:<段名> -lang:en -sub:bi     # 双语字幕（视频里的文字随 -lang 走）
Museum.exe -autofilm:<段名> -lang:en -sub:en     # 全英文
Museum.exe -autofilm:<段名> -lang:en -sub:none   # 无字幕（连字幕层都不建）
```

帧目录由 `-out:<tag>` 分开（`film/` / `film_en/` / `film_none/`），
`tools/film_encode.sh --src en --out video_en` 各出一套，互不覆盖。

| 目录（提交包整理后的路径） | 字幕 | 场内文字 | 时长 |
|---|---|---|---|
| `03_Submission/05_视频/双语字幕_bilingual` | 中英双语 | 中文（旧版） | 4:57 |
| `03_Submission/05_视频/全英文_english` | 英文 | 英文 | 4:57 |
| `03_Submission/05_视频/无字幕_nosub` | 无 | 英文 | 4:43 |

### 场内文字为什么原来切不到英文

`LanguageDirector` 与 `LocalizedLabel` 这套双语壳早就有了，但只覆盖墙上那些牌（馆名匾、
章节牌、导览图、语言牌）。**演示片里出现最多的两类字根本没接进去**：

1. **展台铭牌**：`PlateLabel` 写死了 `info.displayName` 与 `info.BuildShortLine()`。
   英文名其实一直在 `InspectableInfo` 里（`displayNameEn / periodEn / regionEn`），
   只是铭牌没去读。改成按 `TitleFor(mode)` / `ShortLineFor(mode)` 取，并订阅 `LanguageDirector.Changed`；
   英文行字号按 0.9 收，否则同字号顶出 0.38 m 的牌边。
2. **文创店的店招、柜签、五块价签**：`ShopBuilder.MakeSign` 直接往 `Text` 里塞中文。
   加了带英文的重载，英文挂 `LocalizedLabel`。

### 踩到的坑：双语壳挂错物体，白改一场

`LocalizedLabel` 带 `[RequireComponent(typeof(Text))]`。第一版把它加到**画布**上，
Unity 顺手在画布上建了个空 `Text`，组件去改那个空 Text，屏幕上真正显示字的 `Label`
一个字都没变——录出来店招还是「山海文创」。改挂到 `Label` 自己身上才对。

### 结算台、手机、交互提示

- `CheckoutCounter`：「篮子 3 件 · 合计 ¥398 / 结账 ¥398」按语言态出
  「Basket: 3 · total ¥398 / Paid ¥398」，清单里用商品英文名。
- `PhonePanel`：标题「我的收藏」、空态提示、页脚按 P 收起，英文态各有一条。
- `GazeInteractable` 加 `promptEn`，五处构建点（铭牌、出馆、灯光、结账、绞盘）补英文；
  `GazePromptController` 优先取英文，没写就退回中文，不出半句英文。
- `ShopItem` 加 `displayNameEn`；`ShopBuilder` 五件商品各配英文名。

### 故意保留中文的三处

- **侨批信的正文**（「母亲大人膝下：」「附银四元，祈查收。」）——展品本体的字，
  真博物馆也不会把一封信翻成英文贴在信纸上；
- **印章上的壹贰叁肆**——纹样的一部分，不是标签；
- **门厅语言牌**（「中 文 CHINESE / 双 语 BOTH」）——它本来就是三种语言态的入口。

`Assets/Editor/TextAudit.cs`（菜单「Shanhai Bamin/工具/英文态中文残留盘点」）跑一遍，
英文态下剩余的 82 处中文全部落在上面三类里，没有漏网的展签或面板。

---

## 2026-12-15（凌晨）　VR 实况演示片：八段分镜录制，总片 4:57

交付要求是「3–5 分钟的完整演示视频，覆盖全部功能」。做法不是开着 OBS 在机器上跑一遍，
而是把分镜写成脚本、由 `DemoFilm` 在引擎内逐帧出图（`-autofilm:<段名>`），
再用 `tools/film_encode.sh` 合成 mp4。理由写在 `DemoFilm` 的类注释里：
抓 D3D 窗口容易得到黑屏，实时抓也不受控——机器卡一下，视频里那段就成了加速播放，
「水位退尽要 3 秒」这种节奏根本保证不了。

产物在 `05_Final_Project/03_Submission/video/`：八段 mp4 + `ShanhaiBamin_walkthrough_full.mp4`
（1920×1080 / 30 fps / h264 / **无音轨**，合计 4 分 57 秒）。

| 段 | 内容 | 时长 |
|---|---|---|
| 01_entrance | 馆名匾、导览图与展点卡、语言三态、俯视地图、手机 | 46.7 s |
| 02_mountain | 土楼、检视客家蓝衫、擂茶钵 | 43.2 s |
| 03_tea | 走廊挂画、茶厅顶光、摇焙茶、检视建盏 | 38.9 s |
| 04_court | 天井、燕尾脊、红砖 | 32.9 s |
| 05_sea | 福船、妈祖、转手轮改水位 | 45.2 s |
| 06_finale | 回顾墙、结束语 | 18.9 s |
| 07_shop | 挑三件、篮子计数、结算 | 31.5 s |
| 08_closing | 门斗传送、灯光总开关、日夜、手机收藏 | 39.5 s |

录完第一轮才发现的问题，比片子本身更值得记：

### 篮子件数与合计一直是 0

演示走的是 `ShopItem.PlaceInBasket`——它只把物体挪到篮子里、把 `Collected` 置 true，
**并不往 `items` 里加**；而 `ScanNow` 又会跳过已 `Collected` 的件。于是商品看着在篮子里，
面板写着「篮子 0 件 · 合计 ¥0」，结算按下去是空的。

真正的收取路径是 `ShoppingBasket.Collect`（登记清单 + 排格子 + 广播 `Changed`）。
加了 `CollectForDemo(item)` 走同一条路，不另写一份——否则演示出来的件数与玩家真放进去时不一致，
这个演示就白演了。

### 检视时大件贴在脸上

检视的观察距离原来是给手里小件调的 0.35 m，蓝衫、燕尾脊这类大件直接把整个画面糊住。
`Inspectable.SetInspectView(distance, height)` 改成按器物尺寸逐个设定（0.45–1.15 m），
分镜里三处检视分别用 0.95 / 0.45 / 1.15。

### 柜签和店招悬在半空

文创店的「文创 · 可拿起放入篮子」原挂在 (35.3, 1.72)，离货架面板 0.75 m，
2.4×0.34 m 的板站在架前正好横在视线上，把五件商品全挡在后面。店招同样飘在厅心。
两块都贴回货架本体：柜签 (36.02, 1.84) 收到 1.9×0.22，店招落到檐口上沿 2.24。

### 演示手柄像贴在地上的黑块，射线指哪都不断

手柄实体整体缩到 0.7；射线原来在抬手时朝前打一条固定 2.2 m 的线，看着是一根斜着甩出去的光棍。
改成每帧从眼睛正前方射线检测，指到器物就停在器物上（起点前移 0.25 m，
否则射线从玩家 `CharacterController` 内部起射，拿不到命中点）。

### 手机收藏在收尾段是空的，且 VR 里翻不动页

三个问题叠在一起：

1. `Favorites` 是静态类，分段录制一段一个进程，前面点过的收藏带不过来 →
   收尾段用 `SeedFavorites(...)` 补上片子里真看过的那五件；
2. 场景里躺着两套 rig（桌面 `PlayerPreview` 与头显 XR Origin），各挂一份手机，
   `FindObjectOfType(..., true)` 可能先拿到未激活那套——它 `Awake` 从没跑过，界面没建出来，
   一 `Toggle` 就 NRE。新增 `DemoFilm.FindActive<T>()` 只认激活层级，`PhonePanel.Toggle` 另加兜底；
3. 翻页原先只有滚轮和鼠标点击两条路，头显里两样都没有。新增 `PhonePanel.Step(±1)` 与左右方向键。

### 分镜抛异常会静默录到天荒地老

`PhonePanel.Toggle` 那次 NRE 之后，08 段一口气录了 12000 多帧（6 分多钟）废片才被人发现——
协程里抛异常是静默中断，外层 `Run` 等不到 `scriptDone`，就一直录。

录制器加两道闸：分镜包一层 try（异常当场打出来并收尾）、单段 4 分钟上限。
这一轮之后，坏掉的分镜只会浪费一段，不会拖垮整批。

### 合成脚本把 mp4 写错了目录

`film_encode.sh` 里 `OUT=${ROOT}/../03_Submission/video` 少了一级，八段写进
`02_Workspace/03_Submission/`，总片那步直接读不到文件。改成 `../../`；
另外 ffmpeg 是原生 Windows 程序，喂 `/f/...` 这种 MSYS 路径会被当成 `C:/f/...`，
清单里的绝对路径统一用 `cygpath -m` 转成 `F:/...`。

### 时长压回 5 分钟以内

第一版总片 5:06，超了「3–5 分钟」上限 6 秒。收尾段从 48.2 s 收到 39.5 s
（走路 5.6→4.4 s、各段停留各减 0.2–0.6 s，内容不减），总片 4:57。

---

## 2026-12-15（凌晨）　走廊 8 幅画芯换成生成式纸本画

走廊两壁的八幅挂展一直是 `ArtPlate.shader` 按 `_Pattern` 现场算的：门神是圆脸加两条横杠，
世系图是五个红方块加一根竖线。远看是色块，凑近是几何体——在这座馆里，
它们是唯一一批"没有照片感"的展项。

### 八幅全部换成 ImageGen 生成的纸本画

落在 `Assets/_Project/Art/Textures/Generated/CorrArt_*.jpg`（各 1024×1466，合计 4.0 MB），
由 `M_Art01–08` 新增的 `_PlateTex` 通道接管。程序化那套没有删，留作找不到图时的兜底。

八条统一后缀是整批风格能对齐的原因：纸本/绢本淡彩、矿物色只用赭石朱砂墨与淡青、
正面平视整幅铺满、**无画框无投影**（框和射灯是场景里的实物，图里再画一个就重了）、
**无可读文字与签名**（AI 写中文必错）、无水印。

三个 prompt 的坑值得记：

- **侨批**第一版生成了带 `REPUBLIC OF CHINA` 的邮票和手写英文，是几封信的拼贴，读成"档案照片"
  而不是一件展品。重做：单页竖格信笺、行书笔迹、明禁 `no Latin letters / no postage stamps`。
- **族谱、侨批、工序图注**的真实内容全是文字，而 AI 写不了中文。做法是把字画成
  **不可辨的笔迹**，信息交给展签与信息卡——真实博物馆里这类图版也是"远处看形制，近处读说明"。
- **焙火工序图**原计划"十一道工序画成一卷"，竖幅放不下横卷，改成**立轴分三段**：
  上段炭炉焙笼、中段三只大焙笼翻茶、下段桌上拣茶。

生成器在右下角加了一行工具水印，统一裁掉底部 70 px——不裁就是把自己的工具标记挂进展厅。
成品 1024×1466，画芯板随之从 0.84×1.08 改为 0.78×1.117（比例 0.698 = 1024:1466），
贴图零裁切零拉伸；背板 0.98×1.32 四周露出一圈深木底，正好当装裱。

### 新增 ArtLab 画芯试作台

`Assets/Editor/ArtLab.cs`，8 幅一字排开逐幅正视出图，820×1174，一轮约 40 秒。

**它抓到了一个真问题**：第一次出图八幅全是倒的——门神倒立、航线图罗盘从左上游到右下。
差点就去改着色器。实际是试作台自己看错了面：画芯没转向时相机对着 Cube 的 **-z 面**，
而 Unity 内置 Cube 的 -z 面 UV 恰好是旋转 180° 的；走廊里用的是 **+z 面**。
给画芯加 `Quaternion.Euler(0,180,0)` 照抄走廊朝向后，八幅全部正常——
**画本来就是对的，错的是验收工具**。这条写进了 ArtLab 的注释。

### 顺带收掉上一轮留的两件事

- **入馆导览卡 2.06 m**：全馆 33 张双语卡里最高的一张，站 1.6 m 眼高看要仰头。
  查下来它的第二段「展台上的器物可走近细看；带摇柄的，抓住转一转」与西墙导览图正文
  最后一行**是同一句话**，重复了一遍。删掉重复段即可，不必降字号。
  现在全馆最高 1.73 m（沿墙通柜·闽南日用器），超 2.0 m 的 0 张。
  文案源三处同步：`01_Docs/卡片文案_双语稿_v1.md`、`Assets/Editor/Data/exhibit_copy.json`、
  `Z0_00_Welcome.asset`。
- **馆名匾字号**：12/14 在 GUI 里把 13 处文字从 430 批改成 300，其中 12 块墙图版的编号底纹
  确实该降（430 会顶出板外），馆名匾是被连带误伤的——降完字只占 1.95 m，
  上下各留一大片黑，八米外像块告示牌。按 0.93 mm/号 换算，430 号字高 0.40 m、
  占 title 区（0.50 m）八成，正是匾额该有的比例，改回 430。
  同时副题 88→100 并提亮到 `#D8C79F`（88 号只有 8 cm 高，截图里几乎糊掉）。

### 合规

《GenAI usage policy》第 4 条禁止的是 `Presenting AI-generated text, figures, or codes
as your own original work`——把 AI 图当成原创且不声明。八幅画芯的工具、用途、画面要求
已全部登记进 `SOURCES.md`「走廊挂展画芯 8 幅」一节，`GENERATION.md` 第四节记录了实际 prompt
与原表的差异，报告 GenAI 声明段同步写明。

### 验收

`SceneBuilder` + `SceneAudit` 通过（展台 20 / 器物 19 / 可抓取 19 / 摇转 3 / 铭牌宿主 1 /
主角大件 2，有问题器物 0），`CardPreview` 双语卡体检 33 张最高 1.73 m，
`HallPreview` 83 张重渲，`ArtLab` 8 张画芯逐幅核过方向。

## 2026-12-15（凌晨）　土楼剖面：墙面与瓦面换成吃 UV 的程序化材质

上一版把形体做对了（高径比 0.47、收分墙、白灰窗套、白灰门楼、三层回廊、径向瓦垄），
但站在厅里看，"夯土墙"是黄油色的毛毡、"青瓦顶"是一块压型钢板。前几轮一直在
换固有色、换贴图、加正弦起伏、删重建 `.mat`，都没有治住——**根因在投影方式**：

`ShanhaiBamin/Textured` 走世界空间三平面投影，对缩放过的方块是对的，对回转面是错的。

- 竖直圆墙：三平面按 `|n.x|` / `|n.z|` 谁大挑投影面，绕一圈换四次轴，接缝处噪声相位跳变；
  更糟的是贴图被平面投影，斜侧光下设色被拉成平涂，颗粒全糊。
- 锥形瓦顶：三平面取 `(x,z)`，径向的瓦垄被摊成一排平行于世界 X 的直线，绕一圈就是铁皮。

回转面本来就有天然柱面 UV（`Arc()` 里 `u` = 绕角、`v` = 截面），只是从来没有用上。

### 新增 `Assets/_Project/Art/Shader/TulouSkin.shader`
直接吃网格 UV，两个图案：

- **图案 0 夯土墙**：夯层按 `v` 分 57 层（实物每版 34 cm，1:24 → 1.9 cm），层缝一道暗线、
  缝下一条夯头拍出的亮棱；层坐标先按噪声推歪，等距横线才不像层压板；叠三层噪声
  （淋雨返碱的大块 / 斑驳中频 / 砂土细粒）+ 竖向模板缝 26 道 + 雨痕 + 墙脚返潮带。
- **图案 1 青瓦顶**：瓦垄按 `u` 分 1005 垄（小青瓦 18 cm / 24），瓦排按 `v` 分 63 排
  （每排 22 cm），垄沟压暗、垄背提亮，瓦排接缝正圆加一点噪声起伏（等距正圆是车出来的，
  不是瓦），成片色差沿墙连片变而不是逐垄随机。
- **抗锯齿按 `fwidth` 算**：亚像素的垄沟淡回平均值，近看是瓦、远看是青灰的一片，
  中距离不会出摩尔纹（VR 里细节闪最晃眼）。

### 剖切端面的 UV 重做（`AddCap`）
端面原来一律写 `(0,0)`，剖面上是一块死色。现在给成（绕角 + 一点径向偏移，
截面内相对高度），夯层图案横着穿过墙体厚度——观众正是从这道端面读出
"墙下 9.5 cm、上 5.5 cm"和"一版一版夯上来的"。

### 顺带的修正
- 祖堂：门 0.130 × 0.200 摆在 -0.142，既悬在廊子里又折合 3.1 × 4.8 m 的洞，远看像谷仓门；
  改 0.062 × 0.107 贴到正立面；廊柱直径 0.030（折合 72 cm 大树）收到 0.012；香案归位到台基上；
  正立面补两樘小窗，"一明两暗"才读得出来
- 石脚外圈 1.66 → 1.62，卵石压暗到 `#8E8878`、tiling 9，不再是一张浅灰大盘子
- 檐下墙 `#6A6150` → `#463F33`，不再是一条发亮的灰带
- 木纹 tiling 1.4 → 2.6，回廊楼板与隔扇不再是一片平涂的棕色
- 门楼小披檐与祖堂四坡顶单独给 `M_TulouTileSmall`（`_Channel 40` / `_Course 16`）：
  0.4 m 见方的小屋面铺一圈 1005 垄只是亚像素的雾

### TulouLab（单件试作台，`Assets/Editor/TulouLab.cs`）
整场景 `SceneBuilder` 一次二十分钟，调质感等不起。这里只建土楼一件、中性布光、
8 个机位出 1100×700，一轮 40 秒。这一轮把阴影改成硬阴影并把 `shadowDistance` 收到 8 m：
平行光掠着圆柱面照，檐口影子的边界在墙上摊成几十像素宽，Soft 那四个抖动采样
会把这条带子抖成一片噪点，看着像墙上裂了缝——那是采样不够，不是墙面图案的问题。

---

## 2026-12-14（夜）　门厅背景底噪替换为 amb_intro（程序合成）

门厅原先与厝厅共用 `amb_crowd.ogg`（人群喧哗采样），进馆第一声就是一片喊话声，压过开馆磬；改为 `amb_intro.ogg`：24 s 无缝循环的暖色长音铺底（D 大调，73.42 Hz 起，双正弦轻微失谐 + 慢 LFO）叠低电平空气噪声，峰值 0.30、均值 −20.5 dB。

- 新增 `Tools/gen_intro_ambience.py`（numpy + ffmpeg，48 kHz 单声道 Vorbis）；`amb_crowd.ogg` 留给厝厅人声
- `SceneBuilder.BuildRoomAmbience` 门厅 clip 映射 `amb_crowd` → `amb_intro`
- `AssetCheck.cs` 音频清单加入 `amb_intro`
- `SOURCES.md` 登记自建，并更正环境声空间化说明为全 3D
- `Main.unity`：仅改门厅 `Ambience` 的 `m_audioClip` 引用

---

## 2026-12-14（深夜）　C1 无缝贴图 5 种

`Tools/gen_seamless_textures.py` 生成 5 张 1024×1024 PNG 到
`Assets/_Project/Art/Textures/Generated/`：

| 文件 | 用途 |
|---|---|
| `Seamless_Plaster.png` | 白灰墙 |
| `Seamless_FloorTile.png` | 青灰方砖地 |
| `Seamless_WoodPlank.png` | 穿斗木构 / 望板 |
| `Seamless_RammedEarth.png` | 夯土墙 |
| `Seamless_RedBrick.png` | 闽南红砖墙裙 |

- `ResourceImportRules.cs` 按 `Seamless_` 前缀设 Repeat + mipmap + 4×各向异性；天空远景图规则不变
- `AssetCheck.cs` 增加五张贴图的存在性、尺寸、Wrap、Mipmap 检查
- `SOURCES.md` 登记为自建；`Surface.shader` 仍保留世界坐标程序化方案，不强行接线

---

## 2026-12-14（深夜）　器物级音效补齐 15 段（D2）

### 新增音效（程序合成，自建）
`Tools/gen_artifact_audio.py` 一次生成 10 段 48 kHz 单声道 Ogg Vorbis，6 s 循环：

| 文件 | 器物 | 声音 |
|---|---|---|
| `z2_roaster.ogg` | 茶厅 焙茶笼 | 炭火细声 + 竹篾受热吱呀 |
| `z2_sieve.ogg` | 茶厅 茶筛 | 5 Hz 往复筛声 + 竹圈轻磕 |
| `z2_bowl.ogg` | 茶厅 建盏 | 指节轻敲盏沿的非谐釉响 |
| `z2_pan.ogg` | 茶厅 炒茶锅 | 铁锅低嗡 + 茶叶细爆 |
| `z2_basket.ogg` | 茶厅 竹焙篓 | 竹篾挤压吱呀 + 透风细声 |
| `z3_ridge.ogg` | 厝厅 燕尾脊 | 风擦脊尾 + 剪瓷片轻碰 |
| `z3_brick.ogg` | 厝厅 烟炙红砖 | 两块砖相碰的闷响 |
| `z3_stone.ogg` | 厝厅 天井石 | 檐口滴水与石板回声 |
| `z4_net.ogg` | 海厅 手抄网 | 远处浪头 + 麻线受绷 |
| `z4_head.ogg` | 海厅 蟳埔女头饰 | 银簪贝壳的细碎叮当 |

### 接线
- 茶厅 5 件在 `HallArtifacts.TeaModels.cs` 的 `Finish*` 收尾挂 `AddProximityAudio`
- 厝厅 3 件 + 海厅 2 件在 `HallArtifacts.Far.cs` 对应构建器收尾挂 `AddProximityAudio`
- `AssetCheck.cs` 音频清单 12 → 22 项（6 底噪 + 入馆序 + 15 器物）

---

## 2026-12-14（晚）　加三组贴图 + 全套法线映射

### 新增贴图（Poly Haven CC0）
| 贴图 | 用在哪 | 材质 |
|---|---|---|
| `brick_4` | 厝厅烟炙红砖 + 燕尾脊砖体 | `M_TexBrick` |
| `denim_fabric_03` | 山厅客家蓝衫 | `M_TexDenim` |
| `velour_velvet` | 海厅妈祖像红袍 | `M_TexRobe` |

### 法线贴图
- 七种材质全部配 1K `nor_gl` 法线贴图，`_BumpScale` 0.5–0.8
- `Textured.shader` 的 Input 加了 `INTERNAL_DATA`（写了 `o.Normal` 之后 Unity 的硬性要求），
  世界法线改走 `WorldNormalVector` 取；不改会整片粉红

### 踩的坑
- `denim_fabric` 中间有一条拉链（牛仔裤门襟），贴在蓝衫上像夹克，换成 `denim_fabric_03` 才干净

### 关于免费模型（试过，没接入）
- Poly Pizza 的搜索结果页抓不到有效模型 id
- Sketchfab API 搜 `stone lion` CC0 只有 6 个，全是欧洲石狮（Löwe / Lion sculpture），不是闽南石狮；`mazu` 搜出来是 Mazus 植物
- Sketchfab 下载要 OAuth 授权，且风格不符；结论是维持 Primitive 自拼，或走 README 的 Sculta / WorkBuddy 生成通道

---

## 2026-12-14（傍晚）　四张 Poly Haven CC0 贴图接入

| 贴图 | 用在哪 | 材质 |
|---|---|---|
| `brown_mud_02_diff_1k.jpg` | 山厅土楼剖面 48 段环墙 | `M_TexEarth` |
| `wood_planks_diff_1k.jpg` | 海厅福船船壳 / 船台 / 艉楼 | `M_TexHull` |
| `granite_tile_04_diff_1k.jpg` | 厝厅石狮与石座 | `M_TexStone` |
| `clay_roof_tiles_02_diff_1k.jpg` | 厝厅燕尾脊屋面红瓦 | `M_TexTile` |

- 贴图落在 `Assets/_Project/Art/Downloaded/PolyHaven/`，1K JPG，CC0，已在 `SOURCES.md` 登记
- 新写 `ShanhaiBamin/Textured` shader：世界空间三平面投影，和 `Gallery` 共用 `_AmbientTint` / `_GlobalWetness` / `_Highlight`
- 数值：`_TextureStrength = 0.85`，`_Color` 取器物基调色；`_Tiling` 初版设大了（船板 2.6 → 每块 3.8 cm），远看被 mipmap 平均成平色，改到 0.5（每块 20 cm）后才看得出

---

## 2026-12-14（下午）　土楼剖面与福船两件主角大件细化

### 土楼剖面（Z1_06，山厅圆心）
- 每层 8 道径向房间隔墙（三层共 24 道；顶层矮 0.20 m，避免从瓦顶扎出）
- 内环回廊墙 24 段，留一个门洞
- 两部楼梯（各 6 级）
- 檐口压边 36 段连续成环
- 圆心祖堂加双柱与香案
- 删掉了第一版"径向瓦垄 + 小瓦当"（实机看像屋顶撒杂物，且伸出瓦盘）

### 福船（Z4_16，海厅船台）
- 保留原有船体 / 桅帆 / 艉楼 / 舵的轮廓
- 补细节：舷墙栏杆柱 14 根、甲板与舱口、五个隔舱顶梁、帆的 5 道竹撑条、
  前支索与两根侧支索、锚（杆 + 横杆 + 锚爪）、艉楼灯笼（自发光）、
  船头两侧的龙目（白圈黑瞳）
- 新增 `HeroPreview`：福船 / 土楼各三角度特写

---

## 2026-12-14　石狮 / 妈祖像 / 蟳埔女头饰 三件重做

三件都是"人/兽"类展品，原版是几个 Primitive 拼的示意件，读不出形制。

### 石狮（Z3_13，厝厅）7 件 → 60+ 件
- 须弥座三段（下枋 / 束腰 / 上枋）
- 蹲姿：臀球 + 胸球 + 后腿蹲下 + 前腿直立 + 爪趾
- 头部：头球、吻部、张口（深色口腔）、獠牙与门牙、鼻、双眼、眉、双耳
- 鬃毛三圈 21 颗卷螺（大小交替，只做后脑与两侧，正面留给脸）
- 颈铃与铃珠、三段尾巴、绣球与交叉绶带

### 妈祖像（Z4_18，海厅）11 件 → 70+ 件
- 八瓣莲座 + 座台
- 红衣：裙摆五层递减、八片褶裥、腰带与结
- 上身：胸、肩、双臂下垂前收、双手捧笏、宽袖口
- 凤冠：平顶冠身 + 前檐 + 两侧冠翅 + 十二旒（前后各三串、每串四颗珠）
- 披帛两条、鬓发与脑后发髻

### 蟳埔女头饰（Z4_19，海厅）20 件 → 80+ 件
- 新增木座 + 颈托 + 头模（原来是一堆花悬在空中，看不出是什么）
- 螺旋髻四层、髻顶收头
- 花环四圈共 50 朵：半径与高度错开、花径递减，粉 / 白 / 黄交错，每三朵一颗金蕊
- 垂花六串、象牙簪与簪头、银梳与梳齿

### 共性修正
- 三件都转 180°：厝厅 / 海厅展台转 220° 贴墙摆，器物原本正面朝墙，观众看到的是背面。
- 新增 `ArtifactPreview`（按厅心方向 1.55 m 拍单件特写）与人物类材质（红衣 / 肤色 / 银 / 三种花色）。

---

## 2026-12-14　燕尾脊重做（更精细的模型 + 大玻璃展柜）

### 改动
| 文件 | 变化 |
|---|---|
| `Assets/Editor/HallArtifacts.Far.cs` | `BuildSwallowRidge` 整体重写：从 5 块 Cube 的示意件，改成按闽南"鼎盖脊"实构拼的 90+ 部件 |
| `Assets/Editor/SceneBuilder.cs` | `FitGlassCases` 改为在展台本地空间量定向包围盒；"过大件"分界线 1.6 m → 2.0 m；柜内补光范围收到 0.5 m |
| `Assets/Editor/RidgePreview.cs` | 新增：给燕尾脊拍正面 / 侧面 / 近景三张特写 |
| `Assets/_Project/Materials/M_ArtTileRed.mat` 等 | 新增红板瓦、青花蓝、釉绿三种剪瓷用材质 |

### 模型做了什么
- **工字断面正脊**：下枋 / 束腰（脊堵）/ 上枋三层叠砌，脊顶压白灰条
- **脊堵剪瓷雕**（剪黏）：中央风狮爷（身、头、双耳、尾），两侧错落卷草，青花蓝与釉金交替，下压白灰线脚
- **燕尾**：以脊端为圆心、半径 0.26 m 的圆弧，14 段走到 80°，段间 1.6 倍互相压住，末端顺切线分叉成两片，尾尖深色琉璃收头
- **屋面**：两坡红板瓦，每坡 7 垄筒瓦，檐口 6 组瓦当（圆）+ 滴水（菱形）
- **石座**：条石基座，把构件抬离台面

### 尺寸与展柜
- 构件 1.61 × 0.62 m、高 0.70 m
- 展柜自动配成 **1.73 × 0.92 × 0.78**（原来的标准柜是 0.92 × 0.92 × 0.64）

### 顺手修掉的 bug
`FitGlassCases` 原先用"世界 AABB 的八个角再转回展台空间"来量尺寸。厝厅的展台是转 220° 贴墙摆的，
世界 AABB 本身就被撑大，转回来得到 1.83 × 1.70 的假尺寸 —— 1.4 米的燕尾脊因此被误判成"过大件"，
玻璃罩被直接删掉。改成逐个网格取本地包围盒的八角、变换到展台空间后，尺寸才真实。

---

## 2026-12-13　f8c74c6　日夜氛围 / 收藏手机 / 俯视地图

### 新增
| 文件 | 作用 |
|---|---|
| `Assets/_Project/Scripts/Environment/AmbienceSwitcher.cs` | 按 `N` 切换日 / 夜，统一改 `LightingDirector.AmbienceScale`（环境光、雾、主光一起乘倍率），夜间把顶部吊灯压到 55% |
| `Assets/_Project/Scripts/Interaction/Favorites.cs` | 静态收藏夹：`List<InspectableInfo>` + `Changed` 事件，不依赖场景物体，重建场景也不丢 |
| `Assets/_Project/Scripts/UI/PhonePanel.cs` | 按 `P` 滑出手机：机身 / 屏幕 / 听筒 / Home 键全部用 Primitive 拼；滚轮或点击翻页看收藏 |
| `Assets/_Project/Scripts/UI/MapPanel.cs` | 按 `M` 打开俯视导览图：五个厅按世界坐标映射，玩家位置是闪烁红点，当前所在厅高亮 |
| `Assets/_Project/Scripts/UI/DemoCapture.cs` | 演示截图：只在带 `-autodemo` 参数启动时按序打开手机 / 地图 / 夜间并截图，然后退出 |
| `Assets/Editor/AttachXrUi.cs` | 菜单 `Shanhai Bamin > 9`，把准星 / 手机 / 地图挂到 XR Origin 的相机上 |

### 修改
- `GazePromptController.cs`
  - 新增 `G` 键收藏
  - 准星从单面 Quad 改为「四根细方条 + 中心亮点」：Quad 贴在相机前会被背面剔除，套一层大球又会把中心点整个盖住
  - 修掉给准星根节点乘 `reticleSize` 导致整组缩到 0.1 毫米的 bug（子物体尺寸是绝对米制）
- `InspectLabelPanel.cs`：详情面板正文多一行「材质 · 工艺」；新增 `Current` 属性，同一件再按一次 `F` 收起
- `HallArtifacts.cs`：20 块铭牌统一挂注视交互

---

## 2026-12-13　a781e03　顶部灯具 + 门口灯光开关

### 新增
| 文件 | 作用 |
|---|---|
| `Assets/_Project/Scripts/Environment/LightSwitch.cs` | 灯光总开关：受控灯列表在构建期填充，`Toggle` 时拨杆翻转并在 0.55 秒内 smoothstep 淡出 / 淡入；全灭时关掉 `Light` 组件省灯位 |
| `Assets/_Project/Scripts/Interaction/GazeInteractable.cs` | 通用注视交互件：悬停时用 `MaterialPropertyBlock` 加自发光（不改共享材质，20 块铭牌不会一起亮），`onActivate` 走 `UnityEvent` |
| `Assets/_Project/Scripts/UI/GazePromptController.cs` | 挂在相机上：射线 6 米检测，命中时在物件上方浮出世界空间提示条；准星是世界空间小物体（Screen Space 在头显里两眼对不齐） |
| `Assets/_Project/Scripts/UI/PlateInspector.cs` | 铭牌按 `F` 打开右侧详情面板，同一件再按一次收起 |

### 修改
- `SceneBuilder.cs`
  - `BuildCeilingLamps`：按各厅进深铺 **17 盏吊灯**（吊线 + 灯罩 + 自发光灯球 + 点光），宽厅左右两列
  - `BuildLightSwitch`：门厅左手墙面生成底板 + 黄铜拨杆 + 「灯闸」字样，接 `LightSwitch` 与 `GazeInteractable`
  - 预览相机挂 `GazePromptController`
- `HallArtifacts.cs`：`AddPlateLabel` 里给每块铭牌加注视交互，提示「按 [F] 看详情 · 按 [G] 收藏」

### 自检
```
[Interact] LightSwitch=1（受控 17 盏） GazeInteractable=21 PlateInspector=20 GazePrompt=1
[Interact] 开关 onActivate 监听器=1 ；铭牌 onActivate 监听器=1
[SceneAudit] 通过
```

---

## 2026-12-13　9123fd0　玻璃展柜 / 画廊式布局 / 展品资料

### 新增
| 文件 | 作用 |
|---|---|
| `Assets/_Project/Art/Shader/Glass.shader` | 展柜玻璃：Built-in Surface 半透明，正视几乎透明、掠射角才反光，不会糊住展品 |
| `Assets/_Project/Materials/M_GlassCase.mat` | 玻璃材质 |
| `Assets/_Project/Materials/M_FrameBrass.mat` | 黄铜边框材质 |
| `Assets/Editor/InteractionAudit.cs` | 交互件自检（开关 / 铭牌 / 准星是否真的在场景里且连上了监听器） |
| `Assets/Editor/SwitchPreview.cs` | 单独给灯光开关拍近景 |
| `Assets/Editor/WindowsBuild.cs` | 打 Windows 独立版，用于实机验证运行时界面 |

### 修改
- `SceneBuilder.cs`
  - `BuildGlassCase`：台面上 0.92 × 0.64 × 0.92 玻璃罩，四角黄铜立柱 + 上下横档；玻璃**不带碰撞体**（否则会挡住抓取射线）
  - 柜内加一盏小点光提亮器物；展位射灯从 2.1 提到 2.6
  - 长厅（茶厅 9 × 18）展位从「四角 + 中位」改成沿长轴左右交替、贴两侧墙的画廊式排布，中间留 3 米通道
- `InspectableInfo.cs`：新增 `material`（材质）/ `craft`（工艺）字段与 `BuildCraftLine()`，空字段自动省略
- `HallArtifacts.cs` / `HallArtifacts.Far.cs`：**21 件展品全部补上材质与工艺**
  - 例：建盏「铁胎黑釉 / 龙窑柴烧，窑变出兔毫油滴」
  - 例：福船「杉木·桐油灰 / 水密隔舱，榫接钉合后捻缝」
- `ExhibitPoint.cs`：走近卡片改为四行（名称 / 年代·地域 / 材质·工艺 / 讲解）

---

## 运行方式

1. 用 **Unity 2022.3.62f3c1** 打开工程（本工程是中国版编辑器；用 2022.3 的国际版也行，但会提示版本不一致）
2. 打开 `Assets/_Project/Scenes/Main.unity`，按 Play
3. 场景全部由脚本生成，需要重建时执行：
   ```
   Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.SceneBuilder.BuildBatch
   ```

## 操作表

| 按键 | 作用 |
|---|---|
| W / A / S / D + 鼠标 | 走动 / 转头（Shift 加速） |
| F | 准星看向铭牌 → 查看详细介绍（再按收起） |
| G | 收藏 / 取消收藏 |
| P | 打开 / 收起收藏手机 |
| M | 打开 / 收起俯视地图 |
| N | 日 / 夜氛围切换 |
| 准星看灯闸 + F | 开 / 关全馆灯光 |
| 头显：左手 X | 开合收藏手机（左手 Y / 右手 B 翻页） |
| 头显：右手 A | 开合俯视地图 |

## 已知待办

- 手柄映射已完成：VR 里 F / G 用扳机 / 左摇杆按，P / M 用左手 X / 右手 A，翻页用 Y / B（2026-12-21）；头显实测待做
- 头显场景：菜单 `Shanhai Bamin > 9. 给 XR 相机挂准星与手机` 已由 `XrRigBuilder` 自动挂（场景自检 4 处面板），保留为手动兜底
- 工程报告（5–8 页 PDF）尚未撰写
