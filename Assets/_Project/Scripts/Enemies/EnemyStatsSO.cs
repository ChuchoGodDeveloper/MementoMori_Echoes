using UnityEngine;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Perfil ScriptableObject desacoplado con estadísticas, rangos, postura y flags tácticos de un enemigo.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyStats", menuName = "Memento Mori/Enemies/Enemy Stats")]
    public class EnemyStatsSO : ScriptableObject
    {
        [Header("Identidad")]
        public string enemyId = "enemy_default";
        public string displayName = "Sombra";
        public EnemyArchetypeRole role = EnemyArchetypeRole.MeleeSkirmisher;

        [Header("Combate y Postura")]
        public float maxHealth = 50f;
        public float maxPosture = 60f;
        public float contactDamage = 15f;
        public float attackDamage = 20f;
        public float knockbackResistance = 0f;
        public bool hasFrontalShield = false;
        public bool immuneToKnockbackWhileAttacking = false;

        [Header("Movimiento y Tiempos")]
        public float moveSpeed = 4.5f;
        public float detectionRange = 6.5f;
        public float attackRange = 2.0f;
        public float telegraphDuration = 0.35f;
        public float attackCooldown = 1.0f;
        public float staggerDuration = 1.2f;

        private void OnValidate()
        {
            ValidateAndClamp();
        }

        public void ValidateAndClamp()
        {
            enemyId ??= string.Empty;
            displayName ??= string.Empty;

            maxHealth = SanitizePositive(maxHealth, 50f, 1f);
            maxPosture = SanitizePositive(maxPosture, 60f, 1f);
            contactDamage = SanitizePositive(contactDamage, 15f, 0f);
            attackDamage = SanitizePositive(attackDamage, 20f, 0f);
            moveSpeed = SanitizePositive(moveSpeed, 4.5f, 0f);
            detectionRange = SanitizePositive(detectionRange, 6.5f, 0f);
            attackRange = SanitizePositive(attackRange, 2.0f, 0f);
            telegraphDuration = SanitizePositive(telegraphDuration, 0.35f, 0f);
            attackCooldown = SanitizePositive(attackCooldown, 1.0f, 0f);
            staggerDuration = SanitizePositive(staggerDuration, 1.2f, 0.1f);

            if (float.IsNaN(knockbackResistance) || float.IsInfinity(knockbackResistance))
            {
                knockbackResistance = 0f;
            }
            knockbackResistance = Mathf.Clamp01(knockbackResistance);
        }

        private static float SanitizePositive(float value, float fallback, float minValue)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return fallback;
            return Mathf.Max(minValue, value);
        }
    }
}
