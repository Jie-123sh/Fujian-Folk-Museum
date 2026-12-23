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

真实博物馆讲展览是分层的——**单元说明**（这一厅要说什么）→ **组说明** → **件说明**，观众可以先读单元决定看不看，也可以直接钻到某一件跟前。本馆在每厅入口立一块**单元说明牌**：竖版 1.05 × 1.25 m，落在地面石基座上，再上仰 8°。五层内容：编号、单元名、副题、导言、器物清单。牌的位置按动线定：贴门洞右侧 0.65 m、进厅 0.95 m，牌面平行于参观方向、法线朝厅内。
Real museums layer their interpretation — **unit panel** (what this hall is about) → **group label** → **object label** — so a visitor can read the unit first or go straight to a single piece. Each hall entrance here carries a **unit panel**: portrait 1.05 × 1.25 m, on a stone plinth, tilted up 8°. Five layers: number, unit name, subtitle, introduction, object list. Its position follows the route: 0.65 m to the right of the doorway, 0.95 m into the hall, the face parallel to the walking direction and the normal pointing into the hall.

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

| 交互 Interaction | 做什么 What it does |
|---|---|
| 抓取检视 Grab & inspect | 拿起器物转到眼前，松手归位；右侧浮出铭牌 / pick an object up, turn it at eye level, release to return it; a name plate floats on the right |
| 摇转机构 Crank | 抓住后做圆周动作，器物跟着转（擂茶、摇筛、摇橹、炒茶）/ grab and move in a circle, the object turns with the hand (pounded tea, sifting, sculling, tea firing) |
| 接近触发 Proximity | 走近展台，浮出信息卡片并响起环境声 / walk up to a plinth: the info card opens and the ambience cue plays |

第二、三条是 VR 才做得出来的动作，平面交互替代不了。
The second and third only work in VR; flat-screen interaction cannot stand in for them.

---

## 展品 / Exhibits

全馆 20 件文物 + 2 件主角大件（不可抓取，走近弹卡）：
The museum holds 20 artefacts + 2 lead pieces (not grabbable; a card opens as you approach):

- **主角大件 / Lead pieces**：福船 1:2 复原（3.1 m，海厅落地，船头朝海）/ Fuchuan junk at 1:2 (3.1 m, on the floor of the Sea Hall, bow to the sea)、土楼剖面（山厅圆心，三层环形结构）/ tulou cutaway (centre of the Mountain Hall, three-storey ring)
- 厅级环境声 6 段 + 器物音效 5 段 + 开馆磬 1 段
  6 hall ambience loops + 5 object cues + 1 opening chime
- 六条走廊挂 8 幅挂展（年画、剪纸、漆线雕、侨批、航线图等），走近弹题签
  Eight hanging panels line the six corridors (New Year prints, paper-cut, lacquer-thread carving, remittance letters, sea routes …); a caption opens as you approach
- **尾厅 / Finale Hall**：U 形东臂上单开一厅，14 × 12 m，北门进、南门出。西墙 4.4 × 2.5 m 木框结语墙，「山不够吃，就下海／船走再远，也认这个门」；北墙门洞两侧四块回顾牌，厅心留言台（簿 + 笔 + 铜牌）、东侧长凳、地面一条 1.5 m 引导带。南门外接 4 × 4 m 出馆门斗，一双 2.4 × 2.8 m 木门，门楣「出　馆」
  a detached hall on the east arm of the U, 14 × 12 m, north door in and south door out. On the west wall a 4.4 × 2.5 m framed closing text: 「山不够吃，就下海／船走再远，也认这个门」("when the mountain is not enough, go to sea / however far the boat goes, it knows this door"); four recap boards flank the north doorway, a guest-book table (book + pen + brass plate) at the centre, a bench to the east, a 1.5 m guide strip on the floor. Outside the south door a 4 × 4 m exit lobby with a pair of 2.4 × 2.8 m timber doors under 「出　馆」
- **墙面图版 12 块 / 12 wall panels**：茶厅西墙六道制茶工序、东墙「茶山—茶市—茶船—茶亭」四题，厝厅东墙门洞两侧红砖 / 燕尾脊两块；另加厝厅西墙彩绘壁画一幅（6.6 × 2.6 m）。木框 + 纸面 + 大写数字压底纹，补上器物缺的「组说明」
  six tea-making steps on the Tea Hall's west wall, four stops (tea hill – tea market – tea boat – tea pavilion) on its east wall, two (red brick / swallowtail ridge) flanking the Cuo Hall's east doorway; plus one Cuo Hall mural on the west wall (6.6 × 2.6 m). Timber frame, paper ground, large numerals over a pattern — the group label the objects were missing
- **厝厅北墙沿墙通柜 / Cuo Hall wall vitrine**：进门正对的 6.4 m 连续展柜（台面 1.05 m、玻璃到 2.35 m、进深 0.45 m），柜内 8 件日用器各坐白托板 + 纸签，柜后挂 6.6 × 3.0 m 彩绘壁（三层青绿山水，程序化生成）
  a 6.4 m run facing you as you enter (top 1.05 m, glass to 2.35 m, 0.45 m deep), eight everyday vessels each on a white shelf board with a paper tag, a 6.6 × 3.0 m painted backdrop behind it (three blue-green landscape layers, generated in code)

