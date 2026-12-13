# A2 茶厅五件 · Unity 实机截图与验证

这五件的几何在 Blender 里按 5k 面预算生成，导出 Sculta 通道约定的 Z-up OBJ，
进 Unity 后 `HallArtifacts.TryBuildScultaModel` 实例化、绕 X 转 −90°、底面落在台面 +2 mm。

截图由 `Unity 2022.3.62f3c1` 的 batchmode 直接 `Camera.Render()` 出图（这五件所在展台的射灯
临时降到 18%、玻璃罩临时隐藏，只为看清器物；总览两张保留原样），不是 Blender 渲染图。

| 图 | 内容 |
| --- | --- |
| `00_Overview.png` | 茶厅南门内视角，两排展柜与五件器物 |
| `01_Aisle.png` | 厅内通道侧视 |
| `Artifact_TeaRoaster.png` | Z2_06 焙茶笼 |
| `Artifact_TeaSieve.png` | Z2_07 茶筛 |
| `Artifact_JianBowl.png` | Z2_08 建盏 |
| `Artifact_TeaFryingPan.png` | Z2_09 炒茶锅 |
| `Artifact_TeaBasket.png` | Z2_10 竹焙篓 |

## 面数（Unity 三角面，均 < 5k）

| 展品 | 三角面 |
| --- | --- |
| Z2_06 焙茶笼 | 2148 |
| Z2_07 茶筛 | 1944 |
| Z2_08 建盏 | 1440 |
| Z2_09 炒茶锅 | 1584 |
| Z2_10 竹焙篓 | 2556 |

## 本次一并修掉的两个问题

1. **多子网格材质被压成一个颜色**。OBJ 里一件器物有多段 `usemtl`（竹 / 木 / 铁 / 陶），
   导入后是一个网格的多个子网格；原实现把整件的每个子网格都套同一个材质，表现是
   焙茶笼整件发黄、炒茶锅内壁没有炭色。现在按 `renderer.sharedMaterials[i]` 逐个映射回
   `M_Art*` 调色板，构建日志会打印每件的映射结果（`Z2_09 → M_ArtIron/M_ArtIronDark/M_ArtWood`）。
2. **器物埋进台体 15 cm**。`SceneBuilder.BuildSinglePlinth` 在 12/13 晚把台体抬到 1.1 m、
   台面 y=1.1，但 `HallArtifacts.PlinthTop` 还停在 0.95。于是 20 件器物全部下沉 15 cm：
   薄的茶筛（9 cm）、建盏（12 cm）整个埋进台面，展柜里是空的；高件只是露头。
   已把 `PlinthTop` 改为 1.10，与实际台面一致。

## 手动验证方式

Unity 2022.3.62f3c1 打开工程 → 菜单「Museum/重建场景」（或 `SceneBuilder.Build`）→
打开 `Assets/_Project/Scenes/Main.unity` → 走进茶厅（z≈34 一段）确认：

- 五件都在玻璃罩内、贴着台面，没有悬空或埋入；
- 焙茶笼的盖沿盖住笼身（竹片不再从盖边戳出）；
- 炒茶锅锅底与台面贴合（之前飘 12 mm）；
- 走近弹卡片、F/G 键的转笼与筛分交互照旧。
