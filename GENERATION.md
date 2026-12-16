# AI 素材生成清单（待采用）

> **12/13 夜更新**：`sculta` 参数化建模通道已接入并验证（建盏样板 386 顶点 / 水密 / 120×70 mm）。几何规整的器物（船、楼、笼、筛、碗、箱、脊、砖）改走 Sculta，本文档只剩**有机曲面**与**贴图 / 画芯 / 远景**需要 AI 生成。分工与做法见 `01_Docs/README_生成任务.md` 第十节。

**通道优先级（2026-12-13 用户定）**：⓪ Sculta 参数化（几何件，水密可控，落 `Assets/_Project/Art/Models/Sculta/`）→ ① Blender 素材库（Sketchfab / Poly Pizza，免费，确认 CC0 许可）→ ② WorkBuddy 3D 通道（腾讯混元，直接出 OBJ/FBX 落 `Assets/_Project/Art/Models/Generated/`）→ ③ MCP for Blender Premium（未激活，license key 制）。

**进度**：渔网已由通道② 生成完毕（2026-12-13，40 credits，形准可用，待减面），见 `Assets/_Project/Art/Models/Generated/`。其余条目按下表逐条生成。

用途：若决定给展厅换真素材，按下表逐条生成。**表内素材除渔网外尚未采用**，采用的会在 SOURCES.md 登记；未采用的条目不进提交包。

统一约定：

- 3D 统一加后缀：`museum artifact, clean topology, low-poly game asset, PBR materials, neutral background, single object`
- 贴图统一加：`seamless, tileable, flat lighting, top-down`，出图 1024×1024 起
- 挂展为竖幅画面，出图 1024×1536 起
- 3D 链路：生成 → Blender 清理（低面、合并、去高模细节）→ 导 FBX → Unity 挂材质 → 截图对比。Quest 目标平台对面数敏感，清理不过关不进场景

---

## 一、主角大件（优先级最高，先跑通链路再批量）

| 条目 | Prompt（3D） |
|---|---|
| 福船（1:2 主角） | traditional Chinese Fujian sailing junk boat, 3-masted wooden merchant ship from Ming dynasty, red hull with white sail, upturned stern, weathered wood planks |
| 土楼剖面 | Fujian Tulou round earthen fortress building, cutaway cross-section showing 3 floors of wooden rooms around central courtyard, rammed earth grey-brown wall, dark tiled roof |

## 二、厅内文物（按厅分组）

| 厅 | 文物 → Prompt 主体 |
|---|---|
| 山厅 | 夯杵：wooden earth-ramming pestle tool；擂茶钵：ceramic mortar bowl with long wooden pestle, Hakka tea grinding set；客家蓝衫：traditional Hakka dark indigo blue women's jacket garment；族谱箱：antique wooden genealogy book chest with lock；竹编谷箩：handwoven bamboo grain basket, wide shallow round |
| 茶厅 | 焙茶笼：bamboo tea roasting cage basket；茶筛：round bamboo tea sifting sieve；建盏：black glazed Song dynasty Jian ware tea bowl with hare's fur streaks；炒茶锅：deep round iron tea roasting wok pan, dark patina；竹焙篓：tall bamboo tea drying basket |
| 厝厅 | 燕尾脊构件：swallowtail ridge roof tile ornament, upturned forked ends, glazed ceramic；红砖：traditional Minnan red brick block；石狮：small Chinese guardian lion stone sculpture, southern Fujian style；木雕门神：carved wooden door god panel relief, red and gold paint；天井石：carved stone well grating slab |
| 海厅 | 送王船模型：ornate wooden king boat model for Wangchuan burning ritual, decorated with lanterns and flags；渔网：old fishing net with wooden floats and lead weights；妈祖像：Mazu sea goddess statue seated, red robe, ornate headdress, gilded wood carving；蟳埔女头饰：Xunpu woman floral headdress, fresh flower crown with hairpin comb |

可跳过项：夯杵、红砖、天井石这类方/简单体保留现有 Primitive 即可，优先换「有形必像」的船、土楼、妈祖、石狮。

## 三、贴图（图像生成 → Unity `_MainTex`）

