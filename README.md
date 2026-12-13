# 山海八闽 · 福建民俗馆

一个 VR 民俗博物馆。六个厅分属福建的两种地理形态——山与海，观众从山厅的浓雾走进海厅的开阔天光，再在尾厅收住。

Unity 2022.3.62f3c1 + XR Interaction Toolkit 2.5.4 + OpenXR 1.10.0，目标设备 Meta Quest。

---

## 一句话

福建的民俗由地理决定：山把客家围在土楼里，海把闽南推到妈祖面前。所以展厅按山、茶、厝、海分，不按「农具 / 服饰 / 建筑」的类型分。

按类型分是档案，按地理分才是生活。

---

## 六个厅

| 厅 | 地域 | 形制 | 光 | 雾 |
|---|---|---|---|---|
| 门厅 | 八闽全图 | 12 × 10 m 方厅 + 入馆序 | 中性白 5500K | 0 |
| 山厅 | 闽西客家 | 直径 12 m 圆厅（土楼） | 暖土黄 3200K | 最浓 |
| 茶厅 | 闽北武夷 | 9 × 18 m 长条 | 深暖 2800K，一束顶光 | 中 |
| 厝厅 | 闽南红砖厝 | 16 × 12 m 方厅 + 45° 切角 + 4×4 m 天井，**东门通东廊** | 暖红 2400K | 淡 |
| 海厅 | 闽南沿海 | 20 × 16 m，北墙整面开口见海，**横置在东臂** | 冷蓝天光 8000K | 无 |
| 尾厅 | 全馆收束 | 14 × 12 m 独立厅，北门进、南门出 | 暖白 3000K + 两盏洗墙 | 无 |

**动线是一条 U 形**：门厅、山厅、茶厅、厝厅沿西臂一路向北，厝厅东门横穿 12 m 东廊进海厅；海厅朝北开海，南门出来后拐进尾厅，尾厅南门直对出馆门斗。走一遍不重复、不折返，出入口分在南头两端。

第一版的平面是单廊直线：84 m 一路向北，看完海还得原路走回 70 m，等于把"向海而生"又走成"回山里去"。改成 U 形之后，折返变成了折向东——把"山尽头是海"做成了一次转身。


雾浓度从山厅到海厅递减，走完全程等于雾散。这是空间叙事的收束，也是全馆唯一一个连续变化的环境量。

---

## 入馆序（门厅）

进馆不是直接看展，先给三件事：

1. **馆名匾**：出生点正对北墙门楣，5 × 0.72 m，大字「山海八闽民俗馆」
2. **导览图墙**：西墙整面 2.7 × 2.15 m，上半是按真实比例画的 U 形俯视平面（六厅 + 六条走廊 + 海面，红点标「你在这里」，右上角一个「北」），下半是六厅各一句话与操作提示；走近 2.8 m 弹欢迎卡。板面横轴是南北、竖轴是世界上下，所以图只能横着放——北朝右、东朝上
3. **开馆磬 + 灯光渐亮**：三声磬（两短一长，程序合成）进场即响，灯光 4 秒从暗升到正式档

---

## 展览叙事：四个单元

真实博物馆讲展览是分层的——**单元说明**（这一厅要说什么）→ **组说明** → **件说明**，观众可以先读单元决定看不看，也可以直接钻到某一件跟前。我们原本只有「件」这一层：每件器物都有铭牌和卡片，但走进一个厅，没有任何东西交代这一厅为什么把这些东西放在一起。

所以每个厅入口立一块**单元说明牌**（`Assets/Editor/HallChapter.cs`），竖版 1.05 × 1.25 m，落在地面石基座上，再上仰 8°。五层内容：编号、单元名、副题、导言、器物清单。

牌的位置按动线定：贴门洞右侧 0.65 m、进厅 0.95 m，牌面**平行于参观方向**、法线朝厅内。原来四块牌摆在进门右手的空地上，厝厅那块离中轴 4 m，观众沿中轴直走根本不会经过，从厅里看就是大厅正中杵着一块黑板。

| 单元 | 单元名 | 副题 | 说什么 |
|---|---|---|---|
| 壹 | 山中的家 | 闽西客家 · 土楼 | 圆楼一圈都是房，间间朝里，防御、聚居和祭祖砌在同一圈墙里 |
| 贰 | 一叶山海 | 闽南茶事 · 从茶山到码头 | 山这头采青焙火，海那头装船外销；工夫茶三只杯摆成品字 |
| 叁 | 天井里的日子 | 红砖古厝 · 聚族而居 | 燕尾脊、红砖墙、天井四水归堂，日子围着一方天井转 |
| 肆 | 向海而生 | 福船与下南洋 | 一船瓷器、茶叶和侨批，把生计铺到南洋；海不是边界，是路 |

