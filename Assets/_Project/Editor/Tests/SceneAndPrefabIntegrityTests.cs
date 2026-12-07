using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Combat;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Player;

namespace MementoMori.Testing
{
    [TestFixture]
    public class SceneAndPrefabIntegrityTests
    {
        private static IEnumerable<string> BuildScenePaths()
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (!string.IsNullOrEmpty(scene.path))
                {
                    yield return scene.path;
                }
            }
        }

        private static IEnumerable<string> PlayableScenePaths()
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (!string.IsNullOrEmpty(scene.path) && !scene.path.EndsWith("MainMenu.unity"))
                {
                    yield return scene.path;
                }
            }
        }

        private static IEnumerable<string> ProjectPrefabPaths()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" });
            foreach (string guid in guids)
            {
                yield return AssetDatabase.GUIDToAssetPath(guid);
            }
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TestCaseSource(nameof(BuildScenePaths))]
        public void Scene_ExistsOnDiskAndOpensCleanly(string scenePath)
        {
            Assert.IsTrue(File.Exists(scenePath), $"Escena faltante en disco: {scenePath}");
            Scene opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assert.IsTrue(opened.IsValid());
            Assert.Greater(opened.rootCount, 0, $"Escena vacía: {scenePath}");
        }

        [TestCaseSource(nameof(BuildScenePaths))]
        public void Scene_HasZeroMissingScripts(string scenePath)
        {
            Scene opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int missing = 0;
            foreach (GameObject root in opened.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
            }
            Assert.AreEqual(0, missing, $"Se encontraron {missing} Missing Scripts en {scenePath}");
        }

        [TestCaseSource(nameof(BuildScenePaths))]
        public void Scene_HasNoNaNOrInfiniteTransforms(string scenePath)
        {
            Scene opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (GameObject root in opened.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    Assert.IsTrue(IsFinite(t.position), $"Posición inválida en {t.name} ({scenePath})");
                    Assert.IsTrue(IsFinite(t.localScale), $"Escala inválida en {t.name} ({scenePath})");
                    Assert.IsTrue(IsFinite(t.rotation.eulerAngles), $"Rotación inválida en {t.name} ({scenePath})");
                }
            }
        }

        [TestCaseSource(nameof(BuildScenePaths))]
        public void Scene_HasNoDegenerateColliders2D(string scenePath)
        {
            Scene opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (GameObject root in opened.GetRootGameObjects())
            {
                foreach (Collider2D col in root.GetComponentsInChildren<Collider2D>(true))
                {
                    AssertDegenerateCollider(col, scenePath);
                }
            }
        }

        [TestCaseSource(nameof(BuildScenePaths))]
        public void Scene_HasAtLeastOneEnabledCamera(string scenePath)
        {
            Scene opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Camera[] cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(cams.Length, 1, $"No hay cámara activa en {scenePath}");
        }

        [Test]
        public void BuildSettings_MainMenuIsAtIndexZero()
        {
            Assert.GreaterOrEqual(EditorBuildSettings.scenes.Length, 4);
            Assert.IsTrue(EditorBuildSettings.scenes[0].path.EndsWith("MainMenu.unity"),
                $"El índice 0 debe ser MainMenu.unity, actual: {EditorBuildSettings.scenes[0].path}");
        }

        [TestCaseSource(nameof(PlayableScenePaths))]
        public void PlayableScene_HasCompletePlayerSetup(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Assert.IsNotNull(player, $"Falta Player con tag 'Player' en {scenePath}");
            Assert.IsNotNull(player.GetComponent<PlayerController2D>(), $"Falta PlayerController2D en {scenePath}");
            Assert.IsNotNull(player.GetComponent<PlayerStats>(), $"Falta PlayerStats en {scenePath}");
            Assert.IsNotNull(player.GetComponent<PlayerCombat>(), $"Falta PlayerCombat en {scenePath}");
            Assert.IsNotNull(player.GetComponent<Rigidbody2D>(), $"Falta Rigidbody2D en {scenePath}");
            Assert.IsNotNull(player.GetComponent<Collider2D>(), $"Falta Collider2D en {scenePath}");
        }

        [TestCaseSource(nameof(PlayableScenePaths))]
        public void PlayableScene_HasAtLeastFourBlueLanterns(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var lanterns = Object.FindObjectsByType<BlueLantern>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(lanterns.Length, 4, $"Se esperaban >= 4 BlueLantern en {scenePath}, hay {lanterns.Length}");
        }

        [TestCaseSource(nameof(PlayableScenePaths))]
        public void PlayableScene_AllLevelTransitionsTargetValidBuildScene(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var validNames = new HashSet<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled && !string.IsNullOrEmpty(s.path))
                {
                    validNames.Add(Path.GetFileNameWithoutExtension(s.path));
                }
            }

            var transitions = Object.FindObjectsByType<LevelTransition>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var tr in transitions)
            {
                Assert.IsTrue(validNames.Contains(tr.TargetSceneName),
                    $"LevelTransition '{tr.name}' en {scenePath} apunta a escena inexistente '{tr.TargetSceneName}'");
            }
        }

        [Test]
        public void TowerScene_ContainsGreaterShadowBoss()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/TorreonDelJuicio.unity", OpenSceneMode.Single);
            var boss = Object.FindAnyObjectByType<GreaterShadowBoss>(FindObjectsInactive.Include);
            Assert.IsNotNull(boss, "TorreonDelJuicio debe contener GreaterShadowBoss");
        }

        [TestCaseSource(nameof(ProjectPrefabPaths))]
        public void Prefab_HasZeroMissingScripts(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab);
            int missing = 0;
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            }
            Assert.AreEqual(0, missing, $"Prefab {prefabPath} tiene {missing} Missing Scripts");
        }

        [TestCaseSource(nameof(ProjectPrefabPaths))]
        public void Prefab_HasValidTransformsAndColliders(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab);
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                Assert.IsTrue(IsFinite(t.position));
                Assert.IsTrue(IsFinite(t.localScale));
            }
            foreach (Collider2D col in prefab.GetComponentsInChildren<Collider2D>(true))
            {
                AssertDegenerateCollider(col, prefabPath);
            }
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsInfinity(v.x)
                && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
                && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
        }

        private static void AssertDegenerateCollider(Collider2D col, string context)
        {
            if (col is BoxCollider2D box)
            {
                Assert.Greater(box.size.x, 0.0001f, $"BoxCollider2D ancho <= 0 en {col.name} ({context})");
                Assert.Greater(box.size.y, 0.0001f, $"BoxCollider2D alto <= 0 en {col.name} ({context})");
            }
            else if (col is CircleCollider2D circle)
            {
                Assert.Greater(circle.radius, 0.0001f, $"CircleCollider2D radio <= 0 en {col.name} ({context})");
            }
            else if (col is CapsuleCollider2D capsule)
            {
                Assert.Greater(capsule.size.x, 0.0001f, $"CapsuleCollider2D ancho <= 0 en {col.name} ({context})");
                Assert.Greater(capsule.size.y, 0.0001f, $"CapsuleCollider2D alto <= 0 en {col.name} ({context})");
            }
        }
    }
}
