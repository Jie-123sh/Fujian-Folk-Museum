# 素材来源清单

报告里 `List all sources` 那 5 分由这张表直接生成。**每加一个外部资源立刻补一行，不要攒到最后。**

下载的东西统一放 `Assets/_Project/Art/Downloaded/<来源>/`。CC-BY 的必须署名，遗漏等于抄袭。

| 资源 | 用途 | 作者 | 链接 | 许可 |
|---|---|---|---|---|
| **Noto Sans CJK SC（思源黑体）** | 信息卡片与铭牌的中文字体，子集化至 3902 字（1.6 MB） | Google / Adobe | https://github.com/googlefonts/noto-cjk | SIL Open Font License 1.1 |
| **Ocean Waves** | 海厅环境声 `amb_sea.ogg` | Jasinski | https://opengameart.org/content/beach-ocean-waves | CC0 |
| **Fireplace Sound Loop** | 茶厅炭焙火声 `amb_fire.ogg` | （见原页） | https://opengameart.org/content/fireplace-sound-loop | CC0 |
| **Wind Whoosh Loop** | 山厅山风 `amb_wind.ogg` | （见原页） | https://opengameart.org/content/wind-whoosh-loop | CC0 |
| **Crowd Shouting/Speaking Ambience** | 厝厅人声 `amb_crowd.ogg` | （见原页） | https://opengameart.org/content/crowd-shoutingspeaking-ambience | CC0 |
| **Dripping Water / Dungeon Ambience** | 备用底噪 `amb_cave.ogg`（暂未挂载） | （见原页） | https://opengameart.org/content/dripping-water-loop | CC0 |
| **Rain** | 四条走廊雨声 `amb_rain.ogg` | （见原页） | https://opengameart.org/content/rain | CC0 |
| **Brown Mud 02** | 山厅土楼剖面环墙的夯土材质 `M_TexEarth`（1K 贴图 815 KB） | Poly Haven（Rob Tuytel 等，见原页） | https://polyhaven.com/a/brown_mud_02 | CC0 |
| **Wood Planks** | 海厅福船船壳 / 船台 / 艉楼的木材质 `M_TexHull` | Poly Haven | https://polyhaven.com/a/wood_planks | CC0 |
| **Granite Tile 04** | 厝厅石狮与石座的石材质 `M_TexStone` | Poly Haven | https://polyhaven.com/a/granite_tile_04 | CC0 |
| **Clay Roof Tiles 02** | 厝厅燕尾脊的屋面红瓦材质 `M_TexTile` | Poly Haven | https://polyhaven.com/a/clay_roof_tiles_02 | CC0 |
| **Brick 4** | 厝厅烟炙红砖与燕尾脊砖体 `M_TexBrick` | Poly Haven | https://polyhaven.com/a/brick_4 | CC0 |
| **Denim Fabric 03** | 山厅客家蓝衫 `M_TexDenim` | Poly Haven | https://polyhaven.com/a/denim_fabric_03 | CC0 |
| **Velour Velvet** | 海厅妈祖像红袍 `M_TexRobe` | Poly Haven | https://polyhaven.com/a/velour_velvet | CC0 |

### 音频处理说明

六段音频均为 CC0，原始文件格式与体积不一（其中 `fire.wav` 为 9.9 MB 未压缩）。统一做了以下处理，报告「技术实现」一节可写：

| 处理 | 参数 | 原因 |
|---|---|---|
| 转码 | ffmpeg → Ogg Vorbis，单声道 44.1 kHz，质量 3 | 环境声不需要立体声与高码率；15 MB → 1.5 MB |
| 导入设置 | `loadType = Streaming`，不预加载 | 六段底噪若按默认整段解压，会占用几十兆内存，Quest 上直接吃掉大半预算 |
| 音量 | 厅内 0.28，走廊 0.18 | 底噪必须压在讲解音与交互反馈之下 |
| 空间化 | `spatialBlend = 1`（全 3D），线性衰减 | 曾用 0.25–0.35，等价于 65–75% 不随距离衰减的 2D 分量，五厅六廊底噪会满音量叠成一团糊声，12/14 已修复 |