---

## 技术栈 / Tech Stack

| 项 Item | 版本 Version |
|---|---|
| Unity | 2022.3.62f3c1 |
| XR Interaction Toolkit | 2.5.4 |
| OpenXR | 1.10.0 |

---

## 怎么跑起来 / Getting Started

### A. 直接运行现成程序（不用 Unity）/ Run the prebuilt build (no Unity)

- Windows：在 GitHub Releases 下载 `ShanhaiBamin_Build.zip`（134.8 MB）→ 解压 → 运行 `Museum.exe`。W/A/S/D 走，鼠标转视角，走近展台卡片自动弹出，完整按键表见 `RunInstructions.pdf`
  Windows: download `ShanhaiBamin_Build.zip` (134.8 MB) from GitHub Releases → unzip → run `Museum.exe`. W/A/S/D to walk, mouse to look, cards open by themselves as you approach a plinth; the full key table is in `RunInstructions.pdf`
- 下载页 / Release page: https://github.com/Jie-123sh/Fujian-Folk-Museum/releases/tag/submission-2026-12-23
- 头显版本按 B 从源码构建
  the headset build is compiled from source (B)

### B. 从源码打开与构建 / Open and build from source

1. `git lfs install`，再 clone。**顺序不能反**，否则音频拉下来只是指针文件
   run `git lfs install` before `git clone` — **order matters**, otherwise the audio comes down as pointer files
2. 用 Unity 2022.3.62f3c1 打开工程，等包解析完成
   open the project in Unity 2022.3.62f3c1 and let package resolution finish
3. 菜单 `Shanhai Bamin > 1. 初始化工程`，生成参数资产、材质与场景
   menu `Shanhai Bamin > 1. Initialize Project` generates the parameter assets, materials and scene
4. 头显侧两条命令：
   two headset commands:
   - `Shanhai Bamin > A. 配 OpenXR 与 Android 设置`：给 Android / Standalone 挂 OpenXR 加载器、开 Oculus Touch 配置与 Meta Quest Support、Android 改 ARM64 + IL2CPP + API 29
     `Shanhai Bamin > A. Configure OpenXR and Android`: attach the OpenXR loader for Android / Standalone, enable the Oculus Touch profile and Meta Quest Support, set Android to ARM64 + IL2CPP + API 29
   - `Shanhai Bamin > 8. 重建 XR Origin`：生成 XR Origin（含相机、双手控制器、摇杆移动与转向）并接上桌面 / VR 二选一切换器
     `Shanhai Bamin > 8. Rebuild XR Origin`: build the XR Origin (camera, two controllers, stick move and turn) and wire the desktop/VR rig switcher

第 4 步用 `ShanhaiBamin.EditorTools.XrSetup.ConfigureBatch` 也能跑，批处理无需 GUI。
Step 4 also runs as `ShanhaiBamin.EditorTools.XrSetup.ConfigureBatch`, no GUI needed.

---

## 场景重建 / Scene Rebuild

场景全部由代码生成，不用手动摆：
The scene is generated entirely from code, nothing is placed by hand:

```
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.SceneBuilder.BuildBatch
```

---

## 目录 / Repository Layout

```
Assets/
├── Editor/                      场景生成与批量工具 / scene building and batch tools
│   ├── SceneBuilder.cs          场景总装（六厅 + U 形走廊 + 入馆序）/ scene assembly (six halls + U corridor + opening sequence)
│   ├── IntroBuilder.cs          门厅入馆序三件套 / entrance sequence pieces
│   ├── HallChapter.cs           各厅入口的单元说明牌 / unit panels at hall entrances
│   ├── HallVitrine.cs           厝厅北墙沿墙通柜 + 整墙壁画 / Cuo Hall wall vitrine + mural
│   ├── HallWallPanels.cs        墙面图版 12 块 + 西墙壁画 / 12 wall panels + west mural
│   ├── HallFinale.cs            尾厅：结语墙 + 回顾牌 + 留言台 + 出馆门斗 / Finale Hall: closing wall, recap boards, guest book, exit lobby
│   └── HallArtifacts*.cs        20 件文物 + 2 大件 + 走廊挂展 / 20 artefacts + 2 lead pieces + corridor hangings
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

所有外部素材、脚本、教程的来源都登记在 [SOURCES.md](SOURCES.md)。
Every external asset, script and tutorial is logged in [SOURCES.md](SOURCES.md).

几何体、材质、文字全部由代码程序化生成（含无 UV 的世界坐标 shader 贴图）；音频由 `Tools/gen_*.py` 合成后经 ffmpeg 转 Ogg Vorbis。不使用第三方模型、贴图或音效库。
Geometry, materials and text are all generated in code (including the UV-free world-space shader texturing); audio is synthesised by `Tools/gen_*.py` and converted to Ogg Vorbis with ffmpeg. No third-party models, textures or sound libraries are used.
