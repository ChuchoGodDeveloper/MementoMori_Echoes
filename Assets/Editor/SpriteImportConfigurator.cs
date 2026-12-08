#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MementoMori.EditorTools
{
    /// <summary>
    /// Configura automáticamente los TextureImporter de todos los .png bajo Assets/Art/Sprites/
    /// midiendo los píxeles opacos reales para normalizar la altura en unidades de mundo respecto a Lúmen (~1.6u)
    /// y alinear el pivote exactamente a la base visual sin padding transparente.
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
            importer.isReadable = assetPath.Contains("/Tiles_Platforms/");
            if (Path.GetFileNameWithoutExtension(assetPath).Equals("StoneWall_Dark", StringComparison.OrdinalIgnoreCase))
            {
                importer.wrapMode = TextureWrapMode.Repeat;
            }

            MeasureOpaqueBounds(assetPath, out int texWidth, out int texHeight, out int visibleHeight, out int bottomPadding);
            int effectiveVisH = visibleHeight > 4 ? visibleHeight : texHeight;

            bool isLumen = assetPath.Contains("/Characters/Lumen_");
            bool isBottomPivot = !isLumen && ShouldUseBottomPivot(assetPath);

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (assetPath.Contains("/Tiles_Platforms/") || assetPath.Contains("/Backgrounds/"))
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
            }
            if (isLumen)
            {
                // Player CapsuleCollider2D is centered at (0,0) with height 1.0u; align feet (~bottomPadding) near -0.5u.
                float feetRatio = (bottomPadding + effectiveVisH * 0.34f) / Mathf.Max(1, texHeight);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, Mathf.Clamp(feetRatio, 0.25f, 0.55f));
            }
            else if (isBottomPivot)
            {
                float pivotY = (float)bottomPadding / Mathf.Max(1, texHeight);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, Mathf.Clamp01(pivotY));
            }
            else
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
            }
            importer.SetTextureSettings(settings);

            importer.spritePixelsPerUnit = ResolvePixelsPerUnit(assetPath, texHeight, effectiveVisH);
        }

        private static void MeasureOpaqueBounds(
            string assetPath,
            out int texWidth,
            out int texHeight,
            out int visibleHeight,
            out int bottomPadding)
        {
            texWidth = 64;
            texHeight = 64;
            visibleHeight = 64;
            bottomPadding = 0;

            string fullPath = Path.GetFullPath(assetPath);
            if (!File.Exists(fullPath)) return;

            byte[] bytes = File.ReadAllBytes(fullPath);
            Texture2D tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tmp.LoadImage(bytes)) return;
                texWidth = tmp.width;
                texHeight = tmp.height;
                Color32[] pixels = tmp.GetPixels32();

                int minY = texHeight;
                int maxY = -1;
                for (int y = 0; y < texHeight; y++)
                {
                    int rowStart = y * texWidth;
                    for (int x = 0; x < texWidth; x++)
                    {
                        if (pixels[rowStart + x].a > 12)
                        {
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }

                if (maxY >= minY)
                {
                    // In Texture2D.GetPixels32(), y=0 is the bottom row.
                    bottomPadding = minY;
                    visibleHeight = (maxY - minY) + 1;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tmp);
            }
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
                string fileName = Path.GetFileNameWithoutExtension(assetPath);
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

        private static float ResolvePixelsPerUnit(string assetPath, int texHeight, int visibleHeight)
        {
            if (assetPath.Contains("/Backgrounds/"))
            {
                return 64f;
            }

            string fileName = Path.GetFileNameWithoutExtension(assetPath);

            if (assetPath.Contains("/Characters/"))
            {
                return visibleHeight / 1.60f;
            }

            if (assetPath.Contains("/Bosses/"))
            {
                float targetH = fileName.StartsWith("GreaterShadowBoss", StringComparison.OrdinalIgnoreCase) ? 3.60f : 3.10f;
                return visibleHeight / targetH;
            }

            if (assetPath.Contains("/Enemies/"))
            {
                if (fileName.StartsWith("OblivionMimic", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("WispKamikaze", StringComparison.OrdinalIgnoreCase))
                {
                    return visibleHeight / 1.35f;
                }
                if (fileName.StartsWith("AbyssalBrute", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("ShadowSentinel", StringComparison.OrdinalIgnoreCase))
                {
                    return visibleHeight / 1.90f;
                }
                return visibleHeight / 1.65f;
            }

            if (assetPath.Contains("/Props_Traps/"))
            {
                if (fileName.StartsWith("MossyBarrel", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("AshenUrn", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("IronChest", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("StoneSpikes", StringComparison.OrdinalIgnoreCase))
                {
                    return visibleHeight / 0.90f;
                }
                if (fileName.StartsWith("BlueLantern", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("RuneObelisk", StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith("RelicPedestal", StringComparison.OrdinalIgnoreCase))
                {
                    return visibleHeight / 2.10f;
                }
                if (fileName.StartsWith("SealedDoor", StringComparison.OrdinalIgnoreCase))
                {
                    return visibleHeight / 3.40f;
                }
                if (fileName.StartsWith("SkeletalCrow", StringComparison.OrdinalIgnoreCase))
                {
                    return visibleHeight / 1.45f;
                }
                return visibleHeight / 1.00f;
            }

            if (assetPath.Contains("/Tiles_Platforms/"))
            {
                if (fileName.Equals("StoneWall_Dark", StringComparison.OrdinalIgnoreCase))
                {
                    return 100f;
                }
                if (fileName.StartsWith("FloatingMossPlatform", StringComparison.OrdinalIgnoreCase))
                {
                    return texHeight / 0.50f;
                }
                if (fileName.StartsWith("ForestGroundTile", StringComparison.OrdinalIgnoreCase))
                {
                    return texHeight / 1.00f;
                }
                return texHeight / 1.00f;
            }

            if (assetPath.Contains("/Weapons_Projectiles/"))
            {
                return visibleHeight / 1.15f;
            }

            if (assetPath.Contains("/VFX/"))
            {
                return visibleHeight / 1.80f;
            }

            return visibleHeight / 1.50f;
        }
    }
}
#endif