### 贴图接入说明（12/14）

四张 Poly Haven 贴图统一放在 `Assets/_Project/Art/Downloaded/PolyHaven/`，1K JPG。

- 不进原生 UV：器物是 Primitive 拼的，Cube 的默认 UV 一缩放就被拉长。
  新写了 `ShanhaiBamin/Textured` shader，按世界坐标做三平面投影，任意缩放旋转纹理密度一致
- 与 `ShanhaiBamin/Gallery` 共用同一套全局变量（`_AmbientTint` / `_GlobalWetness` / `_Highlight`），
  换厅染色、潮气、悬停高亮行为一致
- 材质里 `_Color` 取器物基调色、贴图乘上去，`_TextureStrength = 0.85` 留一点固有色，避免照片感太强
- 每张 diffuse 都配了 `nor_gl` 法线贴图（1K），`_BumpScale` 0.5–0.8；
  法线强度压得低，一是 Quest 上省一截光照，二是法线的切线空间与网格默认 UV 不完全对齐，
  强度大了会出现方向不对的高光
- `denim_fabric` 换成 `denim_fabric_03`：前者中间有一条牛仔裤门襟拉链，贴在传统蓝衫上不对

## 自建件（无外部来源）

这些是用 Unity 基础几何体拼的，报告里写「自建」，不需要标外部来源。尺寸与拼法见 `Assets/Editor/HallArtifacts.cs`。

| 器物 | 厅 | 构件 | 材质 |
|---|---|---|---|
| 夯杵 | 山厅 | 圆柱柄 + 石制杵头 | 木棕 / 石青 |
| 擂茶钵 | 山厅 | 圆柱钵身 + 薄壁沿 + 独立杵节 | 陶土 / 木棕 |
| 客家蓝衫 | 山厅 | 薄板衣身 + 两袖 + 领 + 木衣架 | 靛蓝 / 木棕 |
| 族谱箱 | 山厅 | 箱体 + 箱盖 + 铜箍 + 铜扣 | 木棕 / 黄铜 |
| 竹编谷箩 | 山厅 | 圆柱箩身 + 箩沿 + 两个提手 | 竹黄 / 木棕 |

### 自建模型（茶厅 A2，Blender 生成，无外部来源）

这五件不是拿现成模型改的，也不是从素材库下的：几何体由脚本程序化生成，导出 OBJ 后进
`Assets/_Project/Art/Models/Sculta/`，Unity 侧按网格名映射回 `M_Art*` 调色板材质。
报告里写「自建」，不需要标外部来源。

| 器物 | 厅 | 模型文件 | 面数 | 材质 |
|---|---|---|---|---|
| 焙茶笼 | 茶厅 | `Z2_06_TeaRoaster.obj` | 1154 | 竹黄 / 木棕 |
| 茶筛 | 茶厅 | `Z2_07_TeaSieve.obj` | 1048 | 竹黄 / 陶土 / 木棕 |
| 建盏 | 茶厅 | `Z2_08_JianBowl.obj` | 720 | 黑釉 |
| 炒茶锅 | 茶厅 | `Z2_09_TeaFryingPan.obj` | 852 | 铸铁 / 深铁 / 木棕 |
| 竹焙篓 | 茶厅 | `Z2_10_TeaBasket.obj` | 1350 | 竹黄 / 木棕 |

### 墙面 / 地面 / 天花材质（程序化着色器，无外部贴图）

`Assets/_Project/Art/Shader/Surface.shader` 里的四个图案全部由 HLSL 现场算出，没有引入任何贴图、材质包或扫描纹理：

| 图案 | 做法 | 依据 |
|---|---|---|
| 0 墙 | 白灰墙身 + 1.05 m 清水红砖墙裙 + 灰石压顶 + 竖向木柱 + 檐口 | 闽南「出砖入石」的下段砌法，砖 24 × 6 cm |
| 1 地 | 60 × 60 青灰方砖平铺，1.2 cm 勾缝 | 祠堂、馆舍常见的方砖地面 |
| 2 顶 | 穿斗式木构：主梁 3.0 m 一道 + 椽条 0.30 m 一道 + 望板 | 闽东、闽北穿斗式梁架 |
| 3 夯土 | 34 cm 一层夯筑，层缝弱，带草筋 | 客家土楼外墙 |

