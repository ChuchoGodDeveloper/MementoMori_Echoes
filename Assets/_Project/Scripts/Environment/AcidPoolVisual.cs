using UnityEngine;

namespace MementoMori.Environment
{
    /// <summary>
    /// Visual pixel art estilo Dead Cells para charcos de ácido/veneno:
    /// textura procedural Point/Uncompressed con degradado vertical (#0E3B1E -> #22A83B -> #7DFF3B/#C8FF6B),
    /// crestas pixeladas animadas en la superficie y partículas ligeras de burbujas/vapor.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AcidPoolVisual : MonoBehaviour
    {
        private static readonly Color DeepSwamp = new Color32(0x0E, 0x3B, 0x1E, 0xF5);
        private static readonly Color MidToxic = new Color32(0x22, 0xA8, 0x3B, 0xEC);
        private static readonly Color NeonAcid = new Color32(0x7D, 0xFF, 0x3B, 0xF8);
        private static readonly Color FoamHighlight = new Color32(0xC8, 0xFF, 0x6B, 0xFF);

        [SerializeField] private Vector2 poolSize = new Vector2(12f, 1.6f);
        [SerializeField] private int sortingOrder = -2;

        private SpriteRenderer sr;
        private Texture2D runtimeTex;
        private Color32[] pixelBuffer;
        private int texWidth = 64;
        private int texHeight = 24;
        private float animTimer = 0f;
        private ParticleSystem bubbleParticles;

        public void Configure(Vector2 size, int order = -2)
        {
            poolSize = new Vector2(Mathf.Max(0.5f, size.x), Mathf.Max(0.4f, size.y));
            sortingOrder = order;
            ApplyVisual();
        }

        private void Awake()
        {
            ApplyVisual();
            if (Application.isPlaying)
            {
                EnsureBubbleParticles();
            }
        }

        private void OnDestroy()
        {
            if (runtimeTex != null)
            {
                if (Application.isPlaying) Destroy(runtimeTex);
                else DestroyImmediate(runtimeTex);
            }
        }

        public void ApplyVisual()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) return;

            if (runtimeTex == null)
            {
                runtimeTex = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Repeat
                };
                pixelBuffer = new Color32[texWidth * texHeight];
            }

            PaintSurfacePixels(0f);

            float exactVerticalPpu = texHeight / Mathf.Max(0.4f, poolSize.y);
            Sprite sprite = Sprite.Create(
                runtimeTex,
                new Rect(0, 0, texWidth, texHeight),
                new Vector2(0.5f, 0.5f),
                exactVerticalPpu,
                0,
                SpriteMeshType.FullRect);

            transform.localScale = Vector3.one;
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = poolSize;
            sr.color = Color.white;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = sortingOrder;
        }

        private void Update()
        {
            if (!Application.isPlaying || runtimeTex == null) return;
            animTimer += Time.deltaTime;
            if (animTimer >= 0.08f)
            {
                animTimer = 0f;
                PaintSurfacePixels(Time.time);
            }
        }

        private void PaintSurfacePixels(float time)
        {
            for (int y = 0; y < texHeight; y++)
            {
                float ny = (float)y / (texHeight - 1);
                for (int x = 0; x < texWidth; x++)
                {
                    float wave = Mathf.Sin((x / (float)texWidth) * Mathf.PI * 6f + time * 3.2f) * 0.055f
                               + Mathf.Cos((x / (float)texWidth) * Mathf.PI * 10f - time * 2.1f) * 0.03f;
                    float crestY = 0.84f + wave;

                    Color c;
                    if (ny > crestY + 0.06f)
                    {
                        c = new Color(0f, 0f, 0f, 0f);
                    }
                    else if (ny >= crestY)
                    {
                        bool brightCrest = ((x + Mathf.FloorToInt(time * 5f)) % 5 == 0) || ny >= crestY + 0.025f;
                        c = brightCrest ? FoamHighlight : NeonAcid;
                    }
                    else if (ny >= 0.56f)
                    {
                        float t = (ny - 0.56f) / Mathf.Max(0.01f, crestY - 0.56f);
                        c = Color.Lerp(MidToxic, NeonAcid, t * 0.65f);
                    }
                    else
                    {
                        float t = ny / 0.56f;
                        c = Color.Lerp(DeepSwamp, MidToxic, t);
                    }

                    pixelBuffer[y * texWidth + x] = c;
                }
            }

            runtimeTex.SetPixels32(pixelBuffer);
            runtimeTex.Apply(false, false);
        }

        private void EnsureBubbleParticles()
        {
            if (bubbleParticles != null) return;
            Transform existing = transform.Find("AcidBubbles_PS");
            GameObject psGo = existing != null ? existing.gameObject : new GameObject("AcidBubbles_PS");
            psGo.transform.SetParent(transform, false);
            psGo.transform.localPosition = new Vector3(0f, poolSize.y * 0.32f, 0f);

            bubbleParticles = psGo.GetComponent<ParticleSystem>();
            if (bubbleParticles == null) bubbleParticles = psGo.AddComponent<ParticleSystem>();

            var main = bubbleParticles.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(NeonAcid, FoamHighlight);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;

            var emission = bubbleParticles.emission;
            emission.rateOverTime = Mathf.Clamp(poolSize.x * 1.1f, 4f, 24f);

            var shape = bubbleParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(0.5f, poolSize.x * 0.9f), 0.15f, 0.1f);

            var renderer = psGo.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sortingLayerName = "Default";
                renderer.sortingOrder = sortingOrder + 1;
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) renderer.sharedMaterial = new Material(sh);
            }
        }
    }
}
