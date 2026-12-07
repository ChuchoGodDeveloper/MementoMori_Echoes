using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using MementoMori.Persistence;

namespace MementoMori.Testing
{
    [TestFixture]
    public class ArchitectureAndSecurityGuardrailTests
    {
        private static IEnumerable<string> PersistenceScriptPaths()
        {
            return Directory.GetFiles("Assets/_Project/Scripts/Persistence", "*.cs", SearchOption.AllDirectories);
        }

        private static IEnumerable<string> RuntimeScriptPaths()
        {
            return Directory.GetFiles("Assets/_Project/Scripts", "*.cs", SearchOption.AllDirectories);
        }

        [TestCaseSource(nameof(PersistenceScriptPaths))]
        public void Persistence_UsesStrictNamespaceAndRemainsDecoupledFromGameplay(string scriptPath)
        {
            string code = File.ReadAllText(scriptPath);
            Assert.IsTrue(code.Contains("namespace MementoMori.Persistence"),
                $"{scriptPath} debe pertenecer a MementoMori.Persistence");

            string[] forbiddenUsings =
            {
                "UnityEditor",
                "MementoMori.UI",
                "MementoMori.Enemies",
                "MementoMori.Combat",
                "MementoMori.Player"
            };

            foreach (string forbidden in forbiddenUsings)
            {
                Assert.IsFalse(Regex.IsMatch(code, $@"using\s+{Regex.Escape(forbidden)}\b"),
                    $"{scriptPath} no debe acoplarse a {forbidden}");
            }
        }

        [TestCaseSource(nameof(PersistenceScriptPaths))]
        public void Persistence_DoesNotUseDeprecatedFindApisOrEmptyCatch(string scriptPath)
        {
            string code = File.ReadAllText(scriptPath);
            Assert.IsFalse(code.Contains("FindObjectOfType"), $"API obsoleta en {scriptPath}");
            Assert.IsFalse(code.Contains("FindObjectsOfType"), $"API obsoleta en {scriptPath}");
            Assert.IsFalse(code.Contains("FindFirstObjectByType"), $"API obsoleta en Unity 6 en {scriptPath}");
            Assert.IsFalse(code.Contains("Application.LoadLevel"), $"API obsoleta en {scriptPath}");
            Assert.IsFalse(Regex.IsMatch(code, @"catch\s*(\([^)]*\))?\s*\{\s*\}"),
                $"Bloque catch vacío silencioso detectado en {scriptPath}");
        }

        [TestCaseSource(nameof(RuntimeScriptPaths))]
        public void RuntimeScript_DoesNotLeakUnityEditorOutsideIfDef(string scriptPath)
        {
            string[] lines = File.ReadAllLines(scriptPath);
            int editorDepth = 0;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("#if") && line.Contains("UNITY_EDITOR"))
                {
                    editorDepth++;
                }
                else if (line.StartsWith("#endif") && editorDepth > 0)
                {
                    editorDepth--;
                }
                else if (editorDepth == 0 && Regex.IsMatch(line, @"^using\s+UnityEditor\b"))
                {
                    Assert.Fail($"Fuga de 'using UnityEditor' fuera de #if UNITY_EDITOR en {scriptPath}");
                }
            }
        }

        [TestCaseSource(nameof(RuntimeScriptPaths))]
        public void RuntimeScript_PassesStaticSecurityGuardrails(string scriptPath)
        {
            string code = File.ReadAllText(scriptPath);

            Assert.IsFalse(code.Contains("BinaryFormatter"), $"Uso inseguro de BinaryFormatter en {scriptPath}");
            Assert.IsFalse(code.Contains("Process.Start"), $"Uso de Process.Start prohibido en runtime: {scriptPath}");
            Assert.IsFalse(Regex.IsMatch(code, @"http://(?!schemas\.|www\.w3\.org)", RegexOptions.IgnoreCase),
                $"URL http:// insegura hardcodeada en {scriptPath}");
            Assert.IsFalse(Regex.IsMatch(code, @"[A-Za-z]:\\Users\\", RegexOptions.IgnoreCase),
                $"Ruta personal local hardcodeada en {scriptPath}");
            Assert.IsFalse(Regex.IsMatch(code, @"(ghp_[A-Za-z0-9]{20,}|gho_[A-Za-z0-9]{20,}|AKIA[0-9A-Z]{16}|BEGIN PRIVATE KEY)"),
                $"Posible secreto hardcodeado en {scriptPath}");
            Assert.IsFalse(code.Contains("TODO: SECURITY") || code.Contains("FIXME: CRASH"),
                $"Marcador crítico pendiente en {scriptPath}");
        }

        [TestCaseSource(nameof(RuntimeScriptPaths))]
        public void RuntimeScript_IsValidUtf8WithoutReplacementChars(string scriptPath)
        {
            byte[] bytes = File.ReadAllBytes(scriptPath);
            var strictUtf8 = new UTF8Encoding(false, true);
            string decoded = strictUtf8.GetString(bytes);
            Assert.IsFalse(decoded.Contains("\uFFFD"), $"Carácter de reemplazo UTF-8 inválido en {scriptPath}");
        }

        [Test]
        public void Reflection_SaveDataFieldsAreAllJsonUtilitySerializable()
        {
            FieldInfo[] fields = typeof(SaveData).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.Greater(fields.Length, 15, "SaveData debe exponer sus campos serializables públicos");

            foreach (FieldInfo f in fields)
            {
                Type t = f.FieldType;
                Assert.IsFalse(t.IsInterface, $"Campo de interfaz no serializable por JsonUtility: {f.Name}");
                if (t.IsGenericType)
                {
                    Type def = t.GetGenericTypeDefinition();
                    Assert.AreEqual(typeof(List<>), def,
                        $"Tipo genérico '{t.Name}' en '{f.Name}' no es soportado por JsonUtility (solo List<T>)");
                }
            }
        }
    }
}
