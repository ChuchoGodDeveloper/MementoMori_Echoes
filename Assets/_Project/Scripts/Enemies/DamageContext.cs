using UnityEngine;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Metadatos unificados de impacto para resolver escudo frontal, postura, Parry y MemoryRend.
    /// </summary>
    public struct DamageContext
    {
        public float Damage;
        public float PostureDamage;
        public Vector2 HitDirection;
        public bool IsParryRiposte;
        public bool IsMemoryRend;
        public bool BypassesShield;

        public static DamageContext FromBasicHit(float damage, Vector2 hitDirection, float postureDamage = 15f)
        {
            return new DamageContext
            {
                Damage = damage,
                PostureDamage = postureDamage,
                HitDirection = hitDirection,
                IsParryRiposte = false,
                IsMemoryRend = false,
                BypassesShield = false
            };
        }
    }
}
