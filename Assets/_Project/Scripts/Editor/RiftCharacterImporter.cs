using UnityEditor;

namespace RiftForge.Editor
{
    /// <summary>
    /// Imports the licensed Quaternius characters as Generic (Mecanim) rigs with plain action clip names.
    /// Idle and Run loop; one-shot actions hold their last frame until the AnimatorController leaves them.
    /// </summary>
    public sealed class RiftCharacterImporter : AssetPostprocessor
    {
        public const string CharacterFolder = "Assets/_Project/Resources/Characters/";
        private static readonly string[] LoopingActions = { "Idle", "Run", "Walk", "Run_Carry", "Walk_Carry" };

        public override uint GetVersion() => 8;

        public static bool IsCharacter(string path) => path.StartsWith(CharacterFolder) && path.EndsWith(".fbx");

        public static string ActionName(string take)
        {
            int bar = take.LastIndexOf('|');
            return bar >= 0 ? take.Substring(bar + 1) : take;
        }

        public static bool Loops(string action) => System.Array.IndexOf(LoopingActions, action) >= 0;

        private void OnPreprocessModel()
        {
            if (!IsCharacter(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            Configure(importer);
        }

        private void OnPreprocessAnimation()
        {
            if (!IsCharacter(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            importer.clipAnimations = NamedClips(importer);
        }

        public static void Configure(ModelImporter importer)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.isReadable = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.globalScale = 1f;
        }

        public static ModelImporterClipAnimation[] NamedClips(ModelImporter importer)
        {
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                string action = ActionName(clip.takeName);
                clip.name = action;
                clip.loopTime = Loops(action);
                clip.wrapMode = Loops(action) ? UnityEngine.WrapMode.Loop : UnityEngine.WrapMode.ClampForever;
            }
            return clips;
        }
    }
}
