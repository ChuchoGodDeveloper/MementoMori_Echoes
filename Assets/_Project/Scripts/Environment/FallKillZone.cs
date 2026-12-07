using UnityEngine;
using MementoMori.Combat;
using MementoMori.Player;

namespace MementoMori.Environment
{
    /// <summary>
    /// Red de seguridad bajo la cota mínima del nivel: si Lúmen cae fuera del mapa,
    /// aplica daño y lo devuelve al último suelo seguro.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class FallKillZone : MonoBehaviour
    {
        [SerializeField] private float fallDamage = 20f;
        [SerializeField] private float triggerCooldown = 0.5f;

        private float nextTriggerTime = 0f;

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleFall(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandleFall(other);
        }

        private void HandleFall(Collider2D other)
        {
            if (other == null || Time.time < nextTriggerTime || !other.CompareTag("Player")) return;

            nextTriggerTime = Time.time + triggerCooldown;

            if (other.TryGetComponent<IDamageable>(out var damageable))
            {
                damageable.TakeDamage(fallDamage, Vector2.up);
            }

            if (other.TryGetComponent<PlayerStats>(out var stats) && !stats.IsDead)
            {
                if (other.TryGetComponent<PlayerController2D>(out var controller))
                {
                    controller.ReturnToSafeGround();
                }
            }
        }
    }
}
