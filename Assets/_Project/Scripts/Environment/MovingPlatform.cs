using UnityEngine;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [Header("Plataforma Móvil de Precisión")]
        [SerializeField] private Vector3 moveOffset = new Vector3(4f, 0f, 0f);
        [SerializeField] private float speed = 2.2f;

        private Vector3 startPos;
        private Vector3 endPos;
        private Vector3 lastPosition;

        public Vector3 DeltaMovement { get; private set; }

        private void Start()
        {
            startPos = transform.position;
            endPos = startPos + moveOffset;
            lastPosition = startPos;
        }

        public void Configure(Vector3 offset, float moveSpeed)
        {
            moveOffset = offset;
            speed = moveSpeed;
            startPos = transform.position;
            endPos = startPos + moveOffset;
            lastPosition = startPos;
        }

        private void FixedUpdate()
        {
            float t = (Mathf.Sin(Time.time * speed) + 1f) * 0.5f;
            Vector3 nextPos = Vector3.Lerp(startPos, endPos, t);
            DeltaMovement = nextPos - lastPosition;
            transform.position = nextPos;
            lastPosition = nextPos;
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                collision.transform.position += DeltaMovement;
            }
        }
    }
}
