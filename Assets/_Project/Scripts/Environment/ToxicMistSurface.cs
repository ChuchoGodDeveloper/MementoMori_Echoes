using UnityEngine;

namespace MementoMori.Environment
{
    /// <summary>
    /// Superficie procedural de fluido ácido/niebla tóxica sin juntas de ladrillo,
    /// con borde superior luminoso (#34D399 / #10B981) y animación sutil de oleaje.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ToxicMistSurface : MonoBehaviour
    {
        private static readonly Color CrestGlow = new Color(0.204f, 0.827f, 0.600f, 0.96f);   // #34D399
        private static readonly Color MidAcid = new Color(0.063f, 0.725f, 0.506f, 0.90f);     // #10B981
        private static readonly Color DeepAcid = new Color(0.024f, 0.240f, 0.175f, 0.96f);    // #063D2D

        [SerializeField] private float waveSpeed = 1.6f;
        [SerializeField] private float waveAmplitude = 0.045f;

        private SpriteRenderer sr;
        private Material runtimeMat;
        private Vector3 baseLocalPos;
        private bool initialized;

        private void Awake()
        {
            ApplySurfaceVisual();
        }

        public void ApplySurfaceVisual()
        {
            if (initialized) return;
            initialized = true;
            baseLocalPos = transform.localPosition;

            sr = GetComponent<SpriteRenderer>();
            if (sr == null) return;

            Texture2D tex = BuildAcidTexture(128, 64);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f);
            Vector2 targetSize = sr.size.sqrMagnitude > 0.01f ? sr.size : new Vector2(12f, 2f);

            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Simple;
            sr.color = Color.white;
            sr.sortingOrder = 6;

            float worldW = targetSize.x / (tex.width / 32f);
            float worldH = targetSize.y / (tex.height / 32f);
            transform.localScale = new Vector3(worldW, worldH, 1f);

            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                runtimeMat = new Material(shader);
                sr.sharedMaterial = runtimeMat;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float bob = Mathf.Sin(Time.time * waveSpeed) * waveAmplitude;
            transform.localPosition = new Vector3(baseLocalPos.x, baseLocalPos.y + bob, baseLocalPos.z);

            if (sr != null)
            {
                float pulse = 0.92f + 0.08f * Mathf.Sin(Time.time * (waveSpeed * 1.7f));
                sr.color = new Color(pulse, 1f, pulse, 1f);
            }
        }

        private static Texture2D BuildAcidTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < height; y++)
            {
                float ny = (float)y / (height - 1);
                for (int x = 0; x < width; x++)
                {
                    float nx = (float)x / width;
                    float wave = Mathf.Sin(nx * Mathf.PI * 4f) * 0.06f + Mathf.Cos(nx * Mathf.PI * 6f) * 0.03f;
                    float crestHeight = 0.86f + wave;

                    Color c;
                    if (ny > crestHeight + 0.06f)
                    {
                        float fade = Mathf.Clamp01(1f - (ny - (crestHeight + 0.06f)) / 0.08f);
                        c = new Color(CrestGlow.r, CrestGlow.g, CrestGlow.b, CrestGlow.a * fade);
                    }
                    else if (ny >= crestHeight - 0.08f)
                    {
                        float t = Mathf.InverseLerp(crestHeight - 0.08f, crestHeight + 0.06f, ny);
                        c = Color.Lerp(MidAcid, CrestGlow, t);
                    }
                    else
                    {
                        float t = Mathf.Clamp01(ny / Mathf.Max(0.01f, crestHeight - 0.08f));
                        float bubble = Mathf.Sin(nx * 25.13f + ny * 12.56f) * 0.04f;
                        c = Color.Lerp(DeepAcid, MidAcid, Mathf.Clamp01(t + bubble));
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return tex;
        }
    }
}
