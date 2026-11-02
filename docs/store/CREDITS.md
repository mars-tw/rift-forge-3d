# 來源與授權

- Quaternius，Ultimate Animated Character Pack（2019-11）：Knight_Male、Zombie_Male、Viking_Male 原始 Blend 與骨架動作。官方來源：https://quaternius.com/packs/ultimatedanimatedcharacter 。CC0 1.0；隨附原文：`Assets/_Project/Resources/Characters/CC0-LICENSE.txt`。本輪 Blender 重設材質並輸出 Sentinel／Stalker／Lancer／Warden，衍生檔 SHA-256 與來源 ID 見 `asset-manifest.json`。R8（2026-11-02）：待機、跑步、翻滾、斬擊、受擊、死亡、勝利七段動作直接取自上述 FBX 內原作者的骨架動作（以 ModelImporter.defaultClipAnimations 確認，證據 `docs/evidence/r8/clip-probe-before.txt`），沒有重新下載或重新匯出；改以 Generic 匯入並由 `RiftCharacter.controller` 播放。這些是公開共用模型，不宣稱角色模型獨家。
- Noto Sans TC，SIL OFL 1.1。原檔與授權：`Assets/_Project/Resources/Fonts/`。屬標準第三方字型。
- Unity 6000.5.4f1、URP、Input System、uGUI 與套件：依其官方授權；精確依賴見 `Packages/manifest.json`、`packages-lock.json`。
- 戰鬥音效由本作 `RiftAudioSynth` 在本機即時合成；本輪沒有新增外部音效或 AI 聲音。
- R4 AI 配樂授權尚未釐清，已從 `Assets/Resources` 路徑移至 `docs/store/withheld-audio/`，不再載入或隨 Unity Resources 打包；保留原檔供後續權利確認，不能作為已核可商用配樂。
- 本輪未使用影像生成工具，沒有可記錄的 gpt-image-2 模型 slug；概念圖、貼圖與正式商店圖示尚缺。
