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
        }

        public void PlayJump() => PlayClip(jumpClip, 0.8f);
        public void PlayDash() => PlayClip(dashClip, 0.75f);
        public void PlayScytheSlash() => PlayClip(slashClip, 0.85f);
        public void PlayHit() => PlayClip(hitClip, 1.0f);
        public void PlayLightOrb() => PlayClip(orbClip, 0.8f);
        public void PlayDamage() => PlayClip(damageClip, 1.0f);
        public void PlayCheckpointOrFragment() => PlayClip(chimeClip, 0.9f);
        public void PlayBossDefeated() => PlayClip(victoryClip, 1.0f);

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
