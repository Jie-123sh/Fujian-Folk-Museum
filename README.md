# The Sunken Archive / 沉船档案

CS423FZ Designing for a Virtual Environment 期末项目（Maynooth University）。

参观者走进一座建在沉船遗址上的水下考古工作站。四个舱室正被逐层抽水打捞出水——越往里走，房间越湿、光越冷；在大厅转动手轮，全馆水位会一起下降。

---

## 做了什么

| 课程要求 | 落在哪 |
|---|---|
| **检视物体** | 四个展区的展品。抓住一件，它浮到胸前，摇杆转动、扳机缩放，右侧浮出铭牌（名称 / 年代 / 出土地点 / 说明）。松手归位到展台。 |
| **改变环境** | 入口大厅的抽水泵手轮。转动它驱动一个全局 `_Wetness` 值，同时改变全馆的雾、水面高度、材质外观、环境光和音频滤波。 |
| **选择物体** | 出口的纪念品店。从货架上拿下复制品放进购物篮，篮子显示清单和件数，结算台显示总价。 |

---

## 团队

| 姓名 | 负责 |
|---|---|
| 揭仕涵 SHIHAN JIE（[Jie-123sh](https://github.com/Jie-123sh)） | ① 航海厅 · XR rig、抓取框架、修复台 |
| _待补_ | ② 货舱 · 建筑壳体、灯光、湿度 shader |
| _待补_ | ③ 船长室 · UI、音频 |
| _待补_ | ④ 船员舱 · 入口大厅、纪念品店、打包与文档 |

---

## 技术栈

| 组件 | 版本 |
|---|---|
| Unity | 2022.3.62f3c1 |
| 渲染管线 | Built-in（手写湿度 shader） |
| XR Interaction Toolkit | 2.5.4 |
| OpenXR Plugin | 1.10.0 |
| XR Plug-in Management | 4.4.0 |
| Input System | 1.7.0 |
| 目标设备 | Meta Quest（Android / ARM64） |

---

## 怎么跑起来

1. `git clone` 之后**必须先执行 `git lfs install`**。不装 LFS，模型拉下来只有 130 字节的指针文件，Unity 里打开是空的。
2. 用 Unity 2022.3.62f3c1 打开工程目录。
3. 打开 `Assets/_Project/Scenes/Main.unity`。
4. 进 Play。

完整配置（包括三处必须在界面上手勾的 XR 设置）见 **[SETUP.md](SETUP.md)**。

> OpenXR 里的 **Oculus Touch Controller Profile** 最容易漏。漏了的表现是头显画面正常、手柄完全没反应，而且控制台不报任何错。

---

## 目录结构

```
Assets/
  _Project/
    Art/          # A_Navigation · B_Cargo · C_Captain · D_Crew · Shader
    Audio/        # 环境音与音效
    Materials/    # 所有材质都用同一个湿度 shader
    Prefabs/      # 展品 prefab
    Rooms/        # 每个舱室一个 prefab
    Scenes/       # Main.unity
    Scripts/      # Core · Environment · Interaction · Locomotion · UI
    Resources/    # WetnessProfile 与 Palette 参数资产
```

---

## 文档

| 文件 | 内容 |
|---|---|
| [SETUP.md](SETUP.md) | 一次性工程配置与已知坑 |
| [SOURCES.md](SOURCES.md) | 所有外部素材的作者、链接、许可证 |

制作排期与提交清单放在课程工作区里，没有进这个仓库——里面有姓名、评分备注和内部规划，不适合公开。

---

## 当前进度

第 15 周（共 17 周）。工程骨架、XR 包、环境状态系统、检视框架已就位，正在搭房间和展品。

---

## 素材来源

所有第三方素材见 [SOURCES.md](SOURCES.md)。本项目未使用 AI 生成的模型或代码。
