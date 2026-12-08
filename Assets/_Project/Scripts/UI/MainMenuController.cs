using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Core;
using MementoMori.Persistence;

namespace MementoMori.UI
{
    public class MainMenuController : MonoBehaviour
    {
        private const string FIRST_LEVEL_SCENE = "BosqueDelOlvido_Tutorial";

        private struct MenuMote
        {
            public float xNorm;
            public float yNorm;
            public float speed;
            public float size;
            public float phase;
            public bool isCyan;
        }

        private MenuMote[] motes;
        private Texture2D solidTex;
        private bool hasSavedGame;

        private void Awake()
        {
            motes = new MenuMote[36];
            for (int i = 0; i < motes.Length; i++)
            {
                motes[i] = new MenuMote
                {
                    xNorm = ((i * 73 + 19) % 100) / 100f,
                    yNorm = ((i * 41 + 7) % 100) / 100f,
                    speed = 0.015f + (i % 5) * 0.006f,
                    size = 2f + (i % 4) * 1.5f,
                    phase = i * 0.7f,
                    isCyan = (i % 3) != 0
                };
            }

            if (GameSaveManager.Instance != null)
            {
                hasSavedGame = GameSaveManager.Instance.HasSave();
            }
        }

        private Texture2D GetSolidTexture()
        {
            if (solidTex == null)
            {
                solidTex = Texture2D.whiteTexture;
            }
            return solidTex;
        }