一句话主线串起四个单元：**靠山吃山，向海而生**。这也是门厅导览图墙上那句副题。

---

## 三条交互

| 交互 | 做什么 | 实现 |
|---|---|---|
| 抓取检视 | 拿起器物转到眼前，松手归位；右侧浮出铭牌 | `Inspectable.cs` |
| 摇转机构 | 抓住后做圆周动作，器物跟着转（擂茶、摇筛、摇橹、炒茶） | `HandCrank.cs` |
| 接近触发 | 走近展台，浮出信息卡片并响起环境声 | `ProximityTrigger.cs` + `InfoPanel.cs` + `ExhibitPoint.cs` |

第二、三条是 VR 才做得出来的动作，平面交互替代不了。

**一条硬约定**：`Inspectable` 和 `HandCrank` 不能挂在同一件器物上。前者把器物吸附到相机前的锚点，后者原地转 transform，同时生效会互相覆盖姿态，表现是器物在手里乱跳。每件器物只选一种。

---

## 展品

全馆 20 件文物 + 2 件主角大件（不可抓取，走近弹卡）：

- **主角大件**：福船 1:2 复原（3.1 m，海厅落地，船头朝海）、土楼剖面（山厅圆心，三层环形结构）
- 展品清单经网络逐件核对，见 [展品清单_网络核对.md](../../展品清单_网络核对.md)；厅级环境声 6 段 + 器物音效 5 段 + 开馆磬 1 段
- 六条走廊挂 8 幅挂展（年画、剪纸、漆线雕、侨批、航线图等），走近弹题签
- **尾厅**（`Assets/Editor/HallFinale.cs`）：U 形东臂上单开一厅，14 × 12 m，北门进、南门出。西墙 4.4 × 2.5 m 木框结语墙，「山不够吃，就下海／船走再远，也认这个门」；北墙门洞两侧四块回顾牌，厅心留言台（簿 + 笔 + 铜牌）、东侧长凳、地面一条 1.5 m 引导带。南门外接 4 × 4 m 出馆门斗，一双 2.4 × 2.8 m 木门，门楣「出　馆」。整个展览从「走出去」变成「收住」。
- **墙面图版 12 块**（`Assets/Editor/HallWallPanels.cs`）：茶厅西墙六道制茶工序、东墙「茶山—茶市—茶船—茶亭」四题，厝厅东墙门洞两侧红砖/燕尾脊两块；另加厝厅壁画一幅（12/13 与通柜对调后挂西墙，6.6 × 2.6 m——西墙两角切 2.6，净跨 6.8，画从 7.2 收到 6.6）。木框 + 纸面 + 大写数字压底纹，补上器物缺的「组说明」。
- **厝厅北墙沿墙通柜**（12/13 与大壁画对调：观众进门第一眼正对主展线）：6.4 m 连续展柜（台面 1.05 m、玻璃到 2.35 m、进深 0.45 m），柜内 8 件日用器各坐白托板 + 纸签，柜后挂 6.6×3.0 m 彩绘壁（三层青绿山水，程序化生成）。

---

## 技术栈

| 项 | 版本 |
|---|---|
| Unity | 2022.3.62f3c1 |
| XR Interaction Toolkit | 2.5.4 |
| OpenXR | 1.10.0 |
| Google VR SDK | 不使用（早期原型遗留已移除） |

---

## 怎么跑起来

1. `git lfs install`，再 clone。**顺序不能反**，否则音频拉下来只是指针文件
2. 用 Unity 2022.3.62f3c1 打开工程，等包解析完成
3. 菜单 `Shanhai Bamin > 1. 初始化工程`，生成参数资产、材质与场景
4. 头显侧两条命令，已全部脚本化（不再需要按 SETUP.md 点 GUI）：
   - `Shanhai Bamin > A. 配 OpenXR 与 Android 设置`：给 Android / Standalone 挂 OpenXR 加载器、开 Oculus Touch 配置与 Meta Quest Support、Android 改 ARM64 + IL2CPP + API 29
   - `Shanhai Bamin > 8. 重建 XR Origin`：生成 XR Origin（含相机、双手控制器、摇杆移动与转向）并接上桌面/VR 二选一切换器

第 4 步用 `ShanhaiBamin.EditorTools.XrSetup.ConfigureBatch` 也能跑，批处理无需 GUI。漏配 Oculus Touch 的表现很迷惑：头显能进场景、画面正常，但手柄完全没反应，而且不报错。

---

## 场景重建与自检（命令行批处理）

场景全部由代码生成，不用手动摆：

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

