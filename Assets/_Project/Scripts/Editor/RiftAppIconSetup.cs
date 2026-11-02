using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace RiftForge.Editor
{
    // Wires the gpt-image-2 app icon (Assets/_Project/Art/AppIcon) into the iOS and
    // Android player settings. Run in batchmode: -executeMethod RiftForge.Editor.RiftAppIconSetup.Apply
    public static class RiftAppIconSetup
    {
        const string Folder = "Assets/_Project/Art/AppIcon/";

        public static void Apply()
        {
            foreach (var name in new[] { "icon_1024.png", "icon_adaptive_bg.png", "icon_adaptive_fg.png", "icon_play_512.png" })
            {
                var path = Folder + name;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = name == "icon_adaptive_fg.png";
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            var full = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "icon_1024.png");
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "icon_adaptive_bg.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "icon_adaptive_fg.png");
            if (full == null || bg == null || fg == null) throw new FileNotFoundException("App icon textures missing in " + Folder);

            // Default icon (fallback for every platform).
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);

            // iOS: every application / marketing slot gets the opaque 1024 master.
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, kind);
                foreach (var icon in icons) icon.SetTexture(full);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.iOS, kind, icons);
            }

            // Android: adaptive (background + foreground), round and legacy.
            var adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            foreach (var icon in adaptive) icon.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptive);
            foreach (var kind in new[] { AndroidPlatformIconKind.Round, AndroidPlatformIconKind.Legacy })
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var icon in icons) icon.SetTexture(full);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("RIFT_APP_ICON_APPLIED ios_kinds=" + PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS).Length
                + " android_adaptive=" + adaptive.Length);
        }
    }
}
