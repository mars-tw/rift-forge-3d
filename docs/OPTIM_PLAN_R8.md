# OPTIM_PLAN R8：改名「鍛印師 Sigilsmith」與角色真動畫

日期：2026-11-02。執行者：Claude Code（本機）。狀態詞彙：PREPARED／EXECUTED／VERIFIED／BLOCKED。
依 `game-optimization-round` skill 八大面向與固定品質閘門產出；本輪範圍以面向 #4 人物、#7 腳色樣子、#8 動作流暢度與商店差異化為主，其餘面向列出本輪是否觸及。

## 環境限制（本輪硬性條件）

- 顯示卡由影片產線使用：Unity 一律 `-batchmode -nographics`，Blender 一律 `-b`。不開 Editor 視窗、不渲染、不截圖。需要真實畫面的驗收一律標 BLOCKED（等 GPU），不以合成圖代替。
- 不 commit、不 push、不呼叫商店 API、不讀 `.secrets`。
- 不動 `Assets/_Project/Art/AppIcon/` 與 `ProjectSettings.asset` 的 `m_BuildTargetPlatformIcons`；`ProjectSettings.asset` 保持 CRLF。
- 不刪除或放寬既有測試；改到的舊測試逐條在 CODEX_RESPONSE_R8 說明。

## A. 改名（商店差異化，避免與「裂隙先鋒 Crackveil Vanguard」被判重複）

| # | 項目 | 驗收方式 |
|---|---|---|
| A1 | `PlayerSettings.productName` 改為 `Sigilsmith`（ASCII，避免各平台建置路徑與 Gradle 問題）；`NativeExport.cs` 寫死的 `"Rift Forge 3D"` 改為 `"Sigilsmith"` | grep `ProjectSettings.asset`、`NativeExport.cs`；APK 建置成功 |
| A2 | 標題畫面：`裂隙鍛造` → `鍛印師`，主按鈕 `進入裂隙` → `開爐出戰` | 新 PlayMode 測試讀 HUD 全部 Text |
| A3 | HUD／橫幅／路線名／劇情句中的 `裂隙`、`裂縫`、`RIFT` 全部換成鍛印用語，並列對照表 | 新 EditMode 測試掃 Runtime 原始碼字串常值；新 PlayMode 測試跑完整流程掃畫面文字 |
| A4 | 程式識別字、命名空間、GameObject 名、Bundle ID `tw.mars.riftforge3d`、PlayerPrefs key 不改 | grep 前後比對 |
| A5 | `docs/store/LISTING_ZH_TW.md` 換新名稱與新用語，依 speak-human-tw（mode 2）直接套用並附「原句／原因／改成什麼」 | 文件內校對表 |
| A6 | 其他面向玩家或審查者的文件（`APP_REVIEW_NOTES_EN.md` 按鈕名、README 標題）同步新名稱 | grep |
| A7 | 版本 1.3.1／build 5 → 1.4.0／build 6（ProjectSettings、NativeExport、RiftWindowsReleaseBuild、native/build-config.json），grep 舊版號歸零 | grep |

## B. 角色真動畫（Animator 化）

