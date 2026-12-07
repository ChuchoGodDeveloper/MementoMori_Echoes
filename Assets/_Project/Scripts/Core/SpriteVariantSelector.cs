using UnityEngine;

namespace MementoMori.Core
{
    /// <summary>
    /// Selecciona aleatoriamente una variante visual de Sprite[] al instanciarse,
    /// sin alterar físicas, colliders ni lógica de combate.
    /// </summary>
    public class SpriteVariantSelector : MonoBehaviour
    {
        [SerializeField] private Sprite[] variants;

        public Sprite[] Variants => variants;
        public Sprite ActiveSprite { get; private set; }

        private void Awake()
        {
            ApplyVariant(-1);
        }

        public void Configure(params Sprite[] sprites)
        {
            variants = sprites;
            ApplyVariant(0);
        }

        public void ApplyVariant(int index = -1)
        {
            if (variants == null || variants.Length == 0) return;
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr == null) return;

            int chosen = index >= 0 && index < variants.Length
                ? index
                : Random.Range(0, variants.Length);

            if (variants[chosen] != null)
            {
                sr.sprite = variants[chosen];
                ActiveSprite = variants[chosen];
            }
        }
    }
}
