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

---

## 2026-12-16 各厅整墙墙纸、过道统一与门套过渡

- 新增 `Assets/_Project/Art/Shader/HallWall.shader`：专供整墙墙纸的 Surface 材质。支持
  - `_Mapping=0` 世界坐标平铺（厝厅出砖入石、海厅蚵壳、走廊宣纸灰泥、按米算不拉伸）；
  - `_Mapping=1` 沿房间周长环绕展开（门厅/茶厅/尾厅长卷，按西→北→东→南顺时针，`_RepeatU=2` + `_MirrorU=1` 把接缝落在西南/东北角并以镜像连续过渡）；门楣、门洞两侧墙段共用同一周长坐标；
  - 墙脚样式：`_BaseStyle=0` 青石/花岗岩条石（22 cm 一层、74 cm 一块错缝）或 `1` 杉木板壁；加上压顶石/木线、压顶落影、3.2 m 深色木柱（`_PostSpacing=0` 可关，海厅关闭）、檐口压边；`_Saturation` 可压低高对比纹理饱和度。
- 新增 `Assets/Editor/HallWallpaper.cs`（`SceneBuilder.Build()` 末尾调用 `HallWallpaper.Apply(root)`）：
  - 门厅 `M_HallWall_Intro`（山海序长卷 + 0.80 m 青石墙脚）、茶厅 `M_HallWall_Tea`（茶垄云岚 + 0.95 m 杉木板壁）、厝厅 `M_HallWall_House`（出砖入石 2.65 m 平铺 + 0.55 m 花岗岩条石，`_Color=(0.82,0.78,0.74)`、`_Saturation=0.52` 压低对比）、海厅 `M_HallWall_Sea`（整厅蚵壳墙 2.85×2.75 m 平铺 + 0.34 m 条石压脚，无木柱）、尾厅 `M_HallWall_Finale`（山海回望长卷 + 0.80 m 青石墙脚）；
  - 走廊 6 段与出馆门斗 `M_HallWall_Corridor`（宣纸灰泥 3.6×2.8 m + 0.35 m 青石压脚）；所有原 `M_SurfWall` 墙块按厅替换，不叠局部板，不产生共面闪烁；
  - 海厅：`HallSeaWall.BuildWallSkins` 不再调用，`SeaWall/OysterPanel` 与 `OysterUpper` 改挂同一 `M_HallWall_Sea`，东斜墙及所有切角由墙块材质统一成蚵壳；
  - 10 道门套 `Portals/Portal_*`：门洞四边 18 cm 宽、0.38 m 深门套（向洞内收 2.5 cm 盖住洞壁断面，比墙厚两边各凸 4 cm），茶厅用深木 `M_PortalWood`（`#4A3728`），门厅/厝厅/海厅/尾厅/门斗用青石 `M_PortalStone`（`#6B706A`）。
- `SceneAudit.cs` 接受墙体使用 `ShanhaiBamin/HallWall`（地/顶仍须 `Surface`）；重建 `SceneBuilder.BuildBatch`、`SceneAudit.AuditBatch` 均通过（墙 65 / 地 25 / 顶 16）。
- 验收截图 4_Logs/diag/wall_*.png（18 张），已归档到 3_Submission/02_Screenshots/ 对应各厅及 07_过道/。

---

## 2026-12-16 各厅门楼与门扇重做（一厅一门）