| 用途 | Prompt |
|---|---|
| 红砖墙 | seamless texture of southern Fujian red brick wall, raked brick pattern with white mortar joints, weathered |
| 夯土墙 | seamless texture of rammed earth wall, horizontal layer lines, grey-yellow earthen tone |
| 木纹 | seamless dark weathered wood plank texture, ship deck planks |
| 海面 | seamless ocean water surface texture, deep blue-green, subtle wave ripples |
| 红方砖（厝厅地面备选） | seamless red square floor tiles texture, Ming dynasty Minnan style, worn surface |

## 四、走廊挂展（竖幅画面）——**12/14 晚已采用，8 幅全部落地**

原表是五条待生成的条目。实际做的时候改了三条，原因是原 prompt 会直接踩到 AI 的短板：

| 内容 | 原 prompt 的问题 | 实际做法 |
|---|---|---|
| 漳州木版年画 | 可用 | 一对门神并立，明确"两幅竖条拼一图"，套色压到红/石绿/赭黄三色 |
| 土楼内景（原剪纸） | 原剪纸·围屋窗花太抽象，观众希望「有土楼的山厅」墙上有身临其境的内景 | 换成**圆形土楼天井内景**纸本水彩：站在天井仰望三四层木廊、红灯笼、晾衣、祖堂与圆形天窗（`CorrArt_C1_02_TulouInterior.jpg`，1024×1466） |
| 漆线雕 | 可用，但没写"浮雕感" | 明写 `gold threads raised and glossy in relief like thick wire`，否则出成平面金龙画 |
| 侨批 | 原写"handwritten Chinese ink characters"，AI 会写字且写错；第一版还生成了带 `REPUBLIC OF CHINA` 的邮票 | 改成**遗书体笔迹**（`fluid and illegible`），明禁 `no Latin letters / no postage stamps`，重做一版 |
| 海上航线图 | 可用 | 加"罗盘 + 波涛边饰 + 朱红虚线航路"，让它在远处也读得出是海图 |

另外补了两条原表没有的：**族谱世系图**（`_Pattern 5` 的位置）与**岩茶焙火工序图**。
后者原本要"十一道工序画成一卷"，竖幅放不下横卷，改成**立轴分三段**——
上段炭炉焙笼、中段三只大焙笼翻茶、下段桌上拣茶，远处也读得出"这是做茶的一串活"。

八条统一后缀（这是整批风格能对齐的原因）：

- 纸本 / 绢本淡彩，矿物色只有赭石、朱砂、墨、淡青
- `flat frontal view, artwork fills the entire frame edge to edge`
- `no picture frame, no wall, no shadow, no perspective distortion`
  —— 框和射灯是场景里的实物，图里再画一个框就重了
- `no legible text, no letters, no numerals, no signature, no watermark`
  —— 中文由 AI 写必错，字一律画成不可辨的笔迹
- 出图 1024×1536；生成器右下角自带水印，统一裁掉底部 70 px 后为 1024×1466

落地与接入见 `SOURCES.md`「走廊挂展画芯 8 幅」一节；着色器侧是
`ArtPlate.shader` 新增的 `_PlateTex` / `_UsePlate`，画芯板 0.78×1.117 正好等于 1024:1466。
验收用 `Shanhai Bamin/Lab/画芯单件出图`（`Assets/Editor/ArtLab.cs`），8 幅逐一正视——
斜着的走廊机位看不出贴图有没有倒。

## 五、远景（全景生成，海厅/山厅背景纵深）

- 山厅远景：mountainous landscape in western Fujian, layered green ridges with morning mist, terraced tea fields
- 海厅远景：open sea horizon at golden hour, calm water, distant sailboat silhouette, warm sky

---

## 执行顺序

1. 福船 + 土楼两条 3D 先走通全链（生成 → Blender → FBX → Unity → 截图对比）
2. 链路成立后再批量铺厅内文物
3. 贴图与挂展图可并行，替换 Surface/ArtPlate shader 的对应图案
4. 远景最后做，不阻塞主线


---

## 2026-12-16 山厅圆墙环绕壁画