图案按世界坐标以「米」为单位铺，因此墙体换尺寸、换厅都不需要重排 UV；全馆共用一个材质资产，任何改动一次生效到六厅与六走廊。报告里可写作「程序化材质，无外部来源」。

### 走廊挂展画芯 8 幅（ImageGen 生成，12/14 晚换）

原来八幅是 `ArtPlate.shader` 按 `_Pattern` 现场算的（红底门神、几何世系方块），
远看是色块、近看还是几何体。现全部换成 **ImageGen 生成的纸本画**，落在
`Assets/_Project/Art/Textures/Generated/CorrArt_*.jpg`（各 1024×1466，合计 4.0 MB），
由 `M_Art01–08` 的 `_PlateTex` 通道接管；程序化那套保留为找不到图时的兜底。

| 文件 | 展项 | 生成时的画面要求 |
|---|---|---|
| CorrArt_C1_01_Nianhua.jpg | 木版年画·门神 | 漳州木版年画一对门神并立，红 / 石绿 / 赭黄平涂套色，粗墨线，纸本泛黄有折痕 |
| CorrArt_C1_02_Papercut.jpg | 剪纸·围屋窗花 | 朱红剪纸，中心圆形土楼，四周缠枝牡丹与蝙蝠纹，裱在米白纸上 |
| CorrArt_C2_03_Genealogy.jpg | 族谱世系图 | 竖排手书墨迹按五代分格，朱线连成世系，纸本水渍与褐斑 |
| CorrArt_C2_04_TeaChart.jpg | 岩茶焙火工序图 | 绢本设色立轴分三段，茶农绕竹焙笼、炭炉与拣茶桌 |
| CorrArt_C3_05_Lacquer.jpg | 漆线雕挂屏 | 黑漆底金线盘绕四爪龙与云纹，线脚凸起，漆面开片 |
| CorrArt_C3_06_RidgeDraft.jpg | 燕尾脊墨线样图 | 纸本墨线正样，燕尾脊起翘、瓦垄、斗拱、梁架，无数字标注 |
| CorrArt_C4_07_RouteMap.jpg | 海上丝路航线图 | 绢本海图，闽海岸线与群岛、朱红虚线航路、罗盘、波涛边饰 |
| CorrArt_C4_08_Qiaopi.jpg | 侨批银信 | 单页竖格信笺，行书墨迹，下沿红条封边与朱印 |

**为什么画面里一个字都没有**：AI 生成中文必然错字，而这批展项的真实内容恰好全是文字
（族谱、侨批、工序图注）。做法是把字画成**不可辨的笔迹**，信息交给展签、信息卡和导览图
——真实博物馆里这类图版也是"远处看形制，近处读说明"。
侨批第一版生成出了 `REPUBLIC OF CHINA` 拉丁字母邮票，已重做，现全图无字母。

**生成工具与预处理**：ImageGen，一次出图 1024×1536。生成器在右下角加了一行工具水印，
统一裁掉底部 70 px（不裁就是把自己的工具标记挂进展厅），故成品为 1024×1466；
画芯板尺寸随之改为 0.78×1.117（比例 0.698），贴图零裁切、零拉伸。
转换 JPEG 质量 90，8 张合计 4.0 MB。

**对评分规则的处理（重要）**：《GenAI usage policy》第 4 条禁止的是
`Presenting AI-generated text, figures, or codes as your own original work`
——即把 AI 生成的图**当成自己的原创且不声明**。这里把八幅画芯的工具、用途、
画面要求全部登记在本节，报告 GenAI 声明段同步写明，属于政策第 5 条要求的"透明声明"。
`ArtPlate.shader` 里那套纯代码算出来的图案仍在，作为兜底保留，可以说明"程序化与生成式两条路径都做过"。

#### 程序化图案（兜底，仍保留在 ArtPlate.shader）

