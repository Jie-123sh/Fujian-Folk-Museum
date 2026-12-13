# 山海八闽 · 福建民俗馆

一个 VR 民俗博物馆。五个展区分属福建的两种地理形态——山与海，观众从山厅的浓雾走进海厅的开阔天光。

Unity 2022.3.62f3c1 + XR Interaction Toolkit 2.5.4 + OpenXR 1.10.0，目标设备 Meta Quest。

---

## 一句话

福建的民俗由地理决定：山把客家围在土楼里，海把闽南推到妈祖面前。所以展厅按山、茶、厝、海分，不按「农具 / 服饰 / 建筑」的类型分。

按类型分是档案，按地理分才是生活。

---

## 五个展厅

| 厅 | 地域 | 形制 | 光 | 雾 |
|---|---|---|---|---|
| 门厅 | 八闽全图 | 方厅 + 入馆序 | 中性白 5500K | 0 |
| 山厅 | 闽西客家 | 直径 12 m 圆厅（土楼） | 暖土黄 3200K | 最浓 |
| 茶厅 | 闽北武夷 | 9 × 18 m 长条 | 深暖 2800K，一束顶光 | 中 |
| 厝厅 | 闽南红砖厝 | 方厅 45° 切角 + 4×4 m 天井 | 暖红 2400K | 淡 |
| 海厅 | 闽南沿海 | 北墙整面开口见海 | 冷蓝天光 8000K | 无 |

雾浓度从山厅到海厅递减，走完全程等于雾散。这是空间叙事的收束，也是全馆唯一一个连续变化的环境量。

---

## 入馆序（门厅）

进馆不是直接看展，先给三件事：

1. **馆名匾**：出生点正对北墙门楣，5 × 0.72 m，大字「山海八闽民俗馆」
2. **导览图墙**：西墙整面 3.4 × 1.8 m，上半是按真实比例拼的五厅平面（红点标「你在这里」），下半是四厅各一句话与操作提示；走近 2.8 m 弹欢迎卡
3. **开馆磬 + 灯光渐亮**：三声磬（两短一长，程序合成）进场即响，灯光 4 秒从暗升到正式档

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
- 四条走廊挂 8 幅挂展（年画、剪纸、漆线雕、侨批、航线图等），走近弹题签
- **厝厅东墙沿墙通柜**：6.4 m 连续展柜（台面 1.05 m、玻璃到 2.35 m、进深 0.45 m），柜内 8 件日用器各坐白托板 + 纸签，柜后挂 6.6×3.0 m 彩绘壁（三层青绿山水，程序化生成）。一面墙摊开一整套小件，是博物馆沿墙柜的常规做法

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
4. 按 [SETUP.md](SETUP.md) 配 XR：Android 标签下勾 OpenXR、加 Oculus Touch Controller Profile、生成 XR Origin

第 4 步漏掉 Controller Profile 的表现很迷惑：头显能进场景、画面正常，但手柄完全没反应，而且不报错。

---

## 场景重建与自检（命令行批处理）

场景全部由代码生成，不用手动摆：

```
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.SceneBuilder.BuildBatch
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.SceneAudit.AuditBatch
Unity.exe -batchmode -quit -projectPath . -executeMethod ShanhaiBamin.EditorTools.HallPreview.CaptureBatch
```

自检覆盖：20 展台、28 块展签文字、20 件悬停描边、接近触发/音频/放置、墙地顶表面 shader、入馆序三件套。截图输出到仓库外 `03_Submission/screenshots/`。

---

## 目录

```
Assets/
├── Editor/                      场景生成、自检、截图、导包（批处理入口都在这）
│   ├── SceneBuilder.cs          场景总装（五厅 + 走廊 + 入馆序）
│   ├── IntroBuilder.cs          门厅入馆序三件套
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
    │   └── LightingProfile.asset 五厅的光与雾参数表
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
| 五厅灰盒与二十个展位生成 | 完成 |
| 检视铭牌（拿起器物右侧浮出名称与讲解） | 完成 |
| 接线自检（`Shanhai Bamin > 3. 检查接线`） | 完成，20 展位 0 问题 |
| 二十件器物进场并接线 | 完成 |
| 音频（环境声 6 + 器物 5 + 开馆磬 1） | 完成 |
| 空间改造（山厅圆厅、厝厅天井、茶厅长条、走廊挂展、主角大件） | 完成 |
| 门厅入馆序（馆名匾、导览图墙、磬声、灯光渐亮） | 完成 |
| 巡场截图（15 张，含铭牌近检机位） | 完成 |
| XR Origin 与头显 build | **待做**（下一步） |

---

## 文档

| 文件 | 内容 |
|---|---|
| [SETUP.md](SETUP.md) | 一次性配置步骤与已知坑 |
| [GIT.md](GIT.md) | 提交流程、冲突处理、网络报错对照 |
| [SOURCES.md](SOURCES.md) | 素材与脚本来源登记 |
| [GENERATION.md](GENERATION.md) | AI 生成素材候选清单（未采用的条目不进提交包） |
| [Assets/_Project/README.md](Assets/_Project/README.md) | 目录约定与硬规则 |
