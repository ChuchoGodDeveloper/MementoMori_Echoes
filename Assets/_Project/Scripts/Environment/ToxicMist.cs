using UnityEngine;
using MementoMori.Combat;
using MementoMori.Player;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class ToxicMist : MonoBehaviour
    {
        [Header("Niebla Tóxica (Peligro de Abismo)")]
        [SerializeField] private float hazardDamage = 20f;
        [SerializeField] private float triggerCooldown = 0.6f;

        private float nextDamageTime;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            HandleMistContact(collision);
        }

        private void OnTriggerStay2D(Collider2D collision)
        {
            HandleMistContact(collision);
        }

        private void HandleMistContact(Collider2D collision)
        {
            if (Time.time < nextDamageTime || !collision.CompareTag("Player")) return;

            nextDamageTime = Time.time + triggerCooldown;

            if (collision.TryGetComponent<IDamageable>(out var damageable))
            {
                damageable.TakeDamage(hazardDamage, Vector2.up);
            }

            // Si Lúmen sobrevive al contacto con la niebla tóxica, regresarlo a tierra firme segura
            // para evitar que quede atrapado o caiga al vacío infinito.
            if (collision.TryGetComponent<PlayerStats>(out var stats) && !stats.IsDead)
            {
                if (collision.TryGetComponent<PlayerController2D>(out var controller))
                {
                    controller.ReturnToSafeGround();
                }
            }
        }
    }
}
