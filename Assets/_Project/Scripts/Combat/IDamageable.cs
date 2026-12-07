using UnityEngine;

namespace MementoMori.Combat
{
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector2 hitDirection);
    }
}
