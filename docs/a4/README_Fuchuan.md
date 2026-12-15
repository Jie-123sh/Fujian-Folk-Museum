# Z4_16 福船（1:2 复原）· 建模说明

`Assets/_Project/Art/Models/Sculta/Z4_16_Fuchuan.obj` + `.mtl`
生成脚本：`Tools/gen_fuchuan.py`（Blender 5.2 无头运行，全程序化，无下载模型）

## 1 判据对照

| 《生成任务》Z4_16 判据 | 实现 | 验证 |
|---|---|---|
| 尖底（V 形横剖） | 16 个站位的横剖按 `0.055 + 0.945·v^1.7` 收放，龙骨宽 5%，舷顶收足；龙骨线首尾上翘 | `Fuchuan_bow.png` 正对艏部可见 V 形 |
| 水密隔舱横板可见 | 6 道横板按剖面裁形（y = −0.42 / −0.12 / 0.18 / 0.48 / 0.78 / 1.08），左舷开长观察窗 + 甲板开口 | `Fuchuan_side.png`、`Fuchuan_hold.png` 可数出 6 道 |
| 船头朝海 | 船头在 −Y（导入后经 −90° X 旋转朝场景 +Z，即海厅开口方向） | 与 `TryBuildScultaModel` 的既有约定一致 |
| 桅杆、帆、舵 | 单桅 3.00 m、硬帆 1.22 m 高 5 道撑条、平衡舵 0.64 m 带两副铁件、艉楼带三窗与栏杆 | `Fuchuan_34.png` |
| 单件 ≤ 5k 三角面 | **3396 tris**（1768 面，v 1842） | Blender 实测 |
| 水密 / 闭合 | 船壳与隔舱板做 22 mm 壳厚，**非流形边 0** | bmesh `is_manifold` 全量检查 |
| 尺寸 | 龙骨长 3.100 m；含舵总长 3.286 m；最大宽 1.240 m（含帆桁）；总高 2.982 m；原点在底面中心、最低点 z = 0 | 顶点包围盒 |
| 单位与朝向 | 米、Z 轴向上 | 与 Z2_0x / Z3_0x 一致 |

## 2 主尺度

| 项 | 数值 |
|---|---|
| 龙骨长（艏艉柱之间） | 3.100 m |
| 型宽（舷顶） | 1.056 m |
| 型深（龙骨顶 → 舷顶） | 0.83 m（中剖） |
| 舷弧 | 艉 0.900 → 中 0.846 → 艏 1.070 |
| 桅高（甲板以上） | 2.15 m，桅顶 3.00 m |
| 帆 | 宽 1.20 m、高 1.22 m、鼓起 7 cm、撑条 5 道 |
| 舵 | 高 0.64 m、宽 0.22 m，艉柱后挂 |

## 3 材质分组（OBJ `usemtl`）

| 材质 | 用途 | 调色板色值 |
|---|---|---|
| `M_ArtHull` | 船壳列板、艏截面 | `#6B4A2F` |
| `M_ArtWood` | 甲板、隔舱板、艉楼、栏杆、舵、艏台 | `#5B3B24` |
| `M_ArtMast` | 桅、帆桁、撑条、舷顶列板、甲板横梁 | `#8A6A42` |
| `M_ArtSail` | 帆布、船眼白圈 | `#D8CCB2` |
| `M_ArtIron` | 索具、桅箍、舵铁、锚 | `#3A3A3C` |
| `M_ArtGlaze` | 艉楼窗、船眼瞳 | `#1F1B19` |

> 导入前需要在 `HallArtifacts.TeaModels.cs` 的 `TryMapScultaMaterial` 里补 `M_ArtHull / M_ArtMast / M_ArtSail` 三条映射（现在只认 Bamboo/Wood/Clay/Iron/IronDark/Glaze/Brick/Stone，缺这三条会回落到木色并打警告）。

## 4 造型取舍（可复现的边界）

1. **左舷观察窗**（y −0.55…1.00，船壳 v 0.42…0.86）与**甲板开口**（t 0.20…0.64）是为了"隔舱可见"这条判据开的；不开窗就是一条封闭的复原船，隔舱只剩甲板横梁。
2. **硬帆**（撑条帆）是福船的典型做法，不用软帆；帆面按 fz 做 7 cm 抛物线鼓起，避免一块平板。
3. 未做"十二帆位"的 12 个桅座刻痕——判据里没有，且会在 3.4k 面里挤掉形体的面数。
4. 船眼（龙目）贴在船壳外法线上，不在艏截面戳出来。

## 5 重建

```powershell
& "F:\SorfProject\2026-27\CS423FZ Designing for a Virtual Environment\_tools\blender\blender-5.2.2-windows-x64\blender.exe" `
  -b --python "02_Workspace\ShanhaiBamin\Tools\gen_fuchuan.py"
```

脚本一次跑完：建网格 → 壳体加厚（仅船壳与隔舱板）→ 落底 z=0 → 导 OBJ/MTL → 渲染 5 张预览（`docs/a4/Fuchuan_*.png`）。改尺寸只动文件头的 `B_TABLE / SH_TABLE / K_TABLE / T_STATIONS`。

## 6 接进场景还差什么

1. `TryMapScultaMaterial` 补三条材质映射（见上）。
2. `HallArtifacts.Far.cs` 的 `BuildHeroFuchuan` 开头加一条：`if (TryBuildScultaModel(root, "Z4_16_Fuchuan")) { …共用尾部（船台、射灯、铭牌、WireExhibit、摇橹 HandCrank）… ; return; }`，原图元版本留作 `else` 分支。
3. 重跑 `SceneBuilder` 批处理 + `SceneAudit`，确认船台 `Z4_16_Fuchuan` 的高度、射灯角度、`HandCrank`（摇橹）与接近触发器的位置仍对。