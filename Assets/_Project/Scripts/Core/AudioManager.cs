using UnityEngine;

namespace MementoMori.Core
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioClip jumpClip;
        private AudioClip dashClip;
        private AudioClip slashClip;
        private AudioClip hitClip;
        private AudioClip orbClip;
        private AudioClip damageClip;
        private AudioClip chimeClip;
        private AudioClip victoryClip;
        private AudioClip healStartClip;
        private AudioClip healCompleteClip;
        private AudioClip healInterruptClip;
        private AudioClip postureBreakClip;
        private AudioClip memoryRendClip;
        private AudioClip explosionClip;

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
                DontDestroyOnLoad(gameObject);
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.volume = 0.35f;
                GenerateProceduralClips();
            }
        }

        private void GenerateProceduralClips()
        {
            jumpClip = CreateSweepClip("SFX_Jump", 0.12f, 260f, 520f, false);
            dashClip = CreateNoiseBurstClip("SFX_Dash", 0.14f);
            slashClip = CreateSweepClip("SFX_Slash", 0.10f, 680f, 220f, true);
            hitClip = CreateSweepClip("SFX_Hit", 0.09f, 190f, 70f, true);
            orbClip = CreateSweepClip("SFX_Orb", 0.18f, 540f, 880f, false);
            damageClip = CreateSweepClip("SFX_Damage", 0.22f, 180f, 65f, true);
            chimeClip = CreateChordClip("SFX_Chime", 0.35f, new float[] { 523.25f, 659.25f, 783.99f });
            victoryClip = CreateChordClip("SFX_Victory", 0.75f, new float[] { 261.63f, 329.63f, 392.00f, 523.25f });
            healStartClip = CreateSweepClip("SFX_HealStart", 0.25f, 320f, 480f, false);
            healCompleteClip = CreateChordClip("SFX_HealComplete", 0.42f, new float[] { 440f, 554.37f, 659.25f });
            healInterruptClip = CreateSweepClip("SFX_HealInterrupt", 0.14f, 420f, 140f, true);
            postureBreakClip = CreateSweepClip("SFX_PostureBreak", 0.22f, 920f, 180f, true);
            memoryRendClip = CreateSweepClip("SFX_MemoryRend", 0.28f, 760f, 160f, true);
            explosionClip = CreateSweepClip("SFX_Explosion", 0.32f, 140f, 42f, true);
        }

        public void PlayJump() => PlayClip(jumpClip, 0.8f);
        public void PlayDash() => PlayClip(dashClip, 0.75f);
        public void PlayScytheSlash() => PlayClip(slashClip, 0.85f);
        public void PlayHit() => PlayClip(hitClip, 1.0f);
        public void PlayLightOrb() => PlayClip(orbClip, 0.8f);
        public void PlayDamage() => PlayClip(damageClip, 1.0f);
        public void PlayCheckpointOrFragment() => PlayClip(chimeClip, 0.9f);
        public void PlayBossDefeated() => PlayClip(victoryClip, 1.0f);
        public void PlayHealStart() => PlayClip(healStartClip, 0.65f);
        public void PlayHealComplete() => PlayClip(healCompleteClip, 0.9f);
        public void PlayHealInterrupt() => PlayClip(healInterruptClip, 0.85f);
        public void PlayPostureBreak() => PlayClip(postureBreakClip, 1.0f);
        public void PlayMemoryRend() => PlayClip(memoryRendClip, 0.95f);
        public void PlayExplosion() => PlayClip(explosionClip, 1.0f);

        private void PlayClip(AudioClip clip, float volumeScale)
        {
            if (!Application.isPlaying || sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, volumeScale);
        }

        private static AudioClip CreateSweepClip(string name, float duration, float startFreq, float endFreq, bool squareMix)
        {
            int sampleRate = 22050;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = 1f - t;
                float wave = Mathf.Sin(phase);
                if (squareMix) wave = Mathf.Lerp(wave, Mathf.Sign(wave), 0.35f);
                data[i] = wave * env * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseBurstClip(string name, float duration)
        {
            int sampleRate = 22050;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            float prev = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = (1f - t);
                float raw = Random.Range(-1f, 1f);
                prev = Mathf.Lerp(prev, raw, 0.35f);
                data[i] = prev * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(string name, float duration, float[] freqs)
        {
            int sampleRate = 22050;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float timeSec = (float)i / sampleRate;
                float env = Mathf.Exp(-3.5f * t);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * timeSec);
                }
                data[i] = (sum / freqs.Length) * env * 0.6f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
