# R8 回報：改名「鍛印師 Sigilsmith」與角色真動畫

日期：2026-11-02。執行者：Claude Code（本機）。計畫：[OPTIM_PLAN_R8.md](OPTIM_PLAN_R8.md)。
本輪全程 `-batchmode -nographics`，沒有開 Editor 視窗、沒有渲染或截圖；沒有 commit、push 或呼叫商店 API。

## 1. 改名（EXECUTED／VERIFIED）

| 位置 | 舊 | 新 |
|---|---|---|
| `PlayerSettings.productName`（App 顯示名稱） | rift-forge-3d | Sigilsmith |
| `NativeExport.cs` 寫死名稱 | "Rift Forge 3D" | `NativeExport.ProductName` = "Sigilsmith" |
| 標題畫面標誌 | 裂隙鍛造 | 鍛印師 |
| 標題主按鈕 | 進入裂隙 | 開爐出戰 |
| 主線路線名 | 裂隙巡行 | 爐域巡守 |
| 波次橫幅（鍵值 → 顯示） | `RIFT N` → 裂隙 N | `WAVE N` → 爐關 N |
| 守門者波橫幅 | 最後裂隙 | 最終爐關 |
| 清場橫幅 | 裂隙已清除 | 爐域已淨空 |
| 勝利畫面 | 裂隙已封印 | 爐域已封印 |
| 鍛造畫面標題 | 裂隙鍛爐 | 波間鍛爐 |
| 暫停畫面 | 裂隙已暫停 | 戰鬥已暫停 |
| 路線劇情句 | 從第一道裂縫帶回碎片／裂隙學會了衝鋒／把這次鍛造留在裂隙裡 | 從第一座爐關帶回碎片／敵陣學會了衝鋒／把這次鍛造刻進印記裡 |
| 商店名稱（LISTING_ZH_TW） | 裂隙鍛造：相位留印 | 鍛印師：相位留印 |

- 指示中提到的英文標題（RIFT FORGE、FIGHT THE BREACH…、ENTER THE RIFT、FINAL RIFT • THE WARDEN）在目前程式裡已不存在，R5 已改成中文；本輪改的是 R5 之後實際顯示的中文用語，以及仍在用的內部鍵值 `RIFT N`。
- 沒有改的：命名空間 `RiftForge`、類別名、GameObject 名（如 `Rift Warden`）、Resources 路徑、PlayerPrefs 鍵值 `riftforge.*`、Bundle ID `tw.mars.riftforge3d`。這些玩家看不到，改了反而會讓既有存檔失效。
- 版本 1.3.1／build 5 → 1.4.0／build 6（ProjectSettings、NativeExport、RiftWindowsReleaseBuild、`native/build-config.json`）。`Assets/_Project/Scripts`、`native`、ProjectSettings 裡 grep `1.3.1` 已無結果。
- `ProjectSettings.asset` 和開工時相比只多 4 行差異（productName、bundleVersion、iPhone buildNumber、AndroidBundleVersionCode），維持 CRLF；`m_BuildTargetPlatformIcons` 與 `Assets/_Project/Art/AppIcon/` 沒動。APK 建置時 Unity 自動加入的 Android batching 區塊（3 行）已移除。
- 文件同步：`docs/store/LISTING_ZH_TW.md`（依 speak-human-tw mode 2 直接套用，8 處「原句／原因／改成什麼」寫在檔內）、`APP_REVIEW_NOTES_EN.md`（名稱與 開爐出戰 按鈕）、`DIFFERENTIATION.md`、`SHARED_ASSETS_AUDIT.md`、README、兩份 CREDITS。
- 副作用：Android／iOS 存檔依 Bundle ID 存放，不受影響。Windows 版 PlayerPrefs 的登錄位置跟著產品名稱走，所以 Windows 開發版的舊存檔不會自動帶過來。

## 2. 角色真動畫（EXECUTED；畫面 BLOCKED）

**動作來源**：用 batchmode Editor 腳本讀了四個 FBX 的 `ModelImporter.defaultClipAnimations`，每個都含 17 段 Quaternius 原作動作（Death 55 格、Idle 100、Roll 22、Run 21、SwordSlash 25、RecieveHit 15、Victory 45 等，24fps），四個模型的 23 根骨頭路徑也完全相同。證據在 `docs/evidence/r8/clip-probe-before.txt`。所以**沒有重新下載或用 Blender 重新匯出**，CREDITS 已補記這點。原本程式其實有一個 Legacy `Animation` 取樣器，但沒有 Animator 或狀態機。

