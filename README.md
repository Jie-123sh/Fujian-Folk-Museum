# 山海八闽 · 福建民俗馆 / Shanhai Bamin · Fujian Folk Museum in VR

一个 VR 民俗博物馆。六个厅分属福建的两种地理形态——山与海，观众从山厅的浓雾走进海厅的开阔天光，再在尾厅收住。
A VR folk museum. Its six halls belong to Fujian's two geographic forms — mountains and sea. The visitor walks out of the heavy fog of the Mountain Hall into the open daylight of the Sea Hall, and comes to rest in the Finale Hall.

Unity 2022.3.62f3c1 + XR Interaction Toolkit 2.5.4 + OpenXR 1.10.0，目标设备 Meta Quest。
Unity 2022.3.62f3c1 + XR Interaction Toolkit 2.5.4 + OpenXR 1.10.0, target device Meta Quest.

---

## 一句话 / In One Sentence

福建的民俗由地理决定：山把客家围在土楼里，海把闽南推到妈祖面前。所以展厅按山、茶、厝、海分，不按「农具 / 服饰 / 建筑」的类型分。
Folk life in Fujian is shaped by geography: the mountains gathered the Hakka inside tulou walls, the sea pushed the Minnan people to Mazu's feet. So the halls are ordered by mountain, tea, house and sea, not by type ("farm tools / dress / architecture").

按类型分是档案，按地理分才是生活。
Ordered by type, it is an archive; ordered by geography, it is a way of life.

---

## 六个厅 / The Six Halls

| 厅 Hall | 地域 Region | 形制 Form | 光 Light | 雾 Fog |
|---|---|---|---|---|
| 门厅 Entrance | 八闽全图 Fujian overview | 12 × 10 m 方厅 + 入馆序 / square hall + opening sequence | 中性白 5500K / neutral white | 0 |
| 山厅 Mountain | 闽西客家 / West Fujian Hakka | 直径 12 m 圆厅（土楼）/ 12 m round hall (tulou) | 暖土黄 3200K / warm earth | 最浓 / heaviest |
| 茶厅 Tea | 闽北武夷 / Wuyi, north Fujian | 9 × 18 m 长条 / 9 × 18 m strip | 深暖 2800K，一束顶光 / deep warm, single top light | 中 / medium |
| 厝厅 Cuo | 闽南红砖厝 / Minnan red-brick house | 16 × 12 m 方厅 + 45° 切角 + 4×4 m 天井，**东门通东廊** / square hall, 45° chamfered corners, 4×4 m skywell; **east door to the east corridor** | 暖红 2400K / warm red | 淡 / light |
| 海厅 Sea | 闽南沿海 / Minnan coast | 20 × 16 m，北墙整面开口见海，**横置在东臂** / 20 × 16 m, the north wall fully open to the sea, **set across the east arm** | 冷蓝天光 8000K / cool sky | 无 / none |
| 尾厅 Finale | 全馆收束 / museum coda | 14 × 12 m 独立厅，北门进、南门出 / 14 × 12 m detached hall, north door in, south door out | 暖白 3000K + 两盏洗墙 / warm white + two wall washers | 无 / none |

**动线是一条 U 形**：门厅、山厅、茶厅、厝厅沿西臂一路向北，厝厅东门横穿 12 m 东廊进海厅；海厅朝北开海，南门出来后拐进尾厅，尾厅南门直对出馆门斗。走一遍不重复、不折返，出入口分在南头两端。
**The route is a U**: Entrance, Mountain, Tea and Cuo halls run north along the west arm; the Cuo Hall's east door crosses the 12 m east corridor into the Sea Hall; the Sea Hall opens north to the sea; out of its south door you turn into the Finale Hall, whose south door faces the exit lobby. One walk, no repeats, no doubling back — the entrance and exit sit at the two ends of the south side.

