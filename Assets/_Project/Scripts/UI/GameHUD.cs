using UnityEngine;
using MementoMori.Player;
using MementoMori.Core;
using MementoMori.Enemies;
using MementoMori.Environment;

namespace MementoMori.UI
{
    public class GameHUD : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private GreaterShadowBoss activeBoss;
        [SerializeField] private bool showControlsHint = true;

        private bool victoryTriggered = false;
        private float victoryTimer = 0f;
        private bool showVictoryModal = false;

        private void Start()
        {
            FindReferences();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameVictory -= HandleVictory;
                GameManager.Instance.OnGameVictory += HandleVictory;
                if (GameManager.Instance.IsBossDefeated)
                {
                    victoryTriggered = true;
                    showVictoryModal = true;
                }
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameVictory -= HandleVictory;
            }
        }

        private void HandleVictory()
        {
            victoryTriggered = true;
            victoryTimer = 1.5f;
        }

        private void Update()
        {
            if (playerStats == null) FindReferences();

            if (Input.GetKeyDown(KeyCode.H))
            {
                showControlsHint = !showControlsHint;
            }

            if (victoryTriggered && !showVictoryModal)
            {
                victoryTimer -= Time.unscaledDeltaTime;
                if (victoryTimer <= 0f)
                {
                    showVictoryModal = true;
                }
            }

            if (!showVictoryModal && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
            {
                RuntimeUiOverlayBuilder overlay = FindAnyObjectByType<RuntimeUiOverlayBuilder>();
                if (overlay == null || !overlay.IsBuilt)
                {
                    GameManager.Instance?.TogglePause();
                }
            }
        }

        private void FindReferences()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerStats = player.GetComponent<PlayerStats>();
            if (activeBoss == null) activeBoss = FindFirstObjectByType<GreaterShadowBoss>();
        }

        private void OnGUI()
        {
            GUI.depth = -100;
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };
            titleStyle.normal.textColor = new Color(0.92f, 0.96f, 1f);

            GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold
            };

            // Panel compacto superior izquierdo
            GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.8f);
            GUI.Box(new Rect(14, 14, 270, 128), "");
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(24, 20, 250, 118));
            GUILayout.Label("MEMENTO MORI", titleStyle);

            if (GameManager.Instance != null)
            {
                labelStyle.normal.textColor = new Color(0.4f, 0.9f, 1f);
                GUILayout.Label($"✦ Fragmentos de Memoria: {GameManager.Instance.MemoryFragments}", labelStyle);
            }

            if (playerStats != null)
            {
                GUILayout.Space(3);
                labelStyle.normal.textColor = new Color(1f, 0.45f, 0.45f);
                GUILayout.Label($"Núcleo: {Mathf.CeilToInt(playerStats.CurrentHealth)} / {playerStats.MaxHealth}", labelStyle);
                Rect hpRect = GUILayoutUtility.GetRect(240, 10);
                GUI.color = Color.black;
                GUI.Box(hpRect, "");
                GUI.color = new Color(0.9f, 0.2f, 0.25f);
                float hpRatio = Mathf.Clamp01(playerStats.CurrentHealth / playerStats.MaxHealth);
                GUI.DrawTexture(new Rect(hpRect.x + 1, hpRect.y + 1, (hpRect.width - 2) * hpRatio, hpRect.height - 2), Texture2D.whiteTexture);

                GUILayout.Space(3);
                labelStyle.normal.textColor = new Color(0.35f, 0.82f, 1f);
                GUILayout.Label($"Maná: {Mathf.CeilToInt(playerStats.CurrentMana)} / {playerStats.MaxMana}", labelStyle);
                Rect manaRect = GUILayoutUtility.GetRect(240, 10);
                GUI.color = Color.black;
                GUI.Box(manaRect, "");
                GUI.color = new Color(0.2f, 0.7f, 1f);
                float manaRatio = Mathf.Clamp01(playerStats.CurrentMana / playerStats.MaxMana);
                GUI.DrawTexture(new Rect(manaRect.x + 1, manaRect.y + 1, (manaRect.width - 2) * manaRatio, manaRect.height - 2), Texture2D.whiteTexture);

                GUI.color = Color.white;
            }
            GUILayout.EndArea();

            // Barra de vida superior del Jefe (solo cuando el combate está activo)
            if (activeBoss != null && activeBoss.IsCombatActive && !activeBoss.IsDead)
            {
                float barWidth = Mathf.Min(520f, Screen.width - 60f);
                float barX = (Screen.width - barWidth) / 2f;

                GUI.color = new Color(0.05f, 0.03f, 0.07f, 0.88f);
                GUI.Box(new Rect(barX - 10, 16, barWidth + 20, 48), "");
                GUI.color = Color.white;

                GUIStyle bossTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                bossTitleStyle.normal.textColor = new Color(0.95f, 0.35f, 0.45f);
                GUI.Label(new Rect(barX, 18, barWidth, 22), activeBoss.BossTitle, bossTitleStyle);

                Rect bossHpRect = new Rect(barX, 42, barWidth, 14);
                GUI.color = Color.black;
                GUI.Box(bossHpRect, "");
                GUI.color = new Color(0.85f, 0.12f, 0.24f);
                float bossRatio = Mathf.Clamp01(activeBoss.CurrentHealth / activeBoss.MaxHealth);
                GUI.DrawTexture(new Rect(bossHpRect.x + 1, bossHpRect.y + 1, (bossHpRect.width - 2) * bossRatio, bossHpRect.height - 2), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            // Indicador discreto de Arena de Emboscada o Runas Cronometradas
            DrawChallengeIndicators();

            // Pantalla Modal de Victoria y Créditos
            if (showVictoryModal)
            {
                DrawVictoryModal();
            }
            // Menú de Pausa (solo si no está activo el panel UGUI de RuntimeUiOverlayBuilder)
            else if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                RuntimeUiOverlayBuilder overlay = FindAnyObjectByType<RuntimeUiOverlayBuilder>();
                if (overlay == null || !overlay.IsBuilt || overlay.PausePanelRoot == null)
                {
                    DrawPauseModal();
                }
            }

            // Barra discreta de controles en la parte inferior (ocultar durante diálogos o menús para no encimarse)
            DialogueUIController dlg = FindAnyObjectByType<DialogueUIController>();
            bool dialogueOpen = dlg != null && dlg.IsOpen;
            if (showControlsHint && !showVictoryModal && !dialogueOpen && (GameManager.Instance == null || !GameManager.Instance.IsPaused))
            {
                GUIStyle hintStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleCenter
                };
                hintStyle.normal.textColor = new Color(0.85f, 0.9f, 0.95f);

                string hints = "[A/D] Mover  |  [Espacio] Salto / Doble Salto  |  [Shift] Dash  |  [Q] Guadaña  |  [E] Orbe  |  [R] Parry  |  [F] Hablar  |  [Esc/P] Pausa";
                float width = Mathf.Min(Screen.width - 24f, 880f);
                GUI.Box(new Rect((Screen.width - width) / 2f, Screen.height - 34f, width, 26f), hints, hintStyle);
            }
        }

        private void DrawPauseModal()
        {
            float w = 320f;
            float h = 250f;
            Rect r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);

            GUI.color = new Color(0.05f, 0.06f, 0.1f, 0.95f);
            GUI.Box(r, "");
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(r.x + 25f, r.y + 20f, w - 50f, h - 40f));

            GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            headerStyle.normal.textColor = new Color(0.9f, 0.95f, 1f);
            GUILayout.Label("PAUSA", headerStyle);
            GUILayout.Space(16);

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };

            if (GUILayout.Button("Continuar", btnStyle, GUILayout.Height(36f)))
            {
                GameManager.Instance?.SetPaused(false);
            }
            GUILayout.Space(8);
            if (GUILayout.Button("Reiniciar Checkpoint", btnStyle, GUILayout.Height(36f)))
            {
                GameManager.Instance?.RespawnAtCheckpointNow();
            }
            GUILayout.Space(8);
            if (GUILayout.Button("Menú Principal", btnStyle, GUILayout.Height(36f)))
            {
                GameManager.Instance?.LoadSceneClean("MainMenu");
            }

            GUILayout.EndArea();
        }

        private void DrawVictoryModal()
        {
            float w = Mathf.Min(540f, Screen.width - 40f);
            float h = 340f;
            Rect r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);

            GUI.color = new Color(0.04f, 0.05f, 0.09f, 0.96f);
            GUI.Box(r, "");
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(r.x + 30f, r.y + 24f, w - 60f, h - 48f));

            GUIStyle vTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            vTitleStyle.normal.textColor = new Color(0.4f, 0.95f, 1f);
            GUILayout.Label("✦ EL ECO HA SIDO LIBERADO ✦", vTitleStyle);

            GUILayout.Space(10);

            int fragments = GameManager.Instance != null ? GameManager.Instance.MemoryFragments : 0;
            GUIStyle infoStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            infoStyle.normal.textColor = new Color(0.95f, 0.85f, 0.35f);
            GUILayout.Label($"Fragmentos de Memoria recolectados: {fragments}", infoStyle);

            GUILayout.Space(14);

            GUIStyle creditsStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter
            };
            creditsStyle.normal.textColor = new Color(0.8f, 0.84f, 0.9f);
            GUILayout.Label(
                "CRÉDITOS DEL PROYECTO\n" +
                "Memento Mori: El Eco de las Sombras\n" +
                "Diseño, Arquitectura y Desarrollo Técnico en Unity 6\n" +
                "¡Gracias por jugar!",
                creditsStyle
            );

            GUILayout.Space(24);

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Jugar de Nuevo", btnStyle, GUILayout.Height(38f)))
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ResetNewGame();
                    GameManager.Instance.LoadSceneClean("BosqueDelOlvido_Tutorial");
                }
            }
            GUILayout.Space(12);
            if (GUILayout.Button("Menú Principal", btnStyle, GUILayout.Height(38f)))
            {
                GameManager.Instance?.LoadSceneClean("MainMenu");
            }
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void DrawChallengeIndicators()
        {
            bool hasAmbush = AmbushArena.ActiveArena != null && AmbushArena.ActiveArena.IsActive;
            bool hasTimed = TimedRuneChallenge.ActiveChallenge != null && TimedRuneChallenge.ActiveChallenge.IsActive;
            if (!hasAmbush && !hasTimed) return;

            GUIStyle indStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            float yOffset = 14f;
            if (hasAmbush)
            {
                Rect box = new Rect(Screen.width - 246f, yOffset, 230f, 34f);
                GUI.color = new Color(0.12f, 0.04f, 0.08f, 0.85f);
                GUI.Box(box, "");
                GUI.color = Color.white;
                indStyle.normal.textColor = new Color(1f, 0.45f, 0.55f);
                GUI.Label(box, $"Enemigos restantes: {AmbushArena.ActiveArena.RemainingEnemies}", indStyle);
                yOffset += 40f;
            }

            if (hasTimed)
            {
                float rem = Mathf.Max(0f, TimedRuneChallenge.ActiveChallenge.RemainingTime);
                Rect box = new Rect(Screen.width - 246f, yOffset, 230f, 34f);
                GUI.color = new Color(0.05f, 0.1f, 0.14f, 0.85f);
                GUI.Box(box, "");
                GUI.color = Color.white;
                indStyle.normal.textColor = rem <= 3f ? new Color(1f, 0.5f, 0.25f) : new Color(0.4f, 0.95f, 1f);
                GUI.Label(box, $"Tiempo restante: {rem:F1}s", indStyle);
            }
        }
    }
}
