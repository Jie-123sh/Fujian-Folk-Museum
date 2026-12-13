# 前置配置清单（建仓库后 10 分钟内做完）

工程已经配到这里：XR 包已装、脚本已编译、`Main.unity` 已生成、Player 参数与输入系统已设好。
**还差四步，都在 GUI 里，合计约 10 分钟。**做完这四步，P0 的验收（能进 Play、能 Build 到 Quest）才算达成。

---

## 第 1 步：建 Git 仓库

在 `ShanhaiBamin/` 目录下执行：

```bash
git init
git lfs install
git add .gitignore .gitattributes
git commit -m "chore: Unity 工程骨架、XR 包与 LFS 规则"
git lfs track
```

最后一条应该打印出 `.gitattributes` 里注册的规则（`*.fbx`、`*.blend`、`*.png` 等）。如果什么都不打印，说明 LFS 没装上，先解决再继续。

---

## 第 2 步：启用 OpenXR（3 次点击）

> 已经脚本化：菜单 `Shanhai Bamin > A. 配 OpenXR 与 Android 设置`
> （批处理用 `ShanhaiBamin.EditorTools.XrSetup.ConfigureBatch`）。
> 下面三步是它内部做的事，想手工核对时照这个顺序点。

1. `Edit > Project Settings > XR Plug-in Management`
2. 切到顶部 **Android** 标签（小机器人图标），勾选 **OpenXR**
3. 点开左侧新出现的 **OpenXR** 子页，在 Interaction Profiles 里点 `+`，选 **Oculus Touch Controller Profile**

第 3 步不能漏。漏了的表现是：头显能进场景、能看到画面，但手柄完全没反应，射线也不出现——而且不会报错，只会让人以为是代码问题。

同一页往下找 **Meta Quest Support**，勾上（它在 Feature Groups 里）。

如果需要一并让 PC 上能跑（编辑器里戴 Quest Link 调试），把顶部切到 **Standalone** 标签再勾一遍 OpenXR。

---

## 第 3 步：生成 XR Origin（1 次菜单）

> 已经脚本化：菜单 `Shanhai Bamin > 8. 重建 XR Origin`，场景每次重建都会自动带上。
> 生成的是**设备型**（Device-based）rig，不是动作型——动作型依赖 Starter Assets
> 样例里的 "XRI Default Input Actions"，工程没导入样例时相机会不跟头、手柄全无输入，
> 而且不报错。

`GameObject > XR > XR Origin (VR)`

生成后：
- 把整个 rig 的 Position 设为出生点 `(0, 0, -3.2)`，与桌面 `PlayerPreview` 对齐
- rig 在场景里**默认关闭**，进 Play 由 `PlayerRigSwitcher` 按有无 XR 设备决定开哪一套；
  两套同时开会抢 MainCamera 标签、叠两个 AudioListener
- 场景里的 `PlayerPreview` 是桌面行走用的，不要删——没有头显时全靠它

生成的 rig 自带左右手控制器、射线、移动系统。**不要手改里面的输入绑定**，2.5.4 的默认绑定是能用的，改坏了很难查。

---

## 第 4 步：验证

1. 进 Play：应该看到雾（蓝绿色）、头顶一块半透明水面、脚下灰色地面。
2. 场景里选中 `Environment` 物体，Inspector 里拖 `Wetness` 滑杆从 1 到 0：雾应该变淡、水面下降、材质逐渐变亮变不那么"湿"。
3. `File > Build Settings > Android > Switch Platform`，然后 Build。APK 能装上头显、打开有画面，P0 就算过了。

第 2 条是这套框架的自检：滑杆动了但画面没变，说明 `_Wetness` 全局量没传下去，检查 `EnvironmentStateController` 是否在场景里、`WetnessProfile` 是否已赋。

---

## 已知坑（都是这台机器上踩过的）

| 现象 | 原因 | 处理 |
|---|---|---|
| 切 Android 后报 `PermissionsDemoBuildProcessor` 找不到方法 | GVR 遗留脚本 | 本项目不含 GVR，如果出现说明误装了旧包，删掉即可 |
| 手柄无输入 | OpenXR 缺 Oculus Touch Profile | 回第 2 步第 3 小步 |
| 画面过曝发白 | 材质落成默认 Standard 白 | 所有 renderer 的材质必须换成 `M_StoneWet` 这类用 `Wetness` shader 的材质 |
| 水面挡住人 | 水面 Plane 带了 Collider | `WaterPlane` 脚本已自动不带碰撞，手摆的 Plane 要删 Collider |
| Build 报 SDK 路径错误 | 2017 版 cmdline-tools 被 2022 拒收 | 本机已换成 `commandlinetools-win-9477386`，无需处理 |