第一版的平面是单廊直线：84 m 一路向北，看完海还得原路走回 70 m，等于把"向海而生"又走成"回山里去"。改成 U 形之后，折返变成了折向东——把"山尽头是海"做成了一次转身。
The first plan was a single straight corridor: 84 m due north, then a 70 m walk back from the sea — turning "living toward the sea" back into "back into the mountains". With the U shape the return becomes a turn to the east: "at the end of the mountains is the sea" is staged as one turn of the body.

雾浓度从山厅到海厅递减，走完全程等于雾散。这是空间叙事的收束，也是全馆唯一一个连续变化的环境量。
Fog density falls from the Mountain Hall to the Sea Hall; walking the whole route is the fog clearing. It closes the spatial narrative and is the only environmental value that changes continuously across the museum.

---

## 入馆序（门厅）/ Opening Sequence (Entrance Hall)

进馆不是直接看展，先给三件事：
Entering is not straight into the exhibits; three things come first:

1. **馆名匾 / Name plaque**：出生点正对北墙门楣，5 × 0.72 m，大字「山海八闽民俗馆」/ directly ahead of the spawn point on the north lintel, 5 × 0.72 m, large characters 「山海八闽民俗馆」
2. **导览图墙 / Guide-map wall**：西墙整面 2.7 × 2.15 m，上半是按真实比例画的 U 形俯视平面（六厅 + 六条走廊 + 海面，红点标「你在这里」，右上角一个「北」），下半是六厅各一句话与操作提示；走近 2.8 m 弹欢迎卡。板面横轴是南北、竖轴是世界上下，所以图只能横着放——北朝右、东朝上 / the whole west wall, 2.7 × 2.15 m: the upper part is a true-scale plan of the U (six halls + six corridors + the sea, a red dot "you are here", a "North" arrow top-right); the lower part gives one line per hall and the controls; a welcome card opens within 2.8 m. The board's horizontal axis is north–south and its vertical axis is up–down, so the plan can only be laid sideways — north to the right, east up
3. **开馆磬 + 灯光渐亮 / Opening chime + lights fade up**：三声磬（两短一长，程序合成）进场即响，灯光 4 秒从暗升到正式档 / three strokes (two short, one long, synthesised in code) sound on entry; the lights rise from dark to full over 4 s

---

## 展览叙事：四个单元 / Exhibition Narrative: Four Units

真实博物馆讲展览是分层的——**单元说明**（这一厅要说什么）→ **组说明** → **件说明**，观众可以先读单元决定看不看，也可以直接钻到某一件跟前。我们原本只有「件」这一层：每件器物都有铭牌和卡片，但走进一个厅，没有任何东西交代这一厅为什么把这些东西放在一起。
Real museums layer their interpretation — **unit panel** (what this hall is about) → **group label** → **object label** — so a visitor can read the unit first or go straight to a single piece. Originally we had only the object layer: every object had a name plate and a card, but nothing on entering a hall said why these things stand together.

所以每个厅入口立一块**单元说明牌**（`Assets/Editor/HallChapter.cs`），竖版 1.05 × 1.25 m，落在地面石基座上，再上仰 8°。五层内容：编号、单元名、副题、导言、器物清单。
So each hall entrance carries a **unit panel** (`Assets/Editor/HallChapter.cs`): portrait 1.05 × 1.25 m, on a stone plinth, tilted up 8°. Five layers: number, unit name, subtitle, introduction, object list.

牌的位置按动线定：贴门洞右侧 0.65 m、进厅 0.95 m，牌面**平行于参观方向**、法线朝厅内。原来四块牌摆在进门右手的空地上，厝厅那块离中轴 4 m，观众沿中轴直走根本不会经过，从厅里看就是大厅正中杵着一块黑板。
Panel positions follow the route: 0.65 m to the right of the doorway, 0.95 m into the hall; the face is **parallel to the walking direction**, normal pointing into the hall. The first four stood on the open floor at the right hand of the door — the Cuo Hall panel sat 4 m off the centre line, never passed by anyone walking straight, and looked like a blackboard planted in the middle of the hall.

