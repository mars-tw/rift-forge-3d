# Credits and third-party notices

Sigilsmith (鍛印師; code name Rift Forge) original project code is released under the repository MIT License. Third-party assets and dependencies keep their own licenses and are not relicensed under MIT.

## Character models

Knight, Zombie and Viking from Quaternius (@Quaternius), Ultimate Animated Character Pack: https://quaternius.com/packs/ultimatedanimatedcharacter

License: CC0 1.0 Universal. The bundled license text is at Assets/_Project/Resources/Characters/CC0-LICENSE.txt. Rift Forge restyled materials in Blender 5.2 and exported the rig/action-preserving Sentinel, Stalker, Lancer and Warden FBX files. Exact provenance and hashes are in docs/store/asset-manifest.json and docs/store/character-conversion.json.

Character animation (R8, 2026-11-02): the Idle, Run, Roll, SwordSlash, RecieveHit, Death and Victory clips are Quaternius's original CC0 skeletal actions already embedded in those FBX files (confirmed with ModelImporter.defaultClipAnimations; see docs/evidence/r8/clip-probe-before.txt). Nothing was re-downloaded or re-exported in R8. The project now imports the FBX files as Generic rigs and plays these clips through Assets/_Project/Resources/Characters/Animation/RiftCharacter.controller (built by RiftForge.Editor.RiftAnimatorSetup) with per-character override controllers.

## Font

Noto Sans TC Regular from https://github.com/notofonts/noto-cjk/blob/main/Sans/SubsetOTF/TC/NotoSansTC-Regular.otf

License: SIL Open Font License 1.1. Official license source: https://github.com/notofonts/noto-cjk/blob/main/Sans/LICENSE . The complete bundled license text is at Assets/_Project/Resources/Fonts/OFL.txt.

## Unity dependencies

Built for Unity 6000.5.4f1. Unity Editor, URP, Input System, uGUI and other packages are governed by Unity terms and their individual package licenses. Exact dependency versions are recorded in Packages/manifest.json and Packages/packages-lock.json; Unity engine/package code is not relicensed under this repository MIT License.

## Audio

Combat sound effects are synthesized at runtime by project code. Music whose rights were not established is not included in runtime Resources or this public-source allowlist.
