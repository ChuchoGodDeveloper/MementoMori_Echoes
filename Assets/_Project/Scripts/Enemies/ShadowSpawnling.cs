using UnityEngine;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Esbirro ligero invocado por CinderBroodmother.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class ShadowSpawnling : EnemyBase
    {
        [SerializeField] private float moveSpeed = 5.2f;
        private Transform playerTransform;
        private bool initialized = false;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            maxHealth = 20f;
            contactDamage = 12f;
            base.Awake();
            if (statsProfile == null)
            {
                postureSystem?.SetMaxPosture(25f);
            }
            else
            {
                moveSpeed = statsProfile.moveSpeed;
            }
        }

        public void ForceKillFromMaster()
        {
            if (!isDead)
            {
                Die();
            }
        }

        protected override void Update()
        {
            base.Update();
            if (isDead || IsGuardBroken) return;

            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
                if (playerTransform == null) return;
            }

            float dx = playerTransform.position.x - transform.position.x;
            facingDirection = dx >= 0f ? 1f : -1f;
            if (rb != null)
            {
                float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;
                rb.linearVelocity = new Vector2(facingDirection * moveSpeed * speedMult, rb.linearVelocity.y);
            }
        }
    }
}
