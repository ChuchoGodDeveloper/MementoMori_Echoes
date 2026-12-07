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

        private DialogueUIController boundDialogueUi;

        public void TriggerDialogueInput()
        {
            DialogueUIController ui = boundDialogueUi != null ? boundDialogueUi : FindAnyObjectByType<DialogueUIController>();
            if (ui != null && ui != boundDialogueUi)
            {
                boundDialogueUi = ui;
                boundDialogueUi.OnDialogueClosed -= HandleUiDialogueClosed;
                boundDialogueUi.OnDialogueClosed += HandleUiDialogueClosed;
            }

            if (!isTalking)
            {
                if (ui != null && !ui.IsOpen)
                {
                    ProgressionState state = GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null;
                    ui.StartDialogue(GuardianDialogueFactory.CreateGuardianTree(), state);
                }
                isTalking = true;
                currentDialogueIndex = 0;
            }
            else
            {
                if (ui != null && ui.IsOpen && ui.IsTyping)
                {
                    ui.RevealAll();
                }
                else if (ui != null && ui.IsOpen && ui.AvailableChoices.Count == 0)
                {
                    ui.CloseDialogue();
                    isTalking = false;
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
            }
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool("IsTalking", isTalking);
        }

        private void HandleUiDialogueClosed()
        {
            isTalking = false;
            currentDialogueIndex = 0;
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool("IsTalking", false);
        }

        private void OnDestroy()
        {
            if (boundDialogueUi != null)
            {
                boundDialogueUi.OnDialogueClosed -= HandleUiDialogueClosed;
            }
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
            if (playerInRange && !isTalking && !DialogueUIController.IsAnyDialogueOpen
                && (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return)))
            {
                TriggerDialogueInput();
            }
        }

        private void OnGUI()
        {
            if (!playerInRange || isTalking || DialogueUIController.IsAnyDialogueOpen) return;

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
    }
}
