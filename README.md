# 山海八闽 · 福建民俗馆

一个 VR 民俗博物馆。五个展区分属福建的两种地理形态——山与海，观众从山厅的浓雾走进海厅的开阔天光。

Unity 2022.3.62f3c1 + XR Interaction Toolkit 2.5.4 + OpenXR 1.10.0，目标设备 Meta Quest。

---

## 一句话

福建的民俗由地理决定：山把客家围在土楼里，海把闽南推到妈祖面前。所以展厅按山、茶、厝、海分，不按「农具 / 服饰 / 建筑」的类型分。

按类型分是档案，按地理分才是生活。

---

## 五个展厅

| 厅 | 地域 | 光 | 雾 |
|---|---|---|---|
| 门厅 | 八闽全图 | 中性白 5500K | 0 |
| 山厅 | 闽西客家 | 暖土黄 3200K | 最浓 |
| 茶厅 | 闽北武夷 | 深暖 2800K，一束顶光 | 中 |
| 厝厅 | 闽南红砖厝 | 暖红 2400K | 淡 |
| 海厅 | 闽南沿海 | 冷蓝天光 8000K | 无 |

雾浓度从山厅到海厅递减，走完全程等于雾散。这是空间叙事的收束，也是全馆唯一一个连续变化的环境量。

---

## 三条交互

| 交互 | 做什么 | 实现 |
|---|---|---|
| 抓取检视 | 拿起器物转到眼前，松手归位 | `Inspectable.cs` |
| 摇转机构 | 抓住后做圆周动作，器物跟着转（擂茶、摇筛、摇橹） | `HandCrank.cs` |
| 接近触发 | 走近展台，浮出信息卡片并响起环境声 | `ProximityTrigger.cs` + `InfoPanel.cs` + `ExhibitPoint.cs` |

第二、三条是 VR 才做得出来的动作，平面交互替代不了。

**一条硬约定**：`Inspectable` 和 `HandCrank` 不能挂在同一件器物上。前者把器物吸附到相机前的锚点，后者原地转 transform，同时生效会互相覆盖姿态，表现是器物在手里乱跳。每件器物只选一种。

---

## 技术栈

| 项 | 版本 |
|---|---|
| Unity | 2022.3.62f3c1 |
| XR Interaction Toolkit | 2.5.4 |
| OpenXR Plugin | 1.10.0 |
| XR Plug-in Management | 4.4.0 |
| Input System | 1.7.0 |
| 渲染管线 | Built-in |

---

## 怎么跑起来

1. `git lfs install`，再 clone。**顺序不能反**，否则模型拉下来只是 130 字节的指针文件
2. 用 Unity 2022.3.62f3c1 打开工程，等包解析完成
3. 菜单 `Shanhai Bamin > 1. 初始化工程`，生成参数资产、材质与场景
4. 按 [SETUP.md](SETUP.md) 配 XR：Android 标签下勾 OpenXR、加 Oculus Touch Controller Profile、生成 XR Origin

第 4 步漏掉 Controller Profile 的表现很迷惑：头显能进场景、画面正常，但手柄完全没反应，而且不报错。

---

## 目录

```
Assets/
├── Editor/                      工程配置与场景生成
└── _Project/
    ├── Art/Shader/Gallery.shader   全馆唯一的实体材质，由一个全局色驱动
    ├── Materials/                  墙、地、顶、展台、海面
    ├── Resources/LightingProfile.asset  五厅的光与雾参数表
    ├── Scenes/Main.unity
    └── Scripts/
        ├── Core/           色板
        ├── Environment/    光照总控、厅区域定义
        ├── Interaction/    检视、摇转、接近、悬停高亮
        └── UI/             信息卡片、展位总装
```

---

## 素材

所有外部素材、脚本、教程的来源都登记在 [SOURCES.md](SOURCES.md)。评分要求原文是 `All your sources should be listed (e.g. prefabs, models, scripts, etc.)`，脚本也在其中。

本项目不使用 AI 生成的模型或代码。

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
| XR Origin 与头显 build | 待做 |
| 二十件器物进场 | 完成，五厅各 5 件，全部 Primitive 自拼并接线 |
| 巡场截图（`Shanhai Bamin > 5. 巡场截图`） | 完成，一次导出五厅视角 |
| 音频与信息卡片内容 | 五厅环境声完成，展品讲解音待补 |

---

## 文档

| 文件 | 内容 |
|---|---|
| [SETUP.md](SETUP.md) | 一次性配置步骤与已知坑 |
| [GIT.md](GIT.md) | 提交流程、冲突处理、网络报错对照 |
| [SOURCES.md](SOURCES.md) | 素材与脚本来源登记 |
| [Assets/_Project/README.md](Assets/_Project/README.md) | 目录约定与硬规则 |
