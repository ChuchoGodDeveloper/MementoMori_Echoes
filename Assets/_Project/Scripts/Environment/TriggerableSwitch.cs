using UnityEngine;
using UnityEngine.Events;

namespace MementoMori.Environment
{
    public class TriggerableSwitch : MonoBehaviour, ISwitchTarget
    {
        [Header("Interruptor Místico")]
        [SerializeField] private bool isActivated = false;
        [SerializeField] private Color inactiveColor = Color.white;
        [SerializeField] private Color activatedColor = Color.cyan;
        [SerializeField] private SpriteRenderer runeRenderer;

        public UnityEvent onActivated = new UnityEvent();
        public bool IsActivated => isActivated;

        public void ActivateSwitch()
        {
            if (isActivated) return;

            isActivated = true;
            if (runeRenderer != null)
            {
                runeRenderer.color = activatedColor;
            }
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool("IsActivated", true);

            onActivated?.Invoke();
        }

        public void ResetSwitch()
        {
            isActivated = false;
            if (runeRenderer != null)
            {
                runeRenderer.color = inactiveColor;
            }
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool("IsActivated", false);
        }
    }
}