自检覆盖：20 展台、28 块展签文字、20 件悬停描边、接近触发/音频/放置、墙地顶表面 shader、入馆序三件套、六厅单元说明牌、厝厅通柜、12 块墙面图版 + 西墙壁画、尾厅三件套 + 出馆门斗、18 点动线连通，以及 12/13 之后加的四条硬判据：XR Origin 与双 rig 切换器、视线交互必须有扳机/停留路径、潮汐五路接全（手轮/海面/材质/浪声）、文创店 5 件商品带原位与价格。截图输出到仓库外 `03_Submission/screenshots/`。

两个逻辑自检不进 Play，直接调方法断言数值（编辑期 `Time.deltaTime` 恒为 0，观测式测试测不出东西）：`ShopSelfTest` 验进篮/合计/防重复/结账/归位五步，`TideSelfTest` 验满潮/半退/退尽三档水面高度与湿度单调。失败会抛异常，批处理退出码非 0。

---

## 目录

```
Assets/
├── Editor/                      场景生成、自检、截图、导包（批处理入口都在这）
│   ├── SceneBuilder.cs          场景总装（六厅 + U 形走廊 + 入馆序）
│   ├── IntroBuilder.cs          门厅入馆序三件套
│   ├── HallChapter.cs           各厅入口的单元说明牌
│   ├── HallVitrine.cs           厝厅北墙沿墙通柜 + 整墙壁画
│   ├── HallWallPanels.cs        墙面图版 13 块（茶厅工序/茶路、厝厅材料）
│   ├── HallFinale.cs            尾厅：结语墙 + 回顾牌 + 留言台 + 出馆门斗
│   ├── HallArtifacts*.cs        20 件文物 + 2 大件 + 走廊挂展
│   ├── SceneAudit.cs            接线自检
│   └── HallPreview.cs           巡场截图
└── _Project/
    ├── Art/Shader/
    │   ├── Surface.shader       墙/地/顶/夯土，世界坐标程序化贴图（无外部贴图）
    │   └── ArtPlate.shader      挂展画面程序化纹样（7 种）
    ├── Materials/               墙、地、顶、展台、海面
    ├── Resources/
    │   ├── Audio/               环境声 6 段 + 器物音效 5 段 + 开馆磬（LFS）
    │   └── LightingProfile.asset 六厅的光与雾参数表
    ├── Scenes/Main.unity
    └── Scripts/
        ├── Core/           色板
        ├── Environment/    光照总控（含开场渐亮）、厅区域定义
        ├── Interaction/    检视、摇转、接近、悬停高亮
        └── UI/             信息卡片、展签（构建期生成画布）、展位总装
```

---

## 素材

所有外部素材、脚本、教程的来源都登记在 [SOURCES.md](SOURCES.md)。评分要求原文是 `All your sources should be listed (e.g. prefabs, models, scripts, etc.)`，脚本也在其中。

素材口径：**几何体、材质、文字全部由代码程序化生成**（含无 UV 的世界坐标 shader 贴图）；音频由 `Tools/gen_*.py` 合成后经 ffmpeg 转 Ogg Vorbis。不使用第三方模型、贴图或音效库；展品清单经网络核对但未下载任何网络素材。

---

## 进度

| 阶段 | 状态 |
|---|---|
| 工程骨架、XR 依赖、Git 仓库 | 完成 |
| 光照与雾系统（五档参数、1.5 秒过渡） | 完成 |
| 三条交互的脚本 | 完成 |
| 六厅灰盒与二十个展位生成 | 完成 |
| 检视铭牌（拿起器物右侧浮出名称与讲解） | 完成 |
| 接线自检（`Shanhai Bamin > 3. 检查接线`） | 完成，20 展位 0 问题 |
| 二十件器物进场并接线 | 完成 |
| 音频（环境声 6 + 器物 5 + 开馆磬 1） | 完成 |
| 空间改造（山厅圆厅、厝厅天井、茶厅长条、走廊挂展、主角大件） | 完成 |
| 门厅入馆序（馆名匾、导览图墙、磬声、灯光渐亮） | 完成 |
| 巡场截图（15 张，含铭牌近检机位） | 完成 |
| XR Origin 与头显 build | 完成（APK 27 MB，ARM64，Quest 侧载可用） |

---

## 文档

| 文件 | 内容 |
|---|---|
| [SETUP.md](SETUP.md) | 一次性配置步骤与已知坑 |
| [GIT.md](GIT.md) | 提交流程、冲突处理、网络报错对照 |
| [SOURCES.md](SOURCES.md) | 素材与脚本来源登记 |
| [GENERATION.md](GENERATION.md) | AI 生成素材候选清单（未采用的条目不进提交包） |
| [Assets/_Project/README.md](Assets/_Project/README.md) | 目录约定与硬规则 |