**實作內容**
- `RiftCharacterImporter`：匯入方式從 Legacy 改成 Generic，每個模型用自己的 Avatar。clip 改成單純的動作名，Idle／Run 循環，其他動作只播一次。四個 `.fbx.meta` 因此重新序列化。
- `RiftAnimatorSetup.Build`（batchmode `-executeMethod`）產生 `Resources/Characters/Animation/RiftCharacter.controller`：
  - 狀態：Idle、Run、Roll、SwordSlash、RecieveHit、Death、Victory。
  - 參數：Speed、RunSpeed、SlashSpeed、RollSpeed、Slash／Roll／Hit trigger、Dead／Victory bool。
  - Idle 和 Run 依 Speed 0.4 切換。Death 排在 Any State 轉換的第一位。翻滾、斬擊、受擊都在 exitTime 1 才回 Idle，所以揮空也會播完。
  - Stalker、Lancer、Warden 各有一份 override controller，換上自己 FBX 裡的 clip。完整轉換表在 `docs/evidence/r8/animator-controller.txt`。
- 斬擊時間：右拳速度最快的格數是 SwordSlash 第 10／25 格，也就是 normalized 0.40，跟 R6 原本取樣用的 0.4 一致，已用 EditMode 測試鎖定。按下攻擊就進 SwordSlash，揮擊段的速度會調到讓 0.40 剛好落在規則原本的命中時刻（ResolveStrike，玩家 0.06～0.12 秒）。命中後的收招段播 0.31 秒。傷害仍然只在 ResolveStrike 發生。
- 玩家的接法：
  - 閃避會觸發 Roll，播 0.42 秒。
  - 受傷觸發 RecieveHit；斬擊還沒到命中幀時被打，會保留出手姿勢。
  - 敗北進 Death，勝利進 Victory，開新局回到 Idle，暫停時 `Animator.speed = 0`。
  - 劍改成每一幀跟著 `Fist.R` 骨頭（LateUpdate），由手臂動作帶著揮。
- 敵人的接法：
  - 追擊時是 Run。預警期間播 SwordSlash 的前段，落點那一刻正好到命中幀；收招播後段。Lancer 的後段疊在衝鋒上。
  - 被硬直時取消斬擊、改播受擊。
  - 死亡改成 Death 播完那一幀才 Destroy，原本固定 1.9 秒；另有 4 秒的安全上限。
- 已拿掉用整體位移、旋轉、縮放冒充動作的程式：
  - 玩家：呼吸縮放、閃避時的壓扁和 25° 前傾、走路上下起伏、移動前傾、終結技和爆發的整體旋轉、反擊時整體前衝、用 yaw 轉劍冒充揮砍。
  - 敵人：Body 的呼吸、蹲伏擠壓、受擊彈跳和前傾。
  - 另外刪掉沒有網格的 Leg L／Leg R 空節點。
  - 留下的只有敵人從地面升起的出場位移（屬於生成演出，不是動作），以及受擊時的材質閃爍。

**BLOCKED（等 GPU）**：劍的握持角度、斬擊和翻滾的實際觀感、三視圖、64px 辨識、亮度和飽和度閘門、before／after 截圖，都需要真的渲染才能看，本輪沒做，也沒有用合成圖代替。

## 3. 測試實跑（Unity 6000.5.4f1，-batchmode -nographics）

| 套件 | 開工基線 | R8 最終 | 說明 |
|---|---|---|---|
| EditMode（`Unity/Editors` 安裝） | 119：116 通過、3 失敗 | 125：122 通過、3 失敗 | 3 項失敗都是 `RiftDevelopmentBuildJdkTests`，原因是這個安裝沒有 `AndroidPlayer/OpenJDK`，開工時就已經失敗，與本輪改動無關 |
| EditMode（`Unity/HubEditors` 安裝，Android 模組完整） | — | 125：125 通過 | 同一份專案，透過 ASCII junction 開啟 |
| PlayMode（`Unity/Editors`） | 36：33 通過、0 失敗、3 略過 | 43：40 通過、0 失敗、3 略過 | 略過的是 3 項 Explicit 視覺／效能擷取（CaptureMobileStates、CaptureRunStates、MeasureCombatFrameTimes） |