        public void StartNewGame()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResetNewGame();
            }
            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.StartNewGame();
            }
            SceneManager.LoadScene(FIRST_LEVEL_SCENE);
        }

        public void ContinueGame()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadSavedGame(FIRST_LEVEL_SCENE);
            }
            else if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.LoadOrCreate();
                string target = string.IsNullOrWhiteSpace(GameSaveManager.Instance.State.CurrentSceneName)
                    ? FIRST_LEVEL_SCENE
                    : GameSaveManager.Instance.State.CurrentSceneName;
                SceneManager.LoadScene(target);
            }
        }

        public void QuitGame()
        {
            Debug.Log("[Memento Mori] Saliendo del juego...");
            Application.Quit();
        }

        private void DrawRect(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, GetSolidTexture());
        }

        private void DrawBorder(Rect r, float thickness, Color c)
        {
            DrawRect(new Rect(r.x, r.y, r.width, thickness), c);
            DrawRect(new Rect(r.x, r.yMax - thickness, r.width, thickness), c);
            DrawRect(new Rect(r.x, r.y, thickness, r.height), c);
            DrawRect(new Rect(r.xMax - thickness, r.y, thickness, r.height), c);
        }

        private bool DrawMenuButton(Rect r, string label, Color accentColor)
        {
            bool hovered = r.Contains(Event.current.mousePosition);
            Color bg = hovered
                ? new Color(accentColor.r * 0.28f + 0.08f, accentColor.g * 0.28f + 0.08f, accentColor.b * 0.28f + 0.12f, 0.98f)
                : new Color(0.07f, 0.08f, 0.13f, 0.94f);
            Color border = hovered ? accentColor : new Color(accentColor.r, accentColor.g, accentColor.b, 0.55f);

            DrawRect(r, bg);
            DrawBorder(r, hovered ? 2f : 1.2f, border);

            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            style.normal.textColor = hovered ? Color.white : new Color(0.88f, 0.92f, 0.98f);
            GUI.color = Color.white;
            GUI.Label(r, hovered ? $"▸  {label}  ◂" : label, style);

            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private void OnGUI()
        {
            float sw = Screen.width;
            float sh = Screen.height;
            float t = Time.unscaledTime;

            // 1. Fondo atmosférico oscuro con degradado vertical suave (sin cortes duros)
            const int gradientSteps = 24;
            float stripH = sh / gradientSteps + 1f;
            Color topCol = new Color(0.025f, 0.032f, 0.065f, 1f);
            Color midCol = new Color(0.055f, 0.035f, 0.095f, 1f);
            Color botCol = new Color(0.018f, 0.016f, 0.035f, 1f);
            for (int i = 0; i < gradientSteps; i++)
            {
                float u = i / (float)(gradientSteps - 1);
                Color c = u < 0.6f
                    ? Color.Lerp(topCol, midCol, u / 0.6f)
                    : Color.Lerp(midCol, botCol, (u - 0.6f) / 0.4f);
                DrawRect(new Rect(0f, i * (sh / gradientSteps), sw, stripH), c);
            }

            // 2. Motas de luz flotantes (Ecos ambientales)
            if (motes != null)
            {
                for (int i = 0; i < motes.Length; i++)
                {
                    MenuMote m = motes[i];
                    float y = ((m.yNorm - t * m.speed) % 1f + 1f) % 1f;
                    float x = m.xNorm + Mathf.Sin(t * 0.9f + m.phase) * 0.015f;
                    float pulse = 0.35f + 0.45f * Mathf.Sin(t * 1.8f + m.phase);
                    Color mc = m.isCyan
                        ? new Color(0.32f, 0.85f, 1f, pulse)
                        : new Color(0.68f, 0.36f, 0.98f, pulse);
                    DrawRect(new Rect(x * sw, y * sh, m.size, m.size), mc);
                }
            }

            // 3. Panel central gótico con doble marco
            float panelW = Mathf.Min(600f, sw - 40f);
            float panelH = hasSavedGame ? 430f : 385f;
            Rect panelRect = new Rect((sw - panelW) / 2f, (sh - panelH) / 2f - 10f, panelW, panelH);

            // Sombra exterior y aura suave
            DrawRect(new Rect(panelRect.x - 10f, panelRect.y - 10f, panelRect.width + 20f, panelRect.height + 20f),
                new Color(0.25f, 0.12f, 0.45f, 0.16f + 0.06f * Mathf.Sin(t * 1.5f)));
            DrawRect(panelRect, new Color(0.05f, 0.055f, 0.095f, 0.95f));
            DrawBorder(panelRect, 2f, new Color(0.58f, 0.34f, 0.92f, 0.9f));
            DrawBorder(new Rect(panelRect.x + 6f, panelRect.y + 6f, panelRect.width - 12f, panelRect.height - 12f),
                1f, new Color(0.28f, 0.78f, 0.96f, 0.45f));

            // 4. Título con sombra y ornamento
            GUI.color = Color.white;
            GUIStyle shadowTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            shadowTitleStyle.normal.textColor = new Color(0.02f, 0.02f, 0.05f, 0.9f);
            GUI.Label(new Rect(panelRect.x + 2f, panelRect.y + 30f, panelW, 46f), "MEMENTO MORI", shadowTitleStyle);

            GUIStyle titleStyle = new GUIStyle(shadowTitleStyle);
            titleStyle.normal.textColor = new Color(0.95f, 0.97f, 1f);
            GUI.Label(new Rect(panelRect.x, panelRect.y + 28f, panelW, 46f), "MEMENTO MORI", titleStyle);

            GUIStyle subStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            subStyle.normal.textColor = new Color(0.38f, 0.88f, 1f);
            GUI.Label(new Rect(panelRect.x, panelRect.y + 76f, panelW, 24f), "✦  EL ECO DE LAS SOMBRAS  ✦", subStyle);

            // Línea divisoria ornamental
            DrawRect(new Rect(panelRect.x + 70f, panelRect.y + 112f, panelW - 140f, 1f), new Color(0.55f, 0.42f, 0.9f, 0.55f));

            GUI.color = Color.white;
            GUIStyle descStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter
            };
            descStyle.normal.textColor = new Color(0.75f, 0.8f, 0.88f);
            GUI.Label(new Rect(panelRect.x + 48f, panelRect.y + 124f, panelW - 96f, 44f),
                "Recupera tus Fragmentos de Memoria en la Dimensión Intermedia antes de sucumbir al olvido.", descStyle);

            // 5. Botones estilizados
            float btnW = 260f;
            float btnH = 42f;
            float btnX = panelRect.x + (panelW - btnW) / 2f;
            float btnY = panelRect.y + 188f;

            if (hasSavedGame)
            {
                if (DrawMenuButton(new Rect(btnX, btnY, btnW, btnH), "Continuar", new Color(0.32f, 0.86f, 1f)))
                {
                    ContinueGame();
                }
                btnY += 54f;
            }

            if (DrawMenuButton(new Rect(btnX, btnY, btnW, btnH), "Jugar", new Color(0.66f, 0.35f, 0.98f)))
            {
                StartNewGame();
            }
            btnY += 54f;

            if (DrawMenuButton(new Rect(btnX, btnY, btnW, 38f), "Salir", new Color(0.88f, 0.28f, 0.38f)))
            {
                QuitGame();
            }

            // 6. Pie de pantalla con versión y controles básicos
            GUI.color = Color.white;
            GUIStyle footerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter
            };
            footerStyle.normal.textColor = new Color(0.55f, 0.62f, 0.74f, 0.9f);
            GUI.Label(new Rect(0, sh - 34f, sw, 24f),
                "v0.3.0   •   [A/D] Mover   •   [Espacio] Saltar   •   [Q / Clic] Guadaña   •   [F] Hablar   •   [Esc] Pausa",
                footerStyle);
        }
    }
}
