[Android 隱私權政策](https://mars-tw.github.io/rift-forge-3d/android-privacy.html) · [Google Play Games 介接原始碼](native/play-games/README.md)

# 鍛印師 Sigilsmith

Unity 6000.5.4f1 的離線單機動作遊戲。R8 為 1.4.0／build 6。程式代號仍是 Rift Forge（命名空間 `RiftForge`、Bundle ID `tw.mars.riftforge3d` 不變）；R8 起畫面與商店名稱改為「鍛印師」，英文 Sigilsmith。

操作循環：移動、讀取敵人紅圈、完美閃避接反擊、三段連擊與鍛造爆發；完美閃避留下最多三枚鍛印，爆發在舊落點造成遠端命中。波間可用碎片升級，或保留碎片直接前進。

R7 在波間鍛造加入可選委託：不接委託、相位反擊、終結連擊、鍛印命中。委託只計入造成實際生命下降的命中，完成後在波次收束時支付一次碎片；未完成不支付。委託選擇、進度與已結算獎勵有 checkpoint 邊界，舊 checkpoint 預設為不接委託。

R8 角色改由 Mecanim 播放 Quaternius 原作骨架動作：待機、依速度切換跑步、閃避翻滾、斬擊（命中幀對齊規則的出手時刻，揮空也播完）、受擊、死亡（播完才回收）、勝利。控制器由 `RiftForge.Editor.RiftAnimatorSetup.Build` 產生於 `Assets/_Project/Resources/Characters/Animation/`。

開啟專案後使用 `Assets/_Project/Scenes/Main.unity`。依賴版本在 `Packages/manifest.json`。開發建置入口為 `RiftForge.Editor.RiftDevelopmentBuild.Android`；需要含 Android SDK／NDK／OpenJDK 的 Unity 安裝，而且 Android 工具不接受含中文的專案路徑，請從 ASCII 路徑（例如指向本資料夾的 junction）開啟。

有界驗證（R8）：EditMode 125 項中 122 通過，3 項 JDK 偏好測試因 `Unity/Editors` 安裝缺 Android OpenJDK 而失敗；同一份專案在含完整 Android 模組的 `Unity/HubEditors` 安裝上 125／125 通過。PlayMode 43 項中 40 通過、0 失敗，3 項明確視覺／效能測試未執行。Android development APK 建置成功。以上都在 Null graphics 環境完成，不代表實際畫面品質、實機操作、p95、正式簽署、商店接受或整款遊戲 9 分驗收。

原創程式採 MIT。Quaternius 模型與動作採 CC0、Noto Sans TC 採 OFL；Unity 及其套件依各自條款。詳見 `CREDITS.md`。