| 单元 Unit | 单元名 Name | 副题 Subtitle | 说什么 What it says |
|---|---|---|---|
| 壹 | 山中的家 A Home in the Mountains | 闽西客家 · 土楼 / West Fujian Hakka · tulou | 圆楼一圈都是房，间间朝里，防御、聚居和祭祖砌在同一圈墙里 / one ring of rooms all facing inward: defence, kinship and ancestral rites built into the same wall |
| 贰 | 一叶山海 One Leaf, Mountain and Sea | 闽南茶事 · 从茶山到码头 / Minnan tea · from hillside to wharf | 山这头采青焙火，海那头装船外销；工夫茶三只杯摆成品字 / picked and fired on this side, shipped out on that side; gongfu tea set as three cups in a triangle |
| 叁 | 天井里的日子 Life around the Skywell | 红砖古厝 · 聚族而居 / red-brick house · one clan under one roof | 燕尾脊、红砖墙、天井四水归堂，日子围着一方天井转 / swallowtail ridge, red-brick walls, rain from four roofs running into the skywell — a life that turns around one square of sky |
| 肆 | 向海而生 Living toward the Sea | 福船与下南洋 / the Fuchuan junk and the voyage south | 一船瓷器、茶叶和侨批，把生计铺到南洋；海不是边界，是路 / a hull of porcelain, tea and remittance letters carried a livelihood to Nanyang; the sea is not a border but a road |

一句话主线串起四个单元：**靠山吃山，向海而生**。这也是门厅导览图墙上那句副题。
One line ties the four units: **live off the mountain you are given; turn to the sea to live**. It is also the subtitle on the entrance guide wall.

---

## 三条交互 / Three Interactions

| 交互 Interaction | 做什么 What it does | 实现 Code |
|---|---|---|
| 抓取检视 Grab & inspect | 拿起器物转到眼前，松手归位；右侧浮出铭牌 / pick an object up, turn it at eye level, release to return it; a name plate floats on the right | `Inspectable.cs` |
| 摇转机构 Crank | 抓住后做圆周动作，器物跟着转（擂茶、摇筛、摇橹、炒茶）/ grab and move in a circle, the object turns with the hand (pounded tea, sifting, sculling, tea firing) | `HandCrank.cs` |
| 接近触发 Proximity | 走近展台，浮出信息卡片并响起环境声 / walk up to a plinth: the info card opens and the ambience cue plays | `ProximityTrigger.cs` + `InfoPanel.cs` + `ExhibitPoint.cs` |

第二、三条是 VR 才做得出来的动作，平面交互替代不了。
The second and third only work in VR; flat-screen interaction cannot stand in for them.

**一条硬约定**：`Inspectable` 和 `HandCrank` 不能挂在同一件器物上。前者把器物吸附到相机前的锚点，后者原地转 transform，同时生效会互相覆盖姿态，表现是器物在手里乱跳。每件器物只选一种。
**One hard rule**: `Inspectable` and `HandCrank` never go on the same object. The first snaps the object to an anchor in front of the camera, the second turns its transform in place; both active overwrite each other's pose and the object jumps about in the hand. Each object takes exactly one.

---

## 展品 / Exhibits

全馆 20 件文物 + 2 件主角大件（不可抓取，走近弹卡）：
The museum holds 20 artefacts + 2 lead pieces (not grabbable; a card opens as you approach):

- **主角大件 / Lead pieces**：福船 1:2 复原（3.1 m，海厅落地，船头朝海）/ Fuchuan junk at 1:2 (3.1 m, on the floor of the Sea Hall, bow to the sea)、土楼剖面（山厅圆心，三层环形结构）/ tulou cutaway (centre of the Mountain Hall, three-storey ring)
- 展品清单经网络逐件核对；厅级环境声 6 段 + 器物音效 5 段 + 开馆磬 1 段
  The object list was checked item by item against online sources; 6 hall ambience loops + 5 object cues + 1 opening chime
