using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Player;
using MementoMori.UI;

namespace MementoMori.PlayModeTests
{
    public class RuntimeGameplayVerificationTests
    {
        private static readonly string[] PlayableSceneNames =
        {
            "BosqueDelOlvido_Tutorial",
            "CavernasDelLamento",
            "TorreonDelJuicio"
        };

        [UnityTest]
        public IEnumerator PlayMode_Bosque_AllSolidColliders_HaveVisibleSpriteAndAlignedBounds_AndAcidValid()
        {
            yield return VerifySceneInPlayMode("BosqueDelOlvido_Tutorial");
        }

        [UnityTest]
        public IEnumerator PlayMode_Caverns_AllSolidColliders_HaveVisibleSpriteAndAlignedBounds_AndAcidValid()
        {
            yield return VerifySceneInPlayMode("CavernasDelLamento");
        }

        [UnityTest]
        public IEnumerator PlayMode_Tower_AllSolidColliders_HaveVisibleSpriteAndAlignedBounds_AndAcidValid()
        {
            yield return VerifySceneInPlayMode("TorreonDelJuicio");
        }

        private static IEnumerator VerifySceneInPlayMode(string sceneName)
        {
            {
                SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
                for (int i = 0; i < 10; i++) yield return null;
                yield return new WaitForFixedUpdate();
                Physics2D.SyncTransforms();

                var offenders = new List<string>();
                Collider2D[] allCols = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
                foreach (Collider2D col in allCols)
                {
                    if (col == null || !col.enabled || col.isTrigger) continue;
                    GameObject go = col.gameObject;
                    if (go.GetComponentInParent<PlayerController2D>() != null) continue;
                    EnemyBase enemy = go.GetComponentInParent<EnemyBase>();
                    if (enemy != null && !enemy.IsDead) continue;
                    if (go.name == "Wall_Left" || go.name == "Wall_Right" || go.name.StartsWith("Ceiling")) continue;

                    SpriteRenderer sr = FindVisibleSpriteRenderer(go);
                    string hierarchy = GetHierarchyPath(go.transform);
                    if (sr == null)
                    {
                        string msg = $"[PlayModeColliderAudit][NO VISUAL] {sceneName} -> {hierarchy} colType={col.GetType().Name} colBounds={col.bounds}";
                        Debug.LogError(msg);
                        offenders.Add(msg);
                        continue;
                    }

                    Bounds cb = col.bounds;
                    Bounds sb = sr.bounds;
                    bool edgeMismatch =
                        Mathf.Abs(cb.min.x - sb.min.x) > 0.15f ||
                        Mathf.Abs(cb.max.x - sb.max.x) > 0.15f ||
                        Mathf.Abs(cb.min.y - sb.min.y) > 0.15f ||
                        Mathf.Abs(cb.max.y - sb.max.y) > 0.15f;

                    if (edgeMismatch)
                    {
                        string msg = $"[PlayModeColliderAudit][MISMATCH] {sceneName} -> {hierarchy} colBounds={cb} srBounds={sb}";
                        Debug.LogError(msg);
                        offenders.Add(msg);
                    }

                    if ((go.name.StartsWith("Plat_") || go.name.StartsWith("Floor_") || go.name.StartsWith("MovingPlat"))
                        && sr.sprite != null && sr.sprite.texture != null && sr.sprite.texture.isReadable)
                    {
                        float opaqueRatio = ComputeOpaquePixelRatio(sr.sprite, topHalfOnly: false);
                        float topHalfRatio = ComputeOpaquePixelRatio(sr.sprite, topHalfOnly: true);
                        if (opaqueRatio < 0.45f || topHalfRatio < 0.75f)
                        {
                            string msg = $"[PlayModeColliderAudit][TRANSPARENT_TILE] {sceneName} -> {hierarchy} sprite={sr.sprite.name} overall={opaqueRatio:P1} topHalf={topHalfRatio:P1}";
                            Debug.LogError(msg);
                            offenders.Add(msg);
                        }
                    }
                }

                Assert.IsEmpty(offenders, $"{sceneName} has {offenders.Count} solid collider issues in PlayMode:\n{string.Join("\n", offenders)}");

                // Verify AcidPoolVisual in PlayMode
                var floorAndSubsoilBounds = new List<Bounds>();
                foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
                {
                    if (sr == null || !sr.enabled) continue;
                    if (sr.gameObject.name.StartsWith("Floor_") || sr.gameObject.name.StartsWith("Subsoil_"))
                    {
                        floorAndSubsoilBounds.Add(sr.bounds);
                    }
                }

                ToxicMist[] mists = Object.FindObjectsByType<ToxicMist>(FindObjectsInactive.Exclude);
                foreach (ToxicMist mist in mists)
                {
                    AcidPoolVisual acid = mist.GetComponent<AcidPoolVisual>();
                    Assert.IsNotNull(acid, $"{sceneName}: {mist.name} missing AcidPoolVisual in PlayMode.");
                    SpriteRenderer mistSr = mist.GetComponent<SpriteRenderer>();
                    Assert.IsNotNull(mistSr, $"{sceneName}: {mist.name} missing SpriteRenderer.");
                    Assert.IsNotNull(mistSr.sprite, $"{sceneName}: {mist.name} has null sprite in PlayMode.");
                    Assert.Less(mistSr.sortingOrder, 0, $"{sceneName}: {mist.name} sortingOrder must be < 0.");
                    Assert.LessOrEqual(mistSr.size.y, mistSr.sprite.bounds.size.y + 0.05f,
                        $"{sceneName}: {mist.name} vertical size ({mistSr.size.y}) exceeds sprite height ({mistSr.sprite.bounds.size.y}), causing vertical tile repeat.");
                    foreach (Transform child in mist.transform)
                    {
                        Assert.IsNull(child.GetComponent<SpriteRenderer>(),
                            $"{sceneName}: {mist.name} child {child.name} must not have an extra SpriteRenderer.");
                    }

                    ParticleSystem ps = mist.GetComponentInChildren<ParticleSystem>();
                    Assert.IsNotNull(ps, $"{sceneName}: {mist.name} missing bubble ParticleSystem.");
                    Assert.IsTrue(ps.isPlaying, $"{sceneName}: {mist.name} ParticleSystem is not playing.");

                    Bounds mb = mistSr.bounds;
                    foreach (Bounds fb in floorAndSubsoilBounds)
                    {
                        bool overlapsX = mb.min.x < fb.max.x - 0.15f && mb.max.x > fb.min.x + 0.15f;
                        bool overlapsY = mb.min.y < fb.max.y - 0.15f && mb.max.y > fb.min.y + 0.15f;
                        Assert.IsFalse(overlapsX && overlapsY,
                            $"{sceneName}: {mist.name} ({mb}) overlaps Floor/Subsoil ({fb}) in PlayMode.");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator PlayMode_Bosque_LumenInputFlow_W_UpArrow_And_Q_WorkInRealTime()
        {
            PlayerPrefs.DeleteKey(PlayerInputReader.ProfilePrefsKey);
            PlayerPrefs.SetInt(RuntimeUiOverlayBuilder.ManualShownPrefsKey, 1);
            PlayerPrefs.Save();

            SceneManager.LoadScene("BosqueDelOlvido_Tutorial", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++) yield return null;
            yield return new WaitForFixedUpdate();

            PlayerController2D ctrl = Object.FindAnyObjectByType<PlayerController2D>();
            Assert.IsNotNull(ctrl, "Lumen PlayerController2D missing.");
            Assert.IsTrue(ctrl.enabled);

            PlayerInputReader reader = ctrl.GetComponent<PlayerInputReader>();
            PlayerCombat combat = ctrl.GetComponent<PlayerCombat>();
            Rigidbody2D rb = ctrl.GetComponent<Rigidbody2D>();
            Assert.IsNotNull(reader, "PlayerInputReader missing on Lumen.");
            Assert.IsTrue(reader.enabled);
            Assert.IsNotNull(combat, "PlayerCombat missing on Lumen.");
            Assert.IsTrue(combat.enabled);
            Assert.Greater(Time.timeScale, 0f, "Time.timeScale must be > 0 in gameplay.");
            Assert.IsFalse(DialogueUIController.IsAnyDialogueOpen, "Dialogue must not be open at spawn.");

            // Wait for grounded settle
            for (int i = 0; i < 10 && !ctrl.IsGrounded; i++)
            {
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(ctrl.IsGrounded, "Lumen must be grounded on Floor_Awakening after Start.");

            // 1) W jump through PlayerInputReader -> PlayerController2D
            float startY = ctrl.transform.position.y;
            reader.SetInjectedFrame(PlayerInputReader.EvaluateCustomKeyboardMouse(
                reader.Keybindings, k => k == KeyCode.W, k => k == KeyCode.W, _ => false, 0f, false, false));
            yield return null;
            reader.SetInjectedFrame(PlayerInputReader.EvaluateCustomKeyboardMouse(
                reader.Keybindings, k => k == KeyCode.W, _ => false, _ => false, 0f, false, false));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Greater(rb.linearVelocity.y, 0.5f, "W jump did not produce upward velocity in PlayMode.");
            Assert.Greater(ctrl.transform.position.y, startY + 0.05f, "Lumen did not move upward on W jump.");

            // Land back down
            reader.ClearInjectedFrame();
            for (int i = 0; i < 45 && !ctrl.IsGrounded; i++)
            {
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(ctrl.IsGrounded, "Lumen failed to re-land after W jump.");

            // 2) UpArrow jump through PlayerInputReader -> PlayerController2D
            reader.SetInjectedFrame(PlayerInputReader.EvaluateCustomKeyboardMouse(
                reader.Keybindings, k => k == KeyCode.UpArrow, k => k == KeyCode.UpArrow, _ => false, 0f, false, false));
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.Greater(rb.linearVelocity.y, 0.5f, "UpArrow jump did not produce upward velocity in PlayMode.");
            reader.ClearInjectedFrame();

            // 3) Q scythe slash through PlayerInputReader -> PlayerCombat
            LesserShadow target = Object.FindAnyObjectByType<LesserShadow>();
            Assert.IsNotNull(target, "No LesserShadow found in Bosque.");
            ctrl.transform.position = target.transform.position + new Vector3(-1.1f, 0f, 0f);
            Physics2D.SyncTransforms();

            float hpBefore = target.CurrentHealth;
            reader.SetInjectedFrame(PlayerInputReader.EvaluateCustomKeyboardMouse(
                reader.Keybindings, _ => false, k => k == KeyCode.Q, _ => false, 0f, false, false));
            yield return null;
            reader.ClearInjectedFrame();

            GameObject slashVis = combat.LastScytheVisualSpawned;
            Assert.IsNotNull(slashVis, "Q slash did not spawn ScytheSlash_Visual in PlayMode.");
            SpriteRenderer slashSr = slashVis.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(slashSr);
            Assert.IsNotNull(slashSr.sprite, "ScytheSlash_Visual sprite is null.");
            Assert.Greater(slashSr.color.a, 0.9f, "ScytheSlash_Visual alpha is too low.");
            Assert.AreEqual(6, slashSr.sortingOrder, "ScytheSlash_Visual sortingOrder must be 6.");
            Assert.Less(target.CurrentHealth, hpBefore, "Q slash did not damage in-range LesserShadow in PlayMode.");

            // Verify visual persists at least 0.14s (still alive mid-swing)
            yield return new WaitForSeconds(0.12f);
            Assert.IsTrue(slashVis != null, "ScytheSlash_Visual was destroyed too early.");
        }

        private static SpriteRenderer FindVisibleSpriteRenderer(GameObject go)
        {
            SpriteRenderer self = go.GetComponent<SpriteRenderer>();
            if (IsVisible(self)) return self;

            if (go.transform.parent != null)
            {
                SpriteRenderer parentSr = go.transform.parent.GetComponent<SpriteRenderer>();
                if (IsVisible(parentSr)) return parentSr;
            }

            foreach (Transform child in go.transform)
            {
                SpriteRenderer childSr = child.GetComponent<SpriteRenderer>();
                if (IsVisible(childSr)) return childSr;
            }
            return null;
        }

        private static bool IsVisible(SpriteRenderer sr)
        {
            return sr != null && sr.enabled && sr.sprite != null && sr.color.a > 0.1f;
        }

        private static float ComputeOpaquePixelRatio(Sprite sprite, bool topHalfOnly)
        {
            Rect r = sprite.textureRect;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(r.x), 0, sprite.texture.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(r.y), 0, sprite.texture.height - 1);
            int w = Mathf.Clamp(Mathf.FloorToInt(r.width), 1, sprite.texture.width - x0);
            int h = Mathf.Clamp(Mathf.FloorToInt(r.height), 1, sprite.texture.height - y0);
            int yStart = topHalfOnly ? y0 + h / 2 : y0;
            Color32[] pixels = sprite.texture.GetPixels32();
            int total = 0;
            int opaque = 0;
            int stepX = Mathf.Max(1, w / 32);
            int stepY = Mathf.Max(1, h / 32);
            for (int y = yStart; y < y0 + h; y += stepY)
            {
                for (int x = x0; x < x0 + w; x += stepX)
                {
                    total++;
                    if (pixels[y * sprite.texture.width + x].a > 20) opaque++;
                }
            }
            return total > 0 ? (float)opaque / total : 0f;
        }

        private static string GetHierarchyPath(Transform t)
        {
            var parts = new List<string>();
            while (t != null)
            {
                parts.Add(t.name);
                t = t.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
