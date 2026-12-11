# 素材来源清单

报告里 `List all sources` 那 5 分由这张表直接生成。**每加一个外部资源立刻补一行，不要攒到最后。**

下载的东西统一放 `Assets/_Project/Art/Downloaded/<来源>/`。CC-BY 的必须署名，遗漏等于抄袭。

| 资源 | 用途 | 作者 | 链接 | 许可 |
|---|---|---|---|---|
| **Noto Sans CJK SC（思源黑体）** | 信息卡片与铭牌的中文字体，子集化至 3902 字（1.6 MB） | Google / Adobe | https://github.com/googlefonts/noto-cjk | SIL Open Font License 1.1 |
| **Ocean Waves** | 海厅环境声 `amb_sea.ogg` | Jasinski | https://opengameart.org/content/beach-ocean-waves | CC0 |
| **Fireplace Sound Loop** | 茶厅炭焙火声 `amb_fire.ogg` | （见原页） | https://opengameart.org/content/fireplace-sound-loop | CC0 |
| **Wind Whoosh Loop** | 山厅山风 `amb_wind.ogg` | （见原页） | https://opengameart.org/content/wind-whoosh-loop | CC0 |
| **Crowd Shouting/Speaking Ambience** | 门厅与厝厅人声 `amb_crowd.ogg` | （见原页） | https://opengameart.org/content/crowd-shoutingspeaking-ambience | CC0 |
| **Dripping Water / Dungeon Ambience** | 备用底噪 `amb_cave.ogg`（暂未挂载） | （见原页） | https://opengameart.org/content/dripping-water-loop | CC0 |
| **Rain** | 四条走廊雨声 `amb_rain.ogg` | （见原页） | https://opengameart.org/content/rain | CC0 |

### 音频处理说明

六段音频均为 CC0，原始文件格式与体积不一（其中 `fire.wav` 为 9.9 MB 未压缩）。统一做了以下处理，报告「技术实现」一节可写：

| 处理 | 参数 | 原因 |
|---|---|---|
| 转码 | ffmpeg → Ogg Vorbis，单声道 44.1 kHz，质量 3 | 环境声不需要立体声与高码率；15 MB → 1.5 MB |
| 导入设置 | `loadType = Streaming`，不预加载 | 六段底噪若按默认整段解压，会占用几十兆内存，Quest 上直接吃掉大半预算 |
| 音量 | 厅内 0.28，走廊 0.18 | 底噪必须压在讲解音与交互反馈之下 |
| 空间化 | `spatialBlend` 0.25–0.35，线性衰减 | 保留方向感，但不至于走到角落就完全没声 |

## 自建件（无外部来源）

这些是用 Unity 基础几何体拼的，报告里写「自建」，不需要标外部来源。尺寸与拼法见 `Assets/Editor/HallArtifacts.cs`。

| 器物 | 厅 | 构件 | 材质 |
|---|---|---|---|
| 夯杵 | 山厅 | 圆柱柄 + 石制杵头 | 木棕 / 石青 |
| 擂茶钵 | 山厅 | 圆柱钵身 + 薄壁沿 + 独立杵节 | 陶土 / 木棕 |
| 客家蓝衫 | 山厅 | 薄板衣身 + 两袖 + 领 + 木衣架 | 靛蓝 / 木棕 |
| 族谱箱 | 山厅 | 箱体 + 箱盖 + 铜箍 + 铜扣 | 木棕 / 黄铜 |
| 竹编谷箩 | 山厅 | 圆柱箩身 + 箩沿 + 两个提手 | 竹黄 / 木棕 |

### 剩余 15 件的来源决定（茶厅 / 厝厅 / 海厅）

**全部继续用 Primitive 自拼，不下载 fbx。** 这个决定在 12/11 定下，理由记在这里，免得后面反复摇摆：

| 理由 | 说明 |
|---|---|
| 风格统一 | 下载来的模型来自五六个不同作者，有卡通有写实，混进纯色材质场景会立刻显得杂乱。自拼件全部套同一套色板，视觉是一套语言 |
| 体积与 LFS | 20 件 fbx 加上贴图会到几十兆，GitHub 免费 LFS 只有 1 GB 存储 + 1 GB/月流量，四人共用一个仓库很容易吃紧 |
| 工时 | 山厅五件的实际工时是每件 10–20 分钟。剩下 15 件里 13 件是方盒与圆柱的组合，比找素材、调缩放、修材质更快 |
| 报告能写 | 「用基础几何体与统一色板控制视觉语言」是设计决策；「我下载了 15 个模型」不是 |

唯一保留下载选项的是**福船**与**妈祖像**：这两件有明确的造型特征（尖底、水密隔舱、神像姿态），Primitive 拼出来容易变成「一堆盒子」。如果拼出来不像，再找 CC0 替代，届时补进上表。

---

## 软件与工具

| 工具 | 版本 | 用途 |
|---|---|---|
| Unity | 2022.3.62f3c1 | 引擎 |
| XR Interaction Toolkit | 2.5.4 | 抓取、射线、移动 |
| OpenXR Plugin | 1.10.0 | Quest 运行时 |
| XR Plug-in Management | 4.4.0 | loader 管理 |
| Input System | 1.7.0 | 手柄输入 |
| Blender | 5.3（Steam 版） | 模型微调与导出（若非必需可不列） |

## 参考教程与代码

| 内容 | 链接 | 用在哪 |
|---|---|---|
|  |  |  |

> 代码里凡是参考了教程、别人仓库或论坛写法的，都要在这里登记，并在对应脚本注释里写明"参考了 X 的 Y 做法"。`Code Quality` 那 10 分考的就是这个。