| 图案 | 做法 |
|---|---|
| 0 木版年画·门神 | 红底对称构图，绿袍金边，几何脸谱 |
| 1 剪纸 | 白纸红样，对称卷草 + 中心团花 |
| 2 漆线雕挂屏 | 黑漆底，三条不同周期的金色盘线 |
| 3 文书（侨批 / 图谱 / 墨线图） | 旧纸竖行墨字 + 右下朱印 |
| 4 航线图 | 羊皮纸陆块 + 虚线航线 + 港口点 + 罗盘 |
| 5 世系图 | 五代方框树 + 红色世代印记 |

八幅挂展（六条走廊两壁）共用这套材质 `M_Art01–08`，缺图时自动退回图案。

### 无缝平铺贴图 5 种（C1，程序合成，无外部来源，12/14）

五张 1024×1024 PNG 由 `Tools/gen_seamless_textures.py`（numpy + Pillow）合成后放在
`Assets/_Project/Art/Textures/Generated/`。所有噪声都是周期格点插值（格点下标取模），
图案在 x / y 两个方向都是周期的，任意整数倍平移后接缝自然对得上，不是靠羽化或镜像凑的。

| 文件 | 画的是什么 | 对应 Surface 图案 / 用在哪面墙 |
|---|---|---|
| `Seamless_Plaster.png` | 白灰墙：米白底 + 抹灰刀路竖纹 + 细颗粒 | 图案 0 墙身 |
| `Seamless_FloorTile.png` | 青灰方砖：4×4 块 / 图，6–8 px 勾缝，逐块明暗差 | 图案 1 地面 |
| `Seamless_WoodPlank.png` | 穿斗木构：顺纹木板 4 条 / 图，板缝 + 木节 | 图案 2 / 4 天花、望板 |
| `Seamless_RammedEarth.png` | 夯土墙：十道水平夯层 + 草筋短条 | 图案 3 土楼墙 |
| `Seamless_RedBrick.png` | 闽南红砖：8 皮错缝顺砌 + 浅灰砂浆缝 + 逐块色差 | 图案 0 红砖墙裙 |

导入规则：`ResourceImportRules.cs` 对 `Seamless_` 前缀单独设为 Repeat + mipmap + 4×各向异性 + 压缩；
同一目录下的天空远景图仍走 Clamp + 无 mipmap + 不压缩。`AssetCheck.cs` 已增加这五张的存在性与 Wrap/Mipmap 检查。

边界说明：`Surface.shader` 的注释明确写了「为什么不用贴图」（世界坐标程序化图案，拐角自动接上、换厅不用重排 UV），
因此 C1 只把可用贴图落盘登记，不改 Surface 材质接线；若后续要贴图化，按上表的图案编号对应替换即可。


### 展品清单网络核对（2026-12-12）


20 件展品按四个厅各搜一轮真实展馆与非遗资料逐件核对，18 件直接有据，2 件替换：

- 茶厅 #9 茶则 → **炒茶锅**：武夷岩茶（大红袍）传统制作技艺首批国家级非遗，工序「双炒双揉」；瑞泉岩茶博物馆古法工具实物清单含炒茶锅（`szb.fjjxu.edu.cn/2024/0715/c858a106992/page.htm`、`mingchawenhua.com/html/33/32210.html`）
- 海厅 #20 海螺号 → **送王船模型**：UNESCO 人类非遗代表作名录「送王船——有关人与海洋可持续联系的仪式及相关实践」，泉州富美宫最盛（`szb.qzwb.com/qzwb/pc/cons/202404/09/content_76335.html`）

其余考证依据（客家博物馆擂茶复原场景、上杭客家族谱博物馆、永定土楼营造技艺、建窑建盏、泉州红砖厝与蔡氏古民居、泉州海交馆 663 件文物、蟳埔女习俗 62 件实物）完整列表见 `05_Final_Project/展品清单_网络核对.md` 第五节。

### 山厅器物音效（程序合成，无外部采样）

走近展台时播放的器物音效由 `Tools/gen_z1_audio.py`（随工程一同提交） 合成，不来自任何采样库，因此不涉及授权。

