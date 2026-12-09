using UnityEngine;
using MementoMori.Narrative;
using MementoMori.Persistence;
using MementoMori.UI;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class NPCGuardian : MonoBehaviour
    {
        [Header("El Guardián (Mentor Espiritual)")]
        [SerializeField] private string npcName = "El Guardián";
        [TextArea(3, 5)]
        [SerializeField] private string[] dialogueLines = new string[]
        {
            "Despierta, Lúmen... El purgatorio de la Dimensión Intermedia no perdona el olvido.",
            "Tus recuerdos han sido fracturados. Si tu memoria se extingue por completo, tu cuerpo sucumbirá y te transformarás en una de las sombras errantes que acechan este bosque.",
            "Blande tu Guadaña de Cristal para extraer energía de las sombras, y canaliza tus Orbes de Luz para activar las runas selladas.",
            "Busca el Fragmento de Memoria oculto en las profundidades de este bosque y cruza el umbral hacia las Cavernas del Lamento. Solo en la cima del Torreón del Juicio hallarás la redención... o tu condena."
        };

        private bool playerInRange = false;
        private bool isTalking = false;
        private int currentDialogueIndex = 0;
        private bool hasAutoTriggeredDialogue = false;

        public bool PlayerInRange => playerInRange;
        public bool IsTalking => isTalking;
        public bool HasAutoTriggeredDialogue => hasAutoTriggeredDialogue;
        public int CurrentDialogueIndex => currentDialogueIndex;
        public int TotalDialogueLines => dialogueLines != null ? dialogueLines.Length : 0;

        public void SetPlayerInRangeForTesting(bool inRange)
        {
            playerInRange = inRange;
        }

        public void TriggerDialogueInput()
        {
            DialogueUIController ui = FindAnyObjectByType<DialogueUIController>();
            if (ui != null && !isTalking && !ui.IsOpen)
            {
                ProgressionState state = GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null;
                ui.StartDialogue(GuardianDialogueFactory.CreateGuardianTree(), state);
            }

            if (!isTalking)
            {
                isTalking = true;
                currentDialogueIndex = 0;
            }
            else
            {
                currentDialogueIndex++;
                if (currentDialogueIndex >= dialogueLines.Length)
                {
                    isTalking = false;
                    currentDialogueIndex = 0;
                    if (ui != null && ui.IsOpen) ui.CloseDialogue();
                }
            }
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool("IsTalking", isTalking);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision != null && collision.CompareTag("Player"))
            {
                HandlePlayerEnteredRange();
            }
        }

        public void HandlePlayerEnteredRange()
        {
            playerInRange = true;
            if (!hasAutoTriggeredDialogue)
            {
                hasAutoTriggeredDialogue = true;
                if (!isTalking)
                {
                    TriggerDialogueInput();
                }
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                playerInRange = false;
                isTalking = false;
                currentDialogueIndex = 0;
            }
        }

        private void Update()
        {
            if (playerInRange && (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return)))
            {
                TriggerDialogueInput();
            }
        }

        private void OnGUI()
        {
            if (!playerInRange) return;

            if (!isTalking)
            {
                // Indicador flotante sobre el Guardián
                GUIStyle promptStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                promptStyle.normal.textColor = new Color(0.95f, 0.85f, 0.3f);

                Vector3 screenPos = Camera.main != null ? Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.8f) : new Vector3(Screen.width / 2, Screen.height / 2, 0);
                if (screenPos.z > 0)
                {
                    float width = 230f;
                    float height = 30f;
                    Rect rect = new Rect(screenPos.x - width / 2, Screen.height - screenPos.y - height / 2, width, height);
                    GUI.Box(rect, "[F] Hablar con El Guardián", promptStyle);
                }
            }
            else
            {
                // Caja de diálogo gótica en la parte inferior de la pantalla (muestra la historia completa de 4 líneas con [F])
                float boxWidth = Mathf.Min(700f, Screen.width - 40f);
                float boxHeight = 135f;
                Rect boxRect = new Rect((Screen.width - boxWidth) / 2, Screen.height - boxHeight - 25f, boxWidth, boxHeight);

                GUI.color = new Color(0.08f, 0.1f, 0.14f, 0.95f);
                GUI.Box(boxRect, "");
                GUI.color = Color.white;

                GUILayout.BeginArea(new Rect(boxRect.x + 20, boxRect.y + 12, boxRect.width - 40, boxRect.height - 24));

                GUIStyle nameStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold
                };
                nameStyle.normal.textColor = new Color(0.95f, 0.8f, 0.2f);
                GUILayout.Label($"— {npcName} —", nameStyle);

                GUILayout.Space(6);

                GUIStyle textStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    wordWrap = true
                };
                textStyle.normal.textColor = new Color(0.9f, 0.92f, 0.96f);
                GUILayout.Label(dialogueLines[currentDialogueIndex], textStyle);

                GUILayout.FlexibleSpace();

                GUIStyle continueStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleRight,
                    fontStyle = FontStyle.Italic
                };
                continueStyle.normal.textColor = new Color(0.6f, 0.65f, 0.75f);
                string contText = (currentDialogueIndex < dialogueLines.Length - 1) ? "Presiona [F] para continuar ▸" : "Presiona [F] para cerrar ✖";
                GUILayout.Label(contText, continueStyle);

                GUILayout.EndArea();
            }
        }
    }
}
