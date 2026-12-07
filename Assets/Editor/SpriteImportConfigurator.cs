#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace MementoMori.EditorTools
{
    /// <summary>
    /// Configura automáticamente los TextureImporter de todos los .png bajo Assets/Art/Sprites/
    /// como Sprite (2D and UI), Single, Point, Uncompressed, sin mipmaps, con transparencia,
    /// pivote Bottom/Center según categoría y PPU proporcional al proyecto.
    /// </summary>
    public static class SpriteImportConfigurator
    {
        public const string ArtSpritesRoot = "Assets/Art/Sprites";

        [MenuItem("Memento Mori/Art/Configure & Reimport Sprites")]
        public static void ConfigureAllArtSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtSpritesRoot });
            int configuredCount = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(assetPath) ||
                        !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null) continue;

                    ApplySettings(importer, assetPath);
                    importer.SaveAndReimport();
                    configuredCount++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[SpriteImportConfigurator] Configured and reimported {configuredCount} sprites under {ArtSpritesRoot}.");
        }

        private static void ApplySettings(TextureImporter importer, string assetPath)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            int maxDim = Mathf.Max(width, height);

            bool isBottomPivot = ShouldUseBottomPivot(assetPath);
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = isBottomPivot ? (int)SpriteAlignment.BottomCenter : (int)SpriteAlignment.Center;
            settings.spritePivot = isBottomPivot ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);

            importer.spritePixelsPerUnit = ResolvePixelsPerUnit(assetPath, maxDim);
        }

        private static bool ShouldUseBottomPivot(string assetPath)
        {
            if (assetPath.Contains("/Characters/") ||
                assetPath.Contains("/Bosses/") ||
                assetPath.Contains("/Enemies/"))
            {
                return true;
            }

            if (assetPath.Contains("/Props_Traps/"))
            {
                string fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                if (fileName.StartsWith("MemoryFragment", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("MemoryCrystal", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("RunicSkullKey", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("SoulVial", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                return true;
            }

            return false;
        }

        private static float ResolvePixelsPerUnit(string assetPath, int maxDim)
        {
            bool isSmallPixelArt = maxDim <= 128;

            if (assetPath.Contains("/Bosses/"))
            {
                return isSmallPixelArt ? 36f : 256f;
            }

            if (assetPath.Contains("/Characters/") || assetPath.Contains("/Enemies/"))
            {
                return isSmallPixelArt ? 64f : 384f;
            }

            if (assetPath.Contains("/Weapons_Projectiles/"))
            {
                return isSmallPixelArt ? 64f : 512f;
            }

            if (assetPath.Contains("/Backgrounds/"))
            {
                return 64f;
            }

            if (assetPath.Contains("/Tiles_Platforms/"))
            {
                string fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                if (fileName.StartsWith("FloatingMossPlatform", StringComparison.OrdinalIgnoreCase))
                {
                    return 256f;
                }
                return 384f;
            }

            if (assetPath.Contains("/VFX/"))
            {
                return isSmallPixelArt ? 64f : 384f;
            }

            return isSmallPixelArt ? 64f : 384f;
        }
    }
}
#endif
