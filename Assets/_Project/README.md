# The Sunken Archive — 工程说明

CS423FZ 期末项目。Unity **2022.3.62f3c1**，Built-in 渲染管线，OpenXR + XR Interaction Toolkit 2.5.4。
目标设备：Meta Quest（Android / ARM64）。

---

## 一、建仓库时的一次性操作

仓库由你手动建。建好之后在工程根目录跑这几条，别漏 `git lfs install`，否则 `.gitattributes` 里的规则不生效，第一个 fbx 进库就再也瘦不下来。

```bash
git lfs install
git add .gitignore .gitattributes
git commit -m "chore: Unity 工程骨架与 LFS 规则"
git lfs track            # 确认通配规则已注册
```

`.gitignore` 已排除 `Library/`、`Temp/`、`Logs/`、`UserSettings/`、`*.csproj`、`*.sln`。第一次 commit 前用 `git status` 扫一眼，如果看见 `Library/` 说明 .gitignore 没生效。

---

## 二、目录约定

```
Assets/_Project/
  Art/
    A_Navigation/   # A 的展品：船钟、罗盘、六分仪、海图卷、单筒望远镜
    B_Cargo/        # B 的展品：双耳陶罐、木箱、丝绸卷、香料罐、钱币堆
    C_Captain/      # C 的展品：书桌、航海日志、墨水瓶与羽毛笔、怀表、酒瓶
    D_Crew/         # D 的展品：吊床、木碗、骰子、油灯、绳结
    Shader/         # 全馆唯一的材质 shader，只有 B 能改
  Materials/        # 材质资产，只有 B 能新增
  Prefabs/          # 展品 prefab
  Rooms/            # 六个空间的房间 prefab（各房间主人自己做）
  Scenes/           # Main.unity + 各人自测用场景
  Scripts/
    Core/           # 色板、工具、事件
    Environment/     # 水位系统
    Interaction/     # 检视、抓取、修复台
    Locomotion/      # 移动与传送
    UI/              # 手腕菜单、铭牌、购物篮
  UI/
  Audio/
  Resources/        # ScriptableObject 实例（WetnessProfile、Palette）
```

**下载来的资源统一放 `Assets/_Project/Art/Downloaded/`**，并在根目录 `SOURCES.md` 登记。评分细则明确要求 `All your sources should be listed (e.g. prefabs, models, scripts, etc.)`，这 5 分靠这份清单拿，别等写报告时才回忆。

---

## 三、三条硬规则

**1. `Main.unity` 只有一个人能改。**
其他人把自己的房间做成 prefab 放 `Rooms/`，由那个人拖进主场景。Unity 场景文件是 YAML，两个分支同时改同一个场景，冲突几乎无法手工解决——这是团队项目翻车率最高的一处，比代码冲突严重得多。

**2. 所有材质共用 `Art/Shader/Wetness.shader`，不许自己新建材质 shader。**
全馆的湿度表现由全局浮点 `_Wetness` 驱动。谁另写一个 shader，就会出现"水位退了但这件展品还在反光"的问题，而且肉眼很难定位。材质只在 `Materials/` 下新增，由 B 统一建。

**3. 每人每天在自己的 `我的工作.md` 里记一行**（日期 / 做了什么 / commit 号）。
报告里"成员贡献与分工"是 15 分，单项最高。事后回忆必漏。

---

## 四、每次提交前的检查

1. 能进 Play 模式，Console 无红字。
2. `git status` 里没有 `Library/`、`.vs/`、`*.csproj`。
3. 新增的展品有：碰撞体、正确的 pivot、正确的缩放（1 unit = 1 米）、`Wetness` 材质。
4. 新增的外来资源已登记进 `SOURCES.md`（名称 / 作者 / 链接 / 许可证）。

---

## 五、分支

- `main` 保持随时可打包。
- 个人分支 `feature/<名字>`，每周三 20:00 前合并。
- 合并冲突当天解决，不留过夜。

---

## 六、本机环境备忘

- 编辑器：`F:/DevProjects/Unity/2022.3.62f3c1/Editor/Unity.exe`
- Android 模块已装（NDK / SDK / OpenJDK 齐全），可出 APK。
- 命令行构建注意：中国版 Hub 的 `--headless` 参数不可用，模块需手动装；本项目模块已在位，无需再装。
- 工程路径含空格与中文，Android Gradle 构建已验证可用。