- 新增 `Assets/Editor/HallDoors.cs`，并在 `HallWallpaper.Apply` 中将旧 10 道素门套替换为 `HallDoors.Build(museumRoot)`；门洞净宽约 2.74 m、全部无碰撞，门扇常开向内贴墙不挡路；所有门楼文字走 `LocalizedText.Attach`，中/英/双语三种语言可切。
- 门厅北门：青石条门框 + 白石柱脚 + 厅内侧石抱鼓一对 + 横披木格 + 宣纸木格心双门 + 暖白纸灯一对；因厅内已有馆名匾「山海八闽民俗馆」，不再另叠新匾。
- 茶厅南北门：杉木门框 + 竹青边条 + 门楣下卷起竹帘（圆柱竹帘、箍带、木托）+ 上格下板木格门 + 青石门槛 + 主匾「茶厅 / TEA HALL」与副匾「一叶山海 / LEAF, MOUNTAIN, SEA」+ 竹编吊灯一盏。
- 厝厅南门与东门：白石门框 + 烟炙红砖门垛（`Seamless_RedBrick.png`，世界平铺 2.2）+ 白石柱脚 / 柱帽 + 厅内侧白石抱鼓石一对 + 门簪一对 + 白石匾额「厝厅 / HOUSE HALL」+ 青绿彩绘梁与金线雀替 + 红褐灰瓦小檐（瓦棱圆柱檐口外挑）+ 深红棕厚木板门（铁箍、铜钉、铜铺首环）+ 红灯笼一对。
- 海厅西门与南门：花岗岩柱脚 + 红砖包边（`Seamless_RedBrick.png`）+ 蚵壳墙门垛（`Seamless_OysterWall.png`）+ 条石过梁 + 深褐旧木板门（铁箍、铁钉、铁环）+ 旧木铁框匾「海厅 / SEA HALL」+ 竹编暖光灯一对 + 门垛麻绳木浮球。
- 尾厅南北门：青石内框 + 浅木外框 + 浅木格扇门 + 主匾「尾厅 / FINALE HALL」+ 副匾「山尽见海　月满归舟 / SEA'S END · MOONLIT HOMECOMING」+ 门楣上方圆形月窗 + 宣纸灯一对。
- 出馆门斗北门：青石门框 + 厚木板门；出馆门斗南门重做为青石门框 / 门槛 / 过梁 + 关闭的深红棕厚木双扇门（竖板、铁箍、铜钉、铜环）+ 木底铜边「出　馆 / E X I T」匾 + 青瓦小门檐 + 两侧低亮壁灯，保留 `ExitSign` 供 `SceneAudit` 检查。
- 山厅南北门保留原石门框与厚木门，各补红灯笼一对。
- 共享材质落盘 `Assets/_Project/Materials/M_Door*.mat`；`SceneBuilder.BuildBatch` 与 `SceneAudit.AuditBatch` 均通过；验收截图 25 张（4_Logs/diag/door_*.png），22 张代表图归档到 `03_Submission/02_Screenshots/` 各厅目录。

---

## 2026-12-17 各厅、走廊与出馆门斗主题天花

- `HallWall.shader` 增加 `_Mapping=2` 天花模式（按世界 XZ 平面取 UV，可选 `_MirrorUV=1` 三角形波镜像平铺，贴图边界连续无接缝）与对应属性；`SceneAudit` 天花板统计同时接受 `ShanhaiBamin/HallWall` 材质。
- 新增 `Assets/Editor/HallCeilings.cs`（由 `HallWallpaper.Apply` 调用），共换 15 块顶面：门厅「宣纸水墨云山井格」、茶厅「暖金竹编席顶」、厝厅天井四周四块「木椽红瓦屋面内侧」（同一套世界坐标连续铺过四块板）、海厅「灰蓝风蚀旧船木板」、尾厅整张 14×12 m「水墨月夜云天」；6 段走廊与出馆门斗改为暖白宣纸灰泥平顶，与走廊留白墙面衔接。山厅保留「土楼天井天空顶」不动。
- 新增材质 `M_HallCeil_Intro/Tea/House/Sea/Finale/Corridor.mat`；贴图存于 `Assets/_Project/Art/Textures/Generated/Ceilings/`（5 张 1024×1024 JPEG，原创生成）。重建 `SceneBuilder.BuildBatch` 与 `SceneAudit.AuditBatch` 均通过；验收截图 8 张（4_Logs/diag/ceil_*.png），已归档到 `03_Submission/02_Screenshots/` 各厅与 07_过道。

---

## 2026-12-17 海厅观海廊与海天收口

- 新增 `Assets/Editor/HallSeaView.cs`：把海厅北面 11.6 × 7.5 m 的敞开缺口收成三开间「渡口观海廊」——两侧 1.2 m 宽蚵壳墩（条石墩脚 + 石帽）、两根 0.36 m 方石柱、条石过梁、红砖墙额封到天花、外挑 1.5 m 青瓦小檐、0.58 m 高条石矮栏（保留 `SeaEdgeCurb` 名称以过自检）、黑底金框「观海 / SEA VIEW」双语匾（`LocalizedText.Attach`）；另配檐下三盏暖光、匾额小射灯和北口冷色天光。
- 海面改用新 `Assets/_Project/Art/Shader/SeaWater.shader`（低对比缓浪 + 零星星光波斑 + 远处海雾过渡，保留 `_Color`/`_Glossiness` 兼容 `TideDirector` 退潮换色），`SeaPlane` 扩大到 400 × 120 m 并延伸到远景板脚下。
- `SeaBackdrop` 放大到 800 × 250 m（中心 y=3.85），地平线严格落在 -0.15 m 满潮水位；70° FOV 抬头或贴近栏边斜看都不再露板边。
- 潮汐绞盘从 x=32.8 右移到 x=33.55，落在观海廊右次间内（不挡中央海景、不穿石柱）；`HallPreview` 与 `DemoFilm` 相机/走位坐标同步更新。
- 重建、`SceneAudit.AuditBatch` 通过；验收截图 `04_Logs/diag/sea_portal_{center,far,out,right,up}.png` 已归档到 `03_Submission/02_Screenshots/04_海厅/`（`z4_seaview*.png`、`z4_tide.png`）。