| 文件 | 用途 | 合成方式 | 时长 |
|---|---|---|---|
| `z1_rammer.ogg` | 夯杵落土 | 55 Hz 正弦 + 110 Hz 泛音，指数包络；叠 900 Hz 低通噪声做杵头砂石感；尾部补土屑高频噪声 | 4.0 s |
| `z1_grind.ogg` | 擂茶研磨 | 280–2600 Hz 带通噪声，3.6 次/秒的尖峰调制模拟往复推力 | 4.0 s |
| `z1_cloth.ogg` | 蓝衫布料摩擦 | 1.8 kHz 高通噪声，三段错时的双峰包络 | 3.0 s |
| `z1_box.ogg` | 族谱箱木扣 | 190 Hz + 330 Hz 衰减正弦，叠 1.4 kHz 低通噪声；后接 620→360 Hz 的下滑音做木轴吱呀 | 3.0 s |
| `z1_bamboo.ogg` | 竹编谷箩 | 2.6 kHz 高通噪声 × 随机低频包络，做篾条一根一根摩擦的疏密；1.1 s 处补一次 420 Hz 轻磕 | 3.5 s |

为什么不用 CC0 采样：器物模型本身是按统一色板自拼的，声音也要能对得上——夯杵要多闷、研磨要多粗，采样库里能挑到的往往是"别的馆"的音色。合成件每个参数都可复现，改一句代码就能重出。

### 茶厅 / 厝厅 / 海厅器物音效（程序合成，无外部采样，12/14）

D2 把器物级音效从山厅 5 段补齐到 15 段。新加的 10 段由 `Tools/gen_artifact_audio.py`（随工程一同提交，numpy + ffmpeg）合成，不下载、不采样，授权登记为自建。

| 文件 | 对应器物 | 合成方式 | 时长 |
|---|---|---|---|
| `z2_roaster.ogg` | 茶厅 焙茶笼 | 2.6–6.2 kHz 带通噪声做炭火细声，叠 7 次 190–250 Hz 短促竹篾吱呀 | 6.0 s |
| `z2_sieve.ogg` | 茶厅 茶筛 | 5 Hz 往复的 1.2–4.2 kHz 噪声包络，偶发 500–1400 Hz 竹圈轻磕 | 6.0 s |
| `z2_bowl.ogg` | 茶厅 建盏 | 两次指节敲击：523/787/1176/1569/2093 Hz 非谐分音各自衰减，尾音最长 2.4 s | 6.0 s |
| `z2_pan.ogg` | 茶厅 炒茶锅 | 88/176/263 Hz 低嗡 + 慢速调幅；3.0–7.5 kHz 噪声嘶声 + 12 次细碎爆点 | 6.0 s |
| `z2_basket.ogg` | 茶厅 竹焙篓 | 5 次 150–200 Hz 竹篾挤压吱呀 + 0.9–3 kHz 透风噪声 | 6.0 s |
| `z3_ridge.ogg` | 厝厅 燕尾脊 | 0.5–2 kHz 风声 + 6 次 1.35–3.7 kHz 剪瓷片轻碰分音 | 6.0 s |
| `z3_brick.ogg` | 厝厅 烟炙红砖 | 4 次 300–390 Hz 闷响 + 250–1300 Hz 短噪声，干、短、不脆 | 6.0 s |
| `z3_stone.ogg` | 厝厅 天井石 | 6 滴水声：900→480 Hz 下滑音 + 180 Hz "咚"，0.14 s 后 35% 回声；300–1.1 kHz 空气底噪 | 6.0 s |
| `z4_net.ogg` | 海厅 手抄网 | 120–900 Hz 海面起伏 + 3 次 130–180 Hz 麻线受绷吱呀 + 2.5–6 kHz 网线细响 | 6.0 s |
| `z4_head.ogg` | 海厅 蟳埔女头饰 | 9 次 2.1–3.7 kHz 银簪/贝壳叮当（各带 1.47× 与 2.09× 分音），1.5–4 kHz 细底噪 | 6.0 s |