- 六条走廊挂 8 幅挂展（年画、剪纸、漆线雕、侨批、航线图等），走近弹题签
  Eight hanging panels line the six corridors (New Year prints, paper-cut, lacquer-thread carving, remittance letters, sea routes …); a caption opens as you approach
- **尾厅 / Finale Hall**（`Assets/Editor/HallFinale.cs`）：U 形东臂上单开一厅，14 × 12 m，北门进、南门出。西墙 4.4 × 2.5 m 木框结语墙，「山不够吃，就下海／船走再远，也认这个门」；北墙门洞两侧四块回顾牌，厅心留言台（簿 + 笔 + 铜牌）、东侧长凳、地面一条 1.5 m 引导带。南门外接 4 × 4 m 出馆门斗，一双 2.4 × 2.8 m 木门，门楣「出　馆」。整个展览从「走出去」变成「收住」
  a detached hall on the east arm of the U, 14 × 12 m, north door in and south door out. On the west wall a 4.4 × 2.5 m framed closing text: 「山不够吃，就下海／船走再远，也认这个门」("when the mountain is not enough, go to sea / however far the boat goes, it knows this door"); four recap boards flank the north doorway, a guest-book table (book + pen + brass plate) at the centre, a bench to the east, a 1.5 m guide strip on the floor. Outside the south door a 4 × 4 m exit lobby with a pair of 2.4 × 2.8 m timber doors under 「出　馆」. The whole exhibition turns from "walking out" into "coming to rest"
- **墙面图版 12 块**（`Assets/Editor/HallWallPanels.cs`）：茶厅西墙六道制茶工序、东墙「茶山—茶市—茶船—茶亭」四题，厝厅东墙门洞两侧红砖/燕尾脊两块；另加厝厅壁画一幅（12/13 与通柜对调后挂西墙，6.6 × 2.6 m——西墙两角切 2.6，净跨 6.8，画从 7.2 收到 6.6）。木框 + 纸面 + 大写数字压底纹，补上器物缺的「组说明」
  **12 wall panels** (`Assets/Editor/HallWallPanels.cs`): six tea-making steps on the Tea Hall's west wall, four stops (tea hill – tea market – tea boat – tea pavilion) on its east wall, two (red brick / swallowtail ridge) flanking the Cuo Hall's east doorway; plus one Cuo Hall mural (swapped with the wall vitrine on 12/13, now on the west wall, 6.6 × 2.6 m inside a 6.8 m clear span between two 2.6 m chamfers, trimmed from 7.2). Timber frame, paper ground, large numerals over a pattern — the group label the objects were missing
- **厝厅北墙沿墙通柜**（12/13 与大壁画对调：观众进门第一眼正对主展线）：6.4 m 连续展柜（台面 1.05 m、玻璃到 2.35 m、进深 0.45 m），柜内 8 件日用器各坐白托板 + 纸签，柜后挂 6.6×3.0 m 彩绘壁（三层青绿山水，程序化生成）
  **Cuo Hall wall vitrine on the north wall** (swapped with the mural on 12/13: the first thing you face on entering): a 6.4 m run (top 1.05 m, glass to 2.35 m, 0.45 m deep), eight everyday vessels each on a white shelf board with a paper tag, a 6.6 × 3.0 m painted backdrop behind it (three blue-green landscape layers, generated in code)

---

## 技术栈 / Tech Stack

| 项 Item | 版本 Version |
|---|---|
| Unity | 2022.3.62f3c1 |
| XR Interaction Toolkit | 2.5.4 |
| OpenXR | 1.10.0 |
| Google VR SDK | 不使用（早期原型遗留已移除）/ not used (early prototype leftovers removed) |

---

## 怎么跑起来 / Getting Started

### A. 直接运行现成程序（不用 Unity）/ Run the prebuilt build (no Unity)