- 山厅（圆形，半径 6 m，周长约 37.7 m）由 24 段白灰薄板改为整圈土楼内景壁画：单张长卷 RoundWall_TulouPanorama.jpg（Art/Textures/Murals/，3564×636，≈5.8:1 对应 37.7 m × 6.5 m，横向像素比与竖向一致不拉伸），沿柱面 UV 绕一周；首尾 140 px 交叉融合，接缝与融合带都藏在正北门洞一侧，顶缘压暗成暖色檐影与木顶相接。
- 材质 M_Z1_RoundMural.mat（ShanhaiBamin/Mural，吃实时灯光 + 轻微自发光 + _AmbientTint）；网格 Art/Meshes/Wall_Round_Mural.asset（144 段，南北门洞 3.4 m 以下留空，门楣以上同一张画不断开）。
- 室内 8 张截图见  4_Logs/diag/mural_*.png，归档在  3_Submission/02_Screenshots/01_山厅/z1_mural_*.png。

---

## 2026-12-16 山厅天井天空顶与土楼木门

- 天花板：原平顶 Cube 的 MeshRenderer 停用（保留碰撞），改为圆盘网格 Art/Meshes/Ceiling_Round_Skywell.asset（半径 6.3，向上 12 mm 贴于圆顶内侧，法线朝下），材质 M_Z1_SkyCeiling.mat（Mural，轻微自发光）贴 RoundCeiling_Skywell.jpg（1264×1264 土楼天井仰视：蓝天白云 + 一圈灰瓦檐口木椽）。环墙壁画顶缘同步压深成暖褐檐影（贴图参数 topMin 0.36 / topWarm 0.55），与天井瓦檐衔接。吊灯在天井图上呈剪影。
- 南（回门厅）/北（往茶厅）两处门洞各建一座闽西土楼式木门（Assets/Editor/HallMountainDecor.cs，随 SceneBuilder 重建）：石门枕、石门柱、石门过梁与压顶、石门槛；两扇向内敞开的深红褐厚木门扇（竖板拼缝、芯板、两道铁箍、铜钉、铺首铜盘与圆环 Z1_DoorRing）；门楣黑底铜边木匾「山厅」，文字走 LocalizedLabel，随语言切换显示「山厅 / MOUNTAIN HALL / 中英双语」。
- 验证截图见 4_Logs/diag/z1new_*.png，归档在 3_Submission/02_Screenshots/01_山厅/。

---

## 2026-12-16 海厅船材与海图挂件重塑

- 反馈「太简陋了，完全看不出是什么」的西北斜墙/西墙挂件重做（Assets/Editor/HallSeaDecor.cs）：
  - 旧舵：舵杆 + 上窄下宽梯形拼板舵板（新网格 SeaDecor_RudderBlade，木纹贴图）+ 三道铁箍与铜钉 + 斜向右上伸出的舵柄与圆头 + 顶部铁环麻绳挂木钉；补黑底金边铭牌「旧舵 / OLD RUDDER」。
  - 罗盘：木背板（48 段圆盘）+ 程序化罗盘盘面（LuopanFace.png：24 山刻度、八卦爻、朱点、天池）+ 黄铜双圈 + 立体朱红指针 + 吊环绳钉；铭牌「罗盘 / COMPASS」。
  - 海图卷：三卷横放海图叠于木架（卷纸 + 螺旋卷口端面 ScrollEnd.png + 两端伸出的木轴圆头 + 朱红丝带与铜印），铭牌「海图 / SEA CHARTS」。
  - 木桶：车木桶身（木纹 UV）、两道铁箍、桶口内沿与水面；搁板 + 船钉盒（开盖、铁/铜钉、铜牌「船钉 / NAILS」）。
  - 桅灯重做：墙上木托板 + 铁支臂 + 吊环 + 铜底座 + 发光琥珀灯罩（自发光 HDR）+ 四根铁笼条与上下铁环 + 锥形铁帽；并修正 GearLamp 原 z=-0.24 埋在墙里的问题（改 +0.26，之前只剩光晕）。
  - 新增程序化贴图 LuopanFace.png / ScrollEnd.png / SeaDecor_WoodGrainV.png / SeaDecor_WoodGrainH.png 与材质 M_SeaLuopanFace / M_SeaScrollEnd / M_SeaWoodGrainV/H / M_SeaBrass 等；Lathe 增加环绕 UV。
- 截图 4_Logs/diag/seadecor_*.png，归档至 3_Submission/02_Screenshots/04_海厅/。
