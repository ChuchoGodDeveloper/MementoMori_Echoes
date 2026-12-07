using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Core;
using MementoMori.Persistence;

namespace MementoMori.UI
{
    public class MainMenuController : MonoBehaviour
    {
        private const string FIRST_LEVEL_SCENE = "BosqueDelOlvido_Tutorial";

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

        private void OnGUI()
        {
            float panelW = Mathf.Min(560f, Screen.width - 40f);
            float panelH = 340f;
            Rect panelRect = new Rect((Screen.width - panelW) / 2f, (Screen.height - panelH) / 2f, panelW, panelH);

            GUI.color = new Color(0.05f, 0.06f, 0.1f, 0.94f);
            GUI.Box(panelRect, "");
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(panelRect.x + 30f, panelRect.y + 30f, panelW - 60f, panelH - 60f));

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            titleStyle.normal.textColor = new Color(0.92f, 0.96f, 1f);
            GUILayout.Label("MEMENTO MORI", titleStyle);

            GUIStyle subStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Italic,
                alignment = TextAnchor.MiddleCenter
            };
            subStyle.normal.textColor = new Color(0.4f, 0.85f, 1f);
            GUILayout.Label("El Eco de las Sombras", subStyle);

            GUILayout.Space(18);

            GUIStyle descStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter
            };
            descStyle.normal.textColor = new Color(0.72f, 0.76f, 0.84f);
            GUILayout.Label("Recupera tus Fragmentos de Memoria en la Dimensión Intermedia antes de sucumbir al olvido.", descStyle);

            GUILayout.Space(28);

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold
            };

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Jugar", btnStyle, GUILayout.Width(220f), GUILayout.Height(42f)))
            {
                StartNewGame();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(12);

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Salir", btnStyle, GUILayout.Width(220f), GUILayout.Height(36f)))
            {
                QuitGame();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }
    }
}
