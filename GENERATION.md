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

## 四、走廊挂展（竖幅画面，替换程序化纹样）

| 内容 | Prompt |
|---|---|
| 漳州木版年画 | traditional Zhangzhou Chinese New Year woodblock print, door god, bold red yellow green flat colors, folk art |
| 剪纸 | traditional Chinese papercut art, southern Fujian coastal motif fishing boat and waves, red paper on white |
| 漆线雕 | Chinese lacquer thread sculpture of dragon, gold and red lines on dark wood, Xiamen lacquerware craft |
| 侨批 | old overseas Chinese remittance letter, 1920s envelope with stamps and handwritten Chinese ink characters, aged paper |
| 海上航线图 | antique maritime navigation chart of maritime silk road from Quanzhou, aged parchment map with routes and islands |

## 五、远景（全景生成，海厅/山厅背景纵深）

- 山厅远景：mountainous landscape in western Fujian, layered green ridges with morning mist, terraced tea fields
- 海厅远景：open sea horizon at golden hour, calm water, distant sailboat silhouette, warm sky

---

## 执行顺序

1. 福船 + 土楼两条 3D 先走通全链（生成 → Blender → FBX → Unity → 截图对比）
2. 链路成立后再批量铺厅内文物
3. 贴图与挂展图可并行，替换 Surface/ArtPlate shader 的对应图案
4. 远景最后做，不阻塞主线
