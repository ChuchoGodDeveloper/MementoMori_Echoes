using UnityEngine;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxBackground : MonoBehaviour
    {
        [SerializeField] private float parallaxFactorX = 0.35f;
        [SerializeField] private float parallaxFactorY = 0.2f;
        [SerializeField] private Vector3 baseOffset = new Vector3(0f, 0f, 10f);

        private Transform camTransform;
        private Vector3 lastCamPos;

        public void Configure(float factorX, float factorY, Vector3 offset)
        {
            parallaxFactorX = factorX;
            parallaxFactorY = factorY;
            baseOffset = offset;
        }

        private void Start()
        {
            if (Camera.main != null)
            {
                camTransform = Camera.main.transform;
                lastCamPos = camTransform.position;
                transform.position = new Vector3(
                    camTransform.position.x + baseOffset.x,
                    camTransform.position.y + baseOffset.y,
                    baseOffset.z
                );
            }
        }

        private void LateUpdate()
        {
            if (camTransform == null)
            {
                if (Camera.main != null)
                {
                    camTransform = Camera.main.transform;
                    lastCamPos = camTransform.position;
                }
                else return;
            }

            Vector3 delta = camTransform.position - lastCamPos;
            transform.position += new Vector3(delta.x * (1f - parallaxFactorX), delta.y * (1f - parallaxFactorY), 0f);
            lastCamPos = camTransform.position;
        }
    }
}