- Windows：在 GitHub Releases 下载 `ShanhaiBamin_Build.zip`（134.8 MB）→ 解压 → 运行 `Museum.exe`。W/A/S/D 走，鼠标转视角，走近展台卡片自动弹出，完整按键表见提交的 `RunInstructions.pdf`
  Windows: download `ShanhaiBamin_Build.zip` (134.8 MB) from GitHub Releases → unzip → run `Museum.exe`. W/A/S/D to walk, mouse to look, cards open by themselves as you approach a plinth; the full key table is in the submitted `RunInstructions.pdf`
- 下载页 / Release page: https://github.com/Jie-123sh/Fujian-Folk-Museum/releases/tag/submission-2026-12-23
- 只提供 Windows 包，没有预编译的 APK；头显请按 B 从源码构建
  Only the Windows build is published; no prebuilt APK is shipped — build for the headset from source (B)

### B. 从源码打开与构建 / Open and build from source

1. `git lfs install`，再 clone。**顺序不能反**，否则音频拉下来只是指针文件
   run `git lfs install` before `git clone` — **order matters**, otherwise the audio comes down as pointer files
2. 用 Unity 2022.3.62f3c1 打开工程，等包解析完成
   open the project in Unity 2022.3.62f3c1 and let package resolution finish
3. 菜单 `Shanhai Bamin > 1. 初始化工程`，生成参数资产、材质与场景
   menu `Shanhai Bamin > 1. Initialize Project` generates the parameter assets, materials and scene
4. 头显侧两条命令，已全部脚本化（不再需要按 SETUP.md 点 GUI）：
   two headset commands, fully scripted (no clicking through SETUP.md):
   - `Shanhai Bamin > A. 配 OpenXR 与 Android 设置`：给 Android / Standalone 挂 OpenXR 加载器、开 Oculus Touch 配置与 Meta Quest Support、Android 改 ARM64 + IL2CPP + API 29
     `Shanhai Bamin > A. Configure OpenXR and Android`: attach the OpenXR loader for Android / Standalone, enable the Oculus Touch profile and Meta Quest Support, set Android to ARM64 + IL2CPP + API 29
   - `Shanhai Bamin > 8. 重建 XR Origin`：生成 XR Origin（含相机、双手控制器、摇杆移动与转向）并接上桌面/VR 二选一切换器
     `Shanhai Bamin > 8. Rebuild XR Origin`: build the XR Origin (camera, two controllers, stick move and turn) and wire the desktop/VR rig switcher

第 4 步用 `ShanhaiBamin.EditorTools.XrSetup.ConfigureBatch` 也能跑，批处理无需 GUI。漏配 Oculus Touch 的表现很迷惑：头显能进场景、画面正常，但手柄完全没反应，而且不报错。
Step 4 also runs as `ShanhaiBamin.EditorTools.XrSetup.ConfigureBatch`, no GUI needed. A missing Oculus Touch profile is deceptive: the headset opens the scene and renders fine, but the controllers do nothing and no error is logged.

---

## 场景重建与自检（命令行批处理）/ Scene Rebuild & Self-Checks (Batch Mode)

场景全部由代码生成，不用手动摆：
The scene is generated entirely from code, nothing is placed by hand:

```
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.SceneBuilder.BuildBatch
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.SceneAudit.AuditBatch
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.HallPreview.CaptureBatch
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.CardPreview.AllBatch
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.XrSetup.ConfigureBatch
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.ShopSelfTest.RunBatch
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.TideSelfTest.RunBatch
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.AndroidBuild.BuildBatch
```

`CardPreview.AllBatch` 把构建、自检、巡场截图、卡片预览串成一次跑，日常改场景用这条就够。最后一条会切 Android 平台并出 APK 到 `03_Submission/package/`，首次 IL2CPP 约 3 分钟。
`CardPreview.AllBatch` chains build, audit, walk-through screenshots and card previews in one run — the one to use for day-to-day scene changes. The last line switches the platform to Android and writes the APK to `03_Submission/package/`; the first IL2CPP run takes about 3 minutes.