和 R7 基線（EditMode 119 通過、PlayMode 30 通過加 3 項修正）相比：本機這次開工的 EditMode 只有 116，差的 3 項就是上面的 JDK 環境問題；PlayMode 原本那 3 項失敗在開工時已經全部通過。

新增測試共 13 項，全部通過：
- EditMode（`RiftR8RenameAndAnimatorTests`，6 項）：
  - Runtime 字串常值裡沒有「裂隙」「裂縫」「RIFT」；含 Rift 的字串只能出現在識別用途。
  - productName 和 exporter 都是 Sigilsmith，Bundle ID 沒變，版本號一致。
  - 四個模型都是 Generic、有有效 Avatar、七段 clip 齊全、Idle／Run 會循環。
  - 控制器的狀態、參數、Any State 轉換、exitTime 1 都符合設計。
  - 三份 override 都指向各自的 FBX。
  - 命中幀常數和 clip 實測的拳速峰值一致。
- PlayMode（`RiftR8AnimationPlayModeTests`，7 項）：
  - 玩家、Stalker、Lancer、Warden、初鍛練習對手都有 Animator 和控制器，七個狀態齊全、沒有 Legacy Animation，而且 Idle 會實際帶動骨頭。
  - 斬擊在命中前目標生命不變，命中時在 SwordSlash 狀態內。實測命中前一幀的 normalized 是 0.334；該幀渲染時會再前進約一格，60fps 下約 0.43。
  - 揮空不造成傷害，但仍會播到 0.978 才回到 Idle。
  - 劍的握點一直在 `Fist.R` 上，揮擊時劍尖移動 2.8 單位。
  - 閃避進 Roll，而且 rig 沒有縮放或傾斜；受擊進 RecieveHit；暫停時 Animator 停住；敗北進 Death；開新局回到 Idle。
  - 敵人死亡時 Death 播到 0.998 才回收。
  - 打完四波整局：畫面文字有「鍛印師」「開爐出戰」「爐關 2」「爐域已封印」，沒有任何 Rift／裂隙／裂縫，勝利時播 Victory。

為了配合改名，改了兩個舊測試，只換了比對的字串，判斷條件沒有放寬：
- `RiftMobilePlayModeTests`：「進入裂隙」改成「開爐出戰」、「裂隙已封印」改成「爐域已封印」。
- `RiftR4PlayModeTests`：橫幅鍵值「RIFT 2」改成「WAVE 2」。

`RiftStoreReviewTests` 原本呼叫 `SampleAt`／`ClipCount`，這兩個 API 已改成走 Animator，測試本身沒改，照樣通過。

結果檔：`docs/evidence/r8/editmode-final.xml`、`playmode-final.xml`、`editmode-hubeditors.xml`。

## 4. Android development APK（EXECUTED）

- 用指定的 `Unity/Editors` 執行檔建置：exit 1，因為這個安裝缺 OpenJDK／SDK／NDK（BLOCKED）。
- 改用同版本、模組齊全的 `Unity/HubEditors/6000.5.4f1`，但從中文路徑開專案：exit 1，Android 工具不接受非 ASCII 的專案路徑。
- 照 R6 的做法，透過既有 junction `C:\Users\digimkt\Desktop\RiftForgeBuild` 開同一份專案，入口 `RiftForge.Editor.RiftDevelopmentBuild.Android`，`-batchmode -nographics`：exit 0，花 312 秒，log 出現 `Build Finished, Result: Success.`。
- 產物 `Builds/Validation/RiftForge-dev.apk`：50,178,400 bytes，SHA-256 `8ec2e65f195ba97d1d54e368449d112b57e37f4ee725bd831657b5f2fef918f9`。
- aapt 讀回：`tw.mars.riftforge3d`、1.4.0／code 6、App 名稱在所有語系都是 Sigilsmith、min SDK 26／target SDK 36、arm64-v8a、debuggable。apksigner 驗證通過，用的是 Android Debug 憑證，不是正式簽章。
- 原本的 R6 APK 會擋住同名輸出，已改名成 `RiftForge-dev.R6-20261024.apk` 保留，沒有刪除。
- 沒有安裝到實機或啟動。摘要在 `docs/evidence/r8/apk-build.json`。

