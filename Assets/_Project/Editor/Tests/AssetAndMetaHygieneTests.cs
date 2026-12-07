using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MementoMori.Testing
{
    [TestFixture]
    public class AssetAndMetaHygieneTests
    {
        private static readonly HashSet<string> WindowsReservedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        private static IEnumerable<string> ProjectTexturePaths()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" });
            foreach (string guid in guids)
            {
                yield return AssetDatabase.GUIDToAssetPath(guid);
            }
        }

        [Test]
        public void Meta_NoFilesOrDirectoriesMissingMetaInProject()
        {
            string root = Path.GetFullPath("Assets/_Project");
            var missing = new List<string>();

            foreach (string dir in Directory.GetDirectories(root, "*", SearchOption.AllDirectories))
            {
                if (!File.Exists(dir + ".meta")) missing.Add(dir);
            }

            foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                if (!File.Exists(file + ".meta")) missing.Add(file);
            }

            Assert.IsEmpty(missing, "Faltan archivos .meta:\n" + string.Join("\n", missing));
        }

        [Test]
        public void Meta_NoOrphanMetaFilesInProject()
        {
            string root = Path.GetFullPath("Assets/_Project");
            var orphans = new List<string>();

            foreach (string meta in Directory.GetFiles(root, "*.meta", SearchOption.AllDirectories))
            {
                string target = meta.Substring(0, meta.Length - 5);
                if (!File.Exists(target) && !Directory.Exists(target))
                {
                    orphans.Add(meta);
                }
            }

            Assert.IsEmpty(orphans, "Existen archivos .meta huérfanos:\n" + string.Join("\n", orphans));
        }

        [Test]
        public void Meta_ZeroDuplicateGuidsAcrossEntireAssetsFolder()
        {
            string assetsRoot = Path.GetFullPath("Assets");
            var guidRegex = new Regex(@"^guid:\s*([0-9a-fA-F]{32})\s*$", RegexOptions.Multiline);
            var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var duplicates = new List<string>();

            foreach (string meta in Directory.GetFiles(assetsRoot, "*.meta", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(meta);
                Match m = guidRegex.Match(text);
                if (!m.Success) continue;
                string guid = m.Groups[1].Value;
                if (seen.TryGetValue(guid, out string firstPath))
                {
                    duplicates.Add($"{guid}: {firstPath} <-> {meta}");
                }
                else
                {
                    seen[guid] = meta;
                }
            }

            Assert.IsEmpty(duplicates, "GUIDs duplicados detectados:\n" + string.Join("\n", duplicates));
        }

        [Test]
        public void Filenames_CrossPlatformSafeAndUnder200Chars()
        {
            string projectRoot = Path.GetFullPath(".");
            string assetsRoot = Path.GetFullPath("Assets/_Project");
            char[] forbidden = { ':', '*', '?', '"', '<', '>', '|' };
            var violations = new List<string>();

            foreach (string path in Directory.GetFileSystemEntries(assetsRoot, "*", SearchOption.AllDirectories))
            {
                string rel = path.Substring(projectRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (rel.Length >= 200)
                {
                    violations.Add($"Ruta >= 200 caracteres: {rel}");
                }

                string name = Path.GetFileName(path);
                if (name != name.Trim())
                {
                    violations.Add($"Espacio inicial/final en nombre: {rel}");
                }
                if (name.IndexOfAny(forbidden) >= 0)
                {
                    violations.Add($"Carácter prohibido en nombre: {rel}");
                }
                string baseName = Path.GetFileNameWithoutExtension(name);
                if (WindowsReservedNames.Contains(baseName))
                {
                    violations.Add($"Nombre reservado Windows: {rel}");
                }
            }

            Assert.IsEmpty(violations, "Violaciones de nombres:\n" + string.Join("\n", violations));
        }

        [Test]
        public void Security_NoLicenseOrSecretFilesInAssetsOrRoot()
        {
            string[] forbiddenExtensions = { ".ulf", ".env", ".pem", ".key", ".p12", ".pfx" };
            var found = new List<string>();

            foreach (string file in Directory.GetFiles(Path.GetFullPath("."), "*", SearchOption.TopDirectoryOnly))
            {
                string name = Path.GetFileName(file);
                string ext = Path.GetExtension(file);
                if (Array.Exists(forbiddenExtensions, e => e.Equals(ext, StringComparison.OrdinalIgnoreCase))
                    || name.StartsWith(".env", StringComparison.OrdinalIgnoreCase)
                    || name.StartsWith("id_rsa", StringComparison.OrdinalIgnoreCase))
                {
                    found.Add(file);
                }
            }

            foreach (string file in Directory.GetFiles(Path.GetFullPath("Assets"), "*", SearchOption.AllDirectories))
            {
                string name = Path.GetFileName(file);
                string ext = Path.GetExtension(file);
                if (Array.Exists(forbiddenExtensions, e => e.Equals(ext, StringComparison.OrdinalIgnoreCase))
                    || name.StartsWith(".env", StringComparison.OrdinalIgnoreCase)
                    || name.StartsWith("id_rsa", StringComparison.OrdinalIgnoreCase))
                {
                    found.Add(file);
                }
            }

            Assert.IsEmpty(found, "Archivos sensibles detectados:\n" + string.Join("\n", found));
        }

        [TestCaseSource(nameof(ProjectTexturePaths))]
        public void Texture_ValidDimensionsWithin4096Budget(string texturePath)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            Assert.IsNotNull(tex, $"No se pudo cargar textura: {texturePath}");
            Assert.Greater(tex.width, 0, $"Ancho inválido en {texturePath}");
            Assert.Greater(tex.height, 0, $"Alto inválido en {texturePath}");
            Assert.LessOrEqual(tex.width, 4096, $"Textura excede 4096px de ancho: {texturePath}");
            Assert.LessOrEqual(tex.height, 4096, $"Textura excede 4096px de alto: {texturePath}");
        }

        [Test]
        public void ProjectVersion_MatchesExpectedUnity6000_6_2f1()
        {
            string versionText = File.ReadAllText("ProjectSettings/ProjectVersion.txt");
            Assert.IsTrue(versionText.Contains("6000.6.2f1"), "ProjectVersion.txt no coincide con 6000.6.2f1");
        }

        [Test]
        public void EditorBuildSettings_HasNoEmptySceneGuids()
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                Assert.IsFalse(scene.guid.Empty(), $"Escena con GUID vacío en EditorBuildSettings: {scene.path}");
            }
        }
    }
}