自检覆盖：20 展台、28 块展签文字、20 件悬停描边、接近触发/音频/放置、墙地顶表面 shader、入馆序三件套、六厅单元说明牌、厝厅通柜、12 块墙面图版 + 西墙壁画、尾厅三件套 + 出馆门斗、18 点动线连通，以及 12/13 之后加的四条硬判据：XR Origin 与双 rig 切换器、视线交互必须有扳机/停留路径、潮汐五路接全（手轮/海面/材质/浪声）、文创店 5 件商品带原位与价格。截图输出到仓库外 `03_Submission/screenshots/`。
The audit covers: 20 plinths, 28 exhibit-label texts, 20 hover outlines, proximity triggers / audio / placement, the wall-floor-ceiling surface shader, the three opening-sequence pieces, six unit panels, the Cuo Hall wall vitrine, the 12 wall panels + west mural, the Finale Hall pieces + exit lobby, 18-point route connectivity, and four checks added on 12/13: XR Origin with the two-rig switcher, gaze interaction must expose a trigger or dwell path, tide wired through five channels (wheel / sea surface / materials / wave loop), shop with five goods carrying home positions and prices. Screenshots go outside the repository to `03_Submission/screenshots/`.

两个逻辑自检不进 Play，直接调方法断言数值（编辑期 `Time.deltaTime` 恒为 0，观测式测试测不出东西）：`ShopSelfTest` 验进篮/合计/防重复/结账/归位五步，`TideSelfTest` 验满潮/半退/退尽三档水面高度与湿度单调。失败会抛异常，批处理退出码非 0。
The two logic self-tests do not enter Play mode; they call methods and assert numbers directly (in edit mode `Time.deltaTime` is always 0, so observational tests would see nothing): `ShopSelfTest` checks basket / total / duplicate guard / checkout / return, `TideSelfTest` checks water height and drying monotonicity at high tide, half ebb and full ebb. A failure throws and the batch run exits non-zero.

---

## 目录 / Repository Layout

```
Assets/
├── Editor/                      场景生成、自检、截图、导包（批处理入口都在这）/ scene building, auditing, capture, packaging (all batch entry points)
│   ├── SceneBuilder.cs          场景总装（六厅 + U 形走廊 + 入馆序）/ scene assembly (six halls + U corridor + opening sequence)
│   ├── IntroBuilder.cs          门厅入馆序三件套 / entrance sequence pieces
│   ├── HallChapter.cs           各厅入口的单元说明牌 / unit panels at hall entrances
│   ├── HallVitrine.cs           厝厅北墙沿墙通柜 + 整墙壁画 / Cuo Hall wall vitrine + mural
│   ├── HallWallPanels.cs        墙面图版 12 块（茶厅工序/茶路、厝厅材料）+ 西墙壁画 / 12 wall panels + west mural
│   ├── HallFinale.cs            尾厅：结语墙 + 回顾牌 + 留言台 + 出馆门斗 / Finale Hall: closing wall, recap boards, guest book, exit lobby
│   ├── HallArtifacts*.cs        20 件文物 + 2 大件 + 走廊挂展 / 20 artefacts + 2 lead pieces + corridor hangings
│   ├── SceneAudit.cs            接线自检 / wiring audit
│   └── HallPreview.cs           巡场截图 / walk-through capture
└── _Project/
    ├── Art/Shader/
    │   ├── Surface.shader       墙/地/顶/夯土，世界坐标程序化贴图（无外部贴图）/ wall, floor, ceiling, rammed earth in procedural world-space textures (no external maps)
    │   └── ArtPlate.shader      挂展画面程序化纹样（7 种）/ procedural patterns for hanging panels (7 kinds)
    ├── Materials/               墙、地、顶、展台、海面 / walls, floors, ceilings, plinths, the sea surface
    ├── Resources/
    │   ├── Audio/               环境声 6 段 + 器物音效 5 段 + 开馆磬（LFS）/ 6 ambience loops + 5 object cues + opening chime (LFS)
    │   └── LightingProfile.asset 六厅的光与雾参数表 / light and fog table for the six halls
    ├── Scenes/Main.unity
    └── Scripts/
        ├── Core/           色板 / palette
        ├── Environment/    光照总控（含开场渐亮）、厅区域定义 / lighting director (with fade-up), hall region definitions
        ├── Interaction/    检视、摇转、接近、悬停高亮 / inspect, crank, proximity, hover highlight
        └── UI/             信息卡片、展签（构建期生成画布）、展位总装 / info card, labels (canvases built at build time), exhibit point assembly
```