## 5. 本輪改動的檔案

修改（tracked）：
- Runtime：`Assets/_Project/Scripts/Runtime/RiftCharacter.cs`、`RiftEnemy.cs`、`RiftGame.cs`、`RiftGame.World.cs`、`RiftHud.cs`、`RiftHud.Mobile.cs`、`RiftProgress.cs`
- Editor：`Assets/_Project/Scripts/Editor/RiftCharacterImporter.cs`、`NativeExport.cs`、`RiftWindowsReleaseBuild.cs`
- 模型 meta：`Assets/_Project/Resources/Characters/{Sentinel,Stalker,Lancer,Warden}.fbx.meta`（改 Generic 匯入，已轉回 CRLF）
- 舊測試：`Assets/_Project/Tests/PlayMode/RiftMobilePlayModeTests.cs`、`RiftR4PlayModeTests.cs`
- 設定：`ProjectSettings/ProjectSettings.asset`（只有上述 4 行）、`native/build-config.json`
- 文件：`README.md`、`CREDITS.md`、`docs/store/CREDITS.md`

新增：
- `Assets/_Project/Scripts/Editor/RiftAnimatorSetup.cs`（含 .meta）
- `Assets/_Project/Resources/Characters/Animation/`：controller 1 份、override 3 份，各含 .meta；資料夾 `Animation.meta`
- `Assets/_Project/Tests/EditMode/RiftR8RenameAndAnimatorTests.cs`、`Assets/_Project/Tests/PlayMode/RiftR8AnimationPlayModeTests.cs`（各含 .meta）
- `docs/OPTIM_PLAN_R8.md`、`docs/CODEX_RESPONSE_R8.md`、`docs/evidence/r8/`（7 份）

以下檔案開工時就是 untracked，本輪有改內容：`docs/store/LISTING_ZH_TW.md`、`APP_REVIEW_NOTES_EN.md`、`DIFFERENTIATION.md`、`SHARED_ASSETS_AUDIT.md`。

已還原：`Assets/Settings/Mobile_RPAsset.asset`、`UniversalRenderPipelineGlobalSettings.asset`。這兩個是 Unity 建置時自動重寫 shader prefilter 旗標，內容與本輪無關，已用 `git checkout` 還原。

## 6. BLOCKED 與未完成

- **等 GPU**：實際畫面（劍的握持角度、動作觀感、三視圖、64px 辨識、亮度和飽和度閘門）、before／after 與三種視口截圖、p95 效能閘門。
- **Android 工具鏈**：指定的 `Unity/Editors` 安裝缺 Android OpenJDK／SDK／NDK，所以在這個安裝上 APK 建不起來、3 項 JDK 測試失敗。另外 Android 建置必須走 ASCII 路徑的 junction。本輪沒有安裝任何模組。
- **App 名稱沒有分語系**：裝置上所有語系都顯示 Sigilsmith，繁中系統不會顯示「鍛印師」。要做的話得另外加 Android `values-zh-rTW` 字串和 iOS `InfoPlist.strings`，本輪沒做。
- **沒同步的草稿**：`store-listing/zh-TW/draft.json`、`store-listing/assets/icons/ICON-CONCEPT-v1.md` 還寫著舊名。這兩個是開工前就存在的 untracked 檔，不在本輪指定範圍內，沒有動。
- 沒有實機安裝或操作、沒有正式簽章或 AAB、沒有上傳商店。改名能降低和《裂隙先鋒》撞名的風險，但不保證通過 Apple 4.3 審查。
- 依指示沒有 commit。Grok 對抗複審和總稽核尚未進行。

## 7. 清理

- 已刪除：臨時探測腳本 `R8ClipProbe.cs`（含 .meta）、Unity 測試結果與 log 暫存（共約 2.7 MB）、建置附帶的 `Sigilsmith_BurstDebugInformation_DoNotShip`（92 KB）。
- 只保留：最終 APK、`docs/evidence/r8/` 的最終測試 xml、建置摘要、探測結果與控制器報告。
- 秘密掃描 `sk-proj-…|sk-…` 排除 .git、node_modules、Library、Builds、Logs 後零命中。
