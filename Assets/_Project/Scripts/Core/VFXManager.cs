using UnityEngine;

namespace MementoMori.Core
{
    public class VFXManager : MonoBehaviour
    {
        public static VFXManager Instance { get; private set; }

        [SerializeField] private Color ambientMoteColor = new Color(0.4f, 0.85f, 1f, 0.45f);
        [SerializeField] private Sprite impactBurstSprite;

        public Sprite ImpactBurstSprite => impactBurstSprite;

        public void ConfigureArtSprites(Sprite burstSprite)
        {
            if (burstSprite != null) impactBurstSprite = burstSprite;
        }

        private Material particleMaterial;
        private ParticleSystem ambientSystem;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (Application.isPlaying)
            {
                CreateDefaultParticleMaterial();
                CreateAmbientMotes(ambientMoteColor);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetAmbientColor(Color color)
        {
            ambientMoteColor = color;
            if (Application.isPlaying && ambientSystem != null)
            {
                var main = ambientSystem.main;
                main.startColor = ambientMoteColor;
            }
        }

        private void CreateDefaultParticleMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("UI/Default");
            particleMaterial = new Material(shader);

            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    float dx = (x - 7.5f) / 7.5f;
                    float dy = (y - 7.5f) / 7.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d < 1f ? Mathf.Pow(1f - d, 1.8f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            particleMaterial.mainTexture = tex;
        }

        public void CreateAmbientMotes(Color tint)
        {
            if (!Application.isPlaying) return;
            if (ambientSystem != null) return;

            GameObject go = new GameObject("AmbientMotes_VFX");
            go.transform.SetParent(transform);
            if (Camera.main != null)
            {
                go.transform.position = new Vector3(Camera.main.transform.position.x, Camera.main.transform.position.y, 0f);
            }

            ambientSystem = go.AddComponent<ParticleSystem>();
            var main = ambientSystem.main;
            main.loop = true;
            main.startLifetime = 4.5f;
            main.startSpeed = 0.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = tint;
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ambientSystem.emission;
            emission.rateOverTime = 12f;

            var shape = ambientSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 14f, 1f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && particleMaterial != null)
            {
                renderer.sharedMaterial = particleMaterial;
                renderer.sortingOrder = 7;
            }
        }

        private void LateUpdate()
        {
            if (ambientSystem != null && Camera.main != null)
            {
                ambientSystem.transform.position = new Vector3(Camera.main.transform.position.x, Camera.main.transform.position.y, 0f);
            }
        }

        public void SpawnSlashTrail(Vector3 pos, Vector2 direction)
        {
            SpawnBurst(pos, new Color(0.35f, 0.95f, 1f, 0.95f), 14, 0.22f, 4.5f, 0.22f, direction);
        }

        public void SpawnHitSparks(Vector3 pos)
        {
            SpawnBurst(pos, new Color(1f, 0.85f, 0.35f, 1f), 16, 0.28f, 6.5f, 0.16f, Vector2.up);
            SpawnImpactSpriteFlash(pos, 0.18f, 0.85f);
        }

        private void SpawnImpactSpriteFlash(Vector3 pos, float duration, float scale)
        {
            if (impactBurstSprite == null) return;
            GameObject flash = new GameObject("VFX_ImpactSprite");
            flash.transform.position = pos;
            flash.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = flash.AddComponent<SpriteRenderer>();
            sr.sprite = impactBurstSprite;
            sr.sortingOrder = 6;
            if (Application.isPlaying) Destroy(flash, duration);
        }

        public void SpawnDashAfterimage(Vector3 pos)
        {
            SpawnBurst(pos, new Color(0.4f, 0.9f, 1f, 0.7f), 10, 0.25f, 2.2f, 0.32f, Vector2.zero);
        }

        public void SpawnDust(Vector3 pos)
        {
            SpawnBurst(pos, new Color(0.7f, 0.75f, 0.85f, 0.55f), 8, 0.3f, 2.0f, 0.18f, Vector2.up);
        }

        public void SpawnHealChannelAura(Vector3 pos)
        {
            SpawnBurst(pos, new Color(0.38f, 0.62f, 1f, 0.85f), 14, 0.45f, 2.6f, 0.22f, Vector2.up);
        }

        public void SpawnHealCompleteFlash(Vector3 pos)
        {
            SpawnBurst(pos, new Color(0.55f, 0.92f, 1f, 1f), 22, 0.40f, 5.2f, 0.28f, Vector2.up);
        }

        public void SpawnHealInterruptScatter(Vector3 pos)
        {
            SpawnBurst(pos, new Color(0.85f, 0.35f, 0.45f, 0.9f), 12, 0.25f, 4.8f, 0.18f, Vector2.zero);
        }

        public void SpawnPostureBreakSparks(Vector3 pos)
        {
            SpawnBurst(pos, new Color(1f, 0.82f, 0.28f, 1f), 24, 0.36f, 7.5f, 0.24f, Vector2.up);
            SpawnBurst(pos, new Color(0.66f, 0.33f, 0.97f, 0.95f), 14, 0.30f, 5.5f, 0.22f, Vector2.zero);
        }

        public void SpawnMemoryRendWave(Vector3 pos, Vector2 direction)
        {
            Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            SpawnBurst(pos, new Color(0.66f, 0.33f, 0.97f, 1f), 20, 0.32f, 8.5f, 0.30f, dir);
            SpawnBurst(pos, new Color(0.23f, 0.51f, 0.96f, 0.9f), 14, 0.28f, 6.5f, 0.24f, dir);
        }

        public void SpawnShadowExplosion(Vector3 pos, float radius = 2.5f)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(radius * 10f), 14, 36);
            SpawnBurst(pos, new Color(0.75f, 0.22f, 0.92f, 0.95f), count, 0.38f, radius * 3.0f, 0.28f, Vector2.zero);
        }

        private void SpawnBurst(Vector3 pos, Color color, int count, float lifetime, float speed, float size, Vector2 dir)
        {
            if (!Application.isPlaying) return;

            GameObject go = new GameObject("VFX_Burst");
            go.transform.position = pos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = 0.2f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            if (dir.sqrMagnitude > 0.01f)
            {
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.x = dir.x * speed * 0.5f;
                vel.y = dir.y * speed * 0.5f;
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && particleMaterial != null)
            {
                renderer.sharedMaterial = particleMaterial;
                renderer.sortingOrder = 8;
            }

            ps.Play();
            Destroy(go, lifetime + 0.2f);
        }
    }
}
