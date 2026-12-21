# CS423FZ — Shanhai Bamin VR Museum: Final Inspection Log

- **Date:** 2026-12-21 (Asia/Shanghai)
- **Repository:** <https://github.com/Jie-123sh/Fujian-Folk-Museum>
- **Audited revision:** `main` at `3db816f` — “Merge pull request #22: phone/map VR face-button input” (2026-12-20 16:45 UTC)
- **Fix branch:** the two fixes below are committed on `fix/panel-face-input-edge` (not yet merged into `main`), based on `3db816f`.
- **Unity:** 2022.3.62f3c1, batch mode (`D:\UnityEditor\2022.3.62f3c1\Editor\Unity.exe`)
- **Method:** the project’s own command-line checks from `README.md` (`SceneAudit`, `ShopSelfTest`, `TideSelfTest`, `CardPreview.AllBatch`), plus the auxiliary `AssetCheck`, `InteractionAudit` and `TextAudit` tools, and a review of the latest merged PR (#22).

## Overall result

**PASS** for every check that can run on this machine, after the two local fixes below. **No remaining blocking code defect was found.** The Android APK build and a Quest headset input test could not be verified on this machine/without hardware; see “Limitations”.

## Check results

| Check | Result | Evidence |
|---|---|---|
| `SceneAudit.AuditBatch` | **PASS** | 20 plinths; 19 artifacts; 19 grabbable; 3 crankable; 1 nameplate host; 2 hero pieces; 28 plates normal; 15 artifacts with proximity audio; 19 hover outlines; XR Origin present; player rig switcher wired; 4 phone/map panels with VR face buttons enabled. `[SceneAudit] 通过`. |
| `ShopSelfTest.RunBatch` | **PASS** | Basket insertion, total, duplicate prevention, checkout and return-to-home all asserted. `[ShopSelfTest] 通过`. |
| `TideSelfTest.RunBatch` | **PASS** | Full tide `-0.15`, half ebb `-0.60`, full ebb `-1.05`; wetness 1.00→0 monotonic. The log output was corrected (see Fix 2). |
| `CardPreview.AllBatch` (full subset includes scene rebuild + audit + walkthrough captures + card previews) | **PASS** | Run in a disposable copy because it rebuilds `Main.unity`; exit code 0; 83 screenshots generated; 114 signs in English and Bilingual modes, 0 untranslated, 0 bilingual fallback; 33 bilingual cards, tallest 1.84 m (< 2.0 m); 20 plinths rebuilt; `[SceneAudit] 通过`. |
| `AssetCheck.Run` | **PASS** | Noto Sans SC dynamic font loaded; 103 sampled Chinese characters renderable; 23 audio clips loaded (7 ambience + bell + 15 artifact clips); 5 seamless textures are 1024×1024 with Wrap=Repeat and Mipmap; no missing items. |
| `InteractionAudit.Run` | **PASS** | `LightSwitch=1`, `GazeInteractable=24`, `PlateInspector=20`, `GazePrompt=2`, plate-hosted interactions 20; switch controls 21 lights; switch/nameplate `onActivate` listeners are wired. |
| `TextAudit.Audit` | **Expected state** | 197 `Text` components, 0 `TextMesh`; 82 Chinese strings remain in English preview mode. `CHANGELOG.md` documents these 82 as intentional (title/artwork text and unavoidable bilingual references); HallPreview reports 0 untranslated signs and 0 fallback. |
| `AndroidBuild.BuildBatch` | **NOT VERIFIED** | On this machine Unity 2022.3.62f3c1 has only `windowsstandalonesupport`; the build stops with `Switching to Android: AndroidPlayer is disabled` and `[AndroidBuild] 切平台失败，检查 Android 模块是否装好`. This is an environment limitation, not a demonstrated code failure. |
| Quest headset input | **NOT VERIFIED** | No headset connected. The input code was reviewed and the SceneAudit wiring check passes, but the new X/Y/B/A face-button behaviour still needs a physical-device smoke test. |

## Bugs found and fixed locally

### Fix 1 — VR face buttons were level-triggered (PR #22)

`ControllerPanelInput` returned the **current held state** of X/Y/B/A. Since `PhonePanel.Update` and `MapPanel.Update` are called every frame, holding left X (phone) or right A (map) would call `Toggle()` every frame, and holding Y/B while the phone was open would call `Step()` every frame. The result would be rapid open/close flicker or uncontrollable page skipping on the headset.

Changed files:

- `Assets/_Project/Scripts/UI/ControllerPanelInput.cs` — replaced the raw-state getters with `*Pressed(ref bool wasDown)` methods that perform rising-edge detection.
- `Assets/_Project/Scripts/UI/PhonePanel.cs` — added per-component previous-button state; toggle and paging now use the edge methods. Both keyboard and controller state are polled so keyboard input does not suppress the edge-state update.
- `Assets/_Project/Scripts/UI/MapPanel.cs` — added per-component previous-button state and uses the edge method.

This compiles and the scene audit passes. A physical Quest smoke test should confirm: X toggles the phone exactly once per press, A toggles the map once per press, and Y/B advance one entry per press.

### Fix 2 — `TideSelfTest` printed the wrong ebb value

`TideSelfTest` restored the tide to full (−0.15) before formatting the result string, so the “full ebb” figure was printed as `−0.15`. The assertions themselves already checked `−1.05` correctly, so this was a reporting bug only.

Changed file:

- `Assets/Editor/TideSelfTest.cs` — capture `ebbY` before resetting and use it in the log. The log now reads: full tide −0.15 / half ebb −0.60 / full ebb −1.05.

## Limitations and recommended follow-ups

1. **Build and headset verification:** install Android Build Support for Unity 2022.3.62f3c1 (or build on a machine that has it), build the APK, and run the headset smoke test. In particular, verify the new face-button edge fix on the Quest.
2. **Known project TODOs:** `CHANGELOG.md` still records “头显实测待做” and “工程报告（5–8 页 PDF）尚未撰写”. These are project-process items, not code defects.
3. **Test coverage gap:** `AssetCheck` does not include `music_a`, `music_b`, `music_c`; adding them to the clip list (or checking `MusicDirector.tracks` in `SceneAudit`) would cover missing/stale music assets.
4. **Path consistency:** `README.md` describes the APK output as `03_Submission/package/`, while `AndroidBuild.cs` targets `../../../03_Submission/to_submit/Group/ShanhaiBamin.apk`. Confirm the intended final-delivery path and align the docs/code before packaging.
5. **Generated-scene churn:** running `SceneBuilder.BuildBatch` in a disposable copy re-serialized `Main.unity` with a large diff while still passing all checks. This is expected for a generated scene, but avoid mixing an unintentional scene rebuild into a code-only commit.

## Raw logs

The raw Unity logs (under `final_logs/`) and the 83 latest screenshots were kept in the QA package on the checking machine and are not included in this repository; this repository contains the summary only. The log filenames are:

- `scene_audit_final.log`
- `shop_selftest_final.log`
- `tide_selftest_final.log`
- `asset_check_final.log`
- `interaction_audit_final.log`
- `text_audit_final.log`
- `card_preview_all_final.log`
- `android_build_environment_blocked.log`

The 83 latest screenshots are in the QA package's `03_Submission\screenshots\` directory.