| # | 項目 | 驗收方式 |
|---|---|---|
| B1 | 先用 batchmode Editor 腳本讀四個 FBX 的 `ModelImporter.defaultClipAnimations`，確認是否含動作 | 證據 `docs/evidence/r8/clip-probe-before.txt` |
| B2 | 若含動作：不重新下載；若不含：下載 Quaternius CC0 原檔到新空資料夾、Blender `-b` 重新匯出並記入 CREDITS | 證據檔＋CREDITS |
| B3 | 匯入器從 Legacy 改 Generic（每個 FBX 自建 Avatar），clip 改名為純動作名，Idle／Run 循環 | 新 EditMode 測試讀 ModelImporter |
| B4 | 以 Editor 腳本建 `RiftCharacter.controller`：Idle、Run（依 Speed 參數）、Roll、SwordSlash、RecieveHit、Death、Victory；Stalker／Warden 用 AnimatorOverrideController 換成各自 FBX 的 clip | 新 EditMode 測試讀控制器狀態、參數與轉換 |
| B5 | 斬擊：按下即進 SwordSlash，揮擊段速度對齊遊戲既有命中時刻（clip 拳速峰值 normalized 0.40 = 命中幀），傷害仍只在 ResolveStrike 生效；揮空同樣播到結束 | PlayMode：命中前生命不變、命中時 clip 在 0.40 附近、揮空仍播完 |
| B6 | 閃避觸發 Roll；受擊觸發 RecieveHit；玩家敗北進 Death；勝利進 Victory；重開回 Idle | PlayMode 測試 |
| B7 | 敵人：追擊用 Run、預警到落點走 SwordSlash 前段、收招走後段、受擊、死亡 Death 播完才 Destroy（不再固定 1.9 秒） | PlayMode：死亡期間物件存在且在 Death 狀態，播完後回收 |
| B8 | 移除以整體縮放／傾斜冒充動作的程式（玩家 squash、呼吸縮放、bob、閃避傾斜；敵人 Body 擠壓與傾斜） | 程式差異；PlayMode 檢查 rig／Body scale 保持 1 |
| B9 | 劍掛到 `Fist.R` 骨頭，跟著手臂動作揮；原本以 yaw 旋轉劍軸冒充揮砍的程式移除 | PlayMode：SwordSlash 期間劍尖世界位置隨骨架移動 |
| B10 | 暫停時 Animator 停住 | PlayMode |

## C. 測試與建置

| # | 項目 | 驗收方式 |
|---|---|---|
| C1 | 基線：改動前先實跑 EditMode／PlayMode，記錄數字 | xml 結果 |
| C2 | 新增 EditMode：玩家字串不含 Rift／裂隙／RIFT；控制器狀態；匯入設定；命中幀常數與 clip 實測一致 | 實跑 |
| C3 | 新增 PlayMode：每條角色生成路徑（玩家、追擊者、衝鋒者、守門者、初鍛練習對手）都有 Animator 與控制器；斬擊命中時機；閃避 Roll；死亡回收；整局畫面文字 | 實跑 |
| C4 | 既有測試全跑，回報實際通過／失敗／略過；R7 基線 EditMode 119、PlayMode 30＋3 | xml 結果存 `docs/evidence/r8/` |
| C5 | `RiftForge.Editor.RiftDevelopmentBuild.Android` 以 batchmode nographics 建 development APK | exit code、檔案大小、SHA-256 |

## D. 八大面向與品質閘門對照

| 面向／閘門 | 本輪處理 |
|---|---|
| 1 美術 | 不換模型；保留 Quaternius CC0 與既有材質。新圖示不動 |
| 2 按鈕 | 主按鈕文字變短（開爐出戰），沿用既有 viewport 可達性測試 |
| 3 選單 | 無結構變更，沿用既有測試 |
| 4 人物／7 腳色樣子 | 三視圖、64px 辨識、亮度飽和度閘門需要真實渲染：BLOCKED（等 GPU） |
| 5 地圖 | 本輪不動 |
| 6 技能 | 斬擊與閃避回饋改由骨架動作承擔；特效與音效沿用 |
| 8 動作流暢度 | 本輪主項（B 區） |
| 效能 p95 | 需要實機或有 GPU 的量測：BLOCKED |
| before／after 截圖 | 需要渲染：BLOCKED |
| 秘密掃描 | 跑 `grep -rniE "sk-proj-[A-Za-z0-9_-]{20}|sk-[a-z0-9]{40}"` |
| commit | 依本輪指示不 commit |

## E. 清理

- 刪除臨時探測腳本與 Unity 測試暫存；`docs/evidence/r8/` 只留最終一份測試 xml、log 摘要與探測結果。
- 既有 `Builds/Validation/RiftForge-dev.apk`（R6，2026-10-24）會擋住同名輸出：改名保留為 `RiftForge-dev.R6-20261024.apk`，不刪他人產物。