合成方法要点：频带噪声用整段 FFT 滤波，天然按循环周期构造；点状事件按环形下标写入，尾巴绕回开头，循环无接缝。输出 48 kHz 单声道 Vorbis（`libvorbis -q:a 4`）。导入设置复用 `ResourceImportRules.cs` 对 `/Resources/Audio/` 的统一规则（Streaming、PreserveSampleRate）。十段分别在 `HallArtifacts.TeaModels.cs`（茶厅 5 件）和 `HallArtifacts.Far.cs`（燕尾脊、红砖、天井石、手抄网、头饰）的收尾处挂 `AddProximityAudio`，走近触发、离开 1.5 s 淡出由 `ExhibitPoint` 统一负责。`AssetCheck.cs` 的音频清单同步从 12 项扩到 22 项。

### 门厅入馆序（程序合成 + 程序化版面，无外部来源）

门厅介绍环节三件套：馆名匾、西墙导览图墙、开馆磬。匾与导览图的文字为排版文字（构建期画布），平面图由基础几何体按真实厅位比例拼出，无外部图片。开馆磬由 `Tools/gen_z0_intro.py`（随工程一同提交）合成。

| 文件 | 用途 | 合成方式 | 时长 |
|---|---|---|---|
| `z0_bell.ogg` | 开馆磬（进馆即响，两短一长） | 520 Hz 磬：基频 + 2.76 / 5.40 非谐分音各自衰减，叠敲击噪声与前两声 0.16 s 回声；第三声 260 Hz 低八度、余音 1.8 s | 9.0 s |

转码与原环境声一致：ffmpeg → Ogg Vorbis 单声道 44.1 kHz；导入设置由 `ResourceImportRules.cs` 统一设为 Streaming。

### 门厅背景底噪（程序合成，无外部来源，12/14）

门厅原先挂的是 `amb_crowd.ogg`（人群喧哗采样），走进馆先听见一片喊话声，压过开馆磬也把入馆气氛变成菜市场；现改为纯合成的 `amb_intro.ogg`，由 `Tools/gen_intro_ambience.py`（numpy + ffmpeg）生成，登记为自建，`amb_crowd.ogg` 只留给厝厅市井人声。

| 文件 | 用途 | 合成方式 | 时长 |
|---|---|---|---|
| `amb_intro.ogg` | 门厅环境声（静场暖色铺底） | D 大调空五度＋三音（73.42 / 110 / 146.83 / 185 / 293.66 Hz）双正弦轻微失谐 + 慢速 LFO；180–1800 Hz 的 1/f^0.85 空气噪声压在 −35 dB 量级；26 s 生成后末尾 2 s 等功率交叠，得到 24 s 无缝循环 | 24.0 s |

响度：峰值 0.30、均值 −20.5 dB（比原 `amb_crowd` 的 −14.4 dB 低约 6 dB），`SceneBuilder` 的 `BuildRoomAmbience` 仍按厅级底噪 0.28 播放。

### 海厅 / 厝厅远景（程序生成图，无外部来源）

两张远景图由 `gen_far_views.py`（随工程一同提交，纯 numpy + Pillow）生成，不下载、不调用任何生成服务，因此不涉及授权。

| 文件 | 用途 | 生成方式 | 尺寸 |
|---|---|---|---|
| `FarSea_Sky.png` | 海厅北望《海天一线》，贴在一块 240×75 m 的无光照板上，板距北口 170 m | value noise 多层叠加：天空三段渐变（天顶深蓝 → 中段淡蓝 → 地平线米白）+ 成团云 + 地平线雾带；海面按"离开地平线的距离"算透视，三层正弦浪 + 颗粒；四座岛按 1.8 次幂的穹顶轮廓 + 噪声起伏压在地平线上 | 2048×640 |
| `Skywell_Sky.png` | 厝厅天井仰视的天顶，贴在洞口上方 3.5 m、12×12 m 的板上 | 以画面中心为天顶的径向渐变（中心深蓝、边缘偏暖薄雾）+ 两层云 + 中心提亮 | 1024×1024 |

为什么自己画而不是下载全景图：CC0 海景图要么带太阳与船只（和"闽北海岸阴天"对不上），要么是 8K 等距柱状投影（Unity 里得再切成天空盒，相机 far 只有 200 m）。自己画的两张可以按地平线高度、雾色、岛的疏密逐个参数调，改一句就能重出。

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
