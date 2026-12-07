using UnityEngine;
using MementoMori.Enemies;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class BossArenaTrigger : MonoBehaviour
    {
        [SerializeField] private GreaterShadowBoss targetBoss;

        public void SetBoss(GreaterShadowBoss boss)
        {
            targetBoss = boss;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player") && targetBoss != null && !targetBoss.IsDead)
            {
                targetBoss.StartCombat();
                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
            }
        }
    }
}