---

## 素材 / Assets & Sources

所有外部素材、脚本、教程的来源都登记在 [SOURCES.md](SOURCES.md)。评分要求原文是 `All your sources should be listed (e.g. prefabs, models, scripts, etc.)`，脚本也在其中。
Every external asset, script and tutorial is logged in [SOURCES.md](SOURCES.md). The marking text is `All your sources should be listed (e.g. prefabs, models, scripts, etc.)`, scripts included.

素材口径：**几何体、材质、文字全部由代码程序化生成**（含无 UV 的世界坐标 shader 贴图）；音频由 `Tools/gen_*.py` 合成后经 ffmpeg 转 Ogg Vorbis。不使用第三方模型、贴图或音效库；展品清单经网络核对但未下载任何网络素材。
How assets are made: **geometry, materials and text are all generated in code** (including the UV-free world-space shader texturing); audio is synthesised by `Tools/gen_*.py` and converted to Ogg Vorbis with ffmpeg. No third-party models, textures or sound libraries are used; the object list was checked online but no online asset was downloaded.

---

## 进度 / Progress

| 阶段 Stage | 状态 Status |
|---|---|
| 工程骨架、XR 依赖、Git 仓库 / project skeleton, XR packages, git repo | 完成 done |
| 光照与雾系统（五档参数、1.5 秒过渡）/ lighting and fog (five presets, 1.5 s transition) | 完成 done |
| 三条交互的脚本 / the three interaction scripts | 完成 done |
| 六厅灰盒与二十个展位生成 / six grey-box halls and twenty plinths | 完成 done |
| 检视铭牌（拿起器物右侧浮出名称与讲解）/ inspect name plate | 完成 done |
| 接线自检（`Shanhai Bamin > 3. 检查接线`）/ wiring audit | 完成，20 展位 0 问题 / done, 20 plinths, 0 issues |
| 二十件器物进场并接线 / twenty objects placed and wired | 完成 done |
| 音频（环境声 6 + 器物 5 + 开馆磬 1）/ audio | 完成 done |
| 空间改造（山厅圆厅、厝厅天井、茶厅长条、走廊挂展、主角大件）/ spatial rework | 完成 done |
| 门厅入馆序（馆名匾、导览图墙、磬声、灯光渐亮）/ entrance sequence | 完成 done |
| 巡场截图（15 张，含铭牌近检机位）/ walk-through captures (15, incl. plate close-ups) | 完成 done |
| XR Origin 与头显 build / XR Origin and headset build | 完成：OpenXR 与双 rig 切换器就位、`AndroidBuild.BuildBatch` 可出 APK；仓库不预置 APK，按上文 B 从源码构建 / done: OpenXR + two-rig switcher in place, `AndroidBuild.BuildBatch` produces the APK; no prebuilt APK is stored in the repo, build it from source (B) |

---

## 文档 / Documents

| 文件 File | 内容 Contents |
|---|---|
| [SETUP.md](SETUP.md) | 一次性配置步骤与已知坑 / one-time setup steps and known traps |
| [GIT.md](GIT.md) | 提交流程、冲突处理、网络报错对照 / commit flow, conflict handling, network error reference |
| [SOURCES.md](SOURCES.md) | 素材与脚本来源登记 / asset and script source register |
| [GENERATION.md](GENERATION.md) | AI 生成素材候选清单（未采用的条目不进提交包）/ candidate AI-generated assets (unused entries not in the submission) |
| [Assets/_Project/README.md](Assets/_Project/README.md) | 目录约定与硬规则 / directory conventions and hard rules |
