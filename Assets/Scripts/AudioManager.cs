using UnityEngine;

// Procedural arcade sound generator for Do Not Fall .io.
// Creates crisp retro/arcade sound effects dynamically at runtime,
// requiring zero external audio assets or audio clips!
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private AudioSource audioSource;

    private AudioClip jumpClip;
    private AudioClip tileWarningClip;
    private AudioClip tileDropClip;
    private AudioClip splashClip;
    private AudioClip countdownBeepClip;
    private AudioClip countdownGoClip;
    private AudioClip victoryClip;
    private AudioClip defeatClip;
    private AudioClip coinClip;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D UI/arcade audio

        GenerateClips();
    }

    private void GenerateClips()
    {
        jumpClip = CreateTone(0.15f, 220f, 580f, 0.4f);
        tileWarningClip = CreateClick(0.08f, 750f, 0.35f);
        tileDropClip = CreateTone(0.25f, 320f, 90f, 0.35f);
        splashClip = CreateNoise(0.35f, 0.45f);
        countdownBeepClip = CreateTone(0.12f, 440f, 440f, 0.3f);
        countdownGoClip = CreateTone(0.28f, 880f, 1100f, 0.4f);
        victoryClip = CreateMelody(new float[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.12f, 0.4f);
        defeatClip = CreateMelody(new float[] { 440f, 370f, 311f, 261f }, 0.18f, 0.4f);
        coinClip = CreateMelody(new float[] { 987.77f, 1318.51f }, 0.08f, 0.45f);
    }

    public void PlayCoin()
    {
        if (audioSource && coinClip) audioSource.PlayOneShot(coinClip);
    }

    public void PlayJump()
    {
        if (audioSource && jumpClip) audioSource.PlayOneShot(jumpClip);
    }

    public void PlayTileWarning()
    {
        if (audioSource && tileWarningClip) audioSource.PlayOneShot(tileWarningClip);
    }

    public void PlayTileDrop()
    {
        if (audioSource && tileDropClip) audioSource.PlayOneShot(tileDropClip);
    }

    public void PlaySplash()
    {
        if (audioSource && splashClip) audioSource.PlayOneShot(splashClip);
    }

    public void PlayCountdown(bool isGo)
    {
        if (!audioSource) return;
        if (isGo && countdownGoClip) audioSource.PlayOneShot(countdownGoClip);
        else if (countdownBeepClip) audioSource.PlayOneShot(countdownBeepClip);
    }

    public void PlayVictory()
    {
        if (audioSource && victoryClip) audioSource.PlayOneShot(victoryClip);
    }

    public void PlayDefeat()
    {
        if (audioSource && defeatClip) audioSource.PlayOneShot(defeatClip);
    }

    // --- PROCEDURAL AUDIO SYNTHESIZERS ---

    private AudioClip CreateTone(float duration, float startFreq, float endFreq, float volume)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            float envelope = Mathf.Sin(t * Mathf.PI); // smooth in and out
            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * ((float)i / sampleRate)) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create("Tone", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateClick(float duration, float freq, float volume)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float envelope = 1f - t; // sharp decay
            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * ((float)i / sampleRate)) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create("Click", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateNoise(float duration, float volume)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float prev = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float envelope = Mathf.Sin(t * Mathf.PI);
            float white = Random.Range(-1f, 1f);
            prev = (prev + white * 0.2f) * 0.9f; // low-pass filter
            samples[i] = prev * envelope * volume;
        }

        AudioClip clip = AudioClip.Create("Noise", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateMelody(float[] freqs, float noteDuration, float volume)
    {
        int sampleRate = 44100;
        int noteSamples = Mathf.CeilToInt(sampleRate * noteDuration);
        int totalSamples = noteSamples * freqs.Length;
        float[] samples = new float[totalSamples];

        for (int n = 0; n < freqs.Length; n++)
        {
            float freq = freqs[n];
            int offset = n * noteSamples;

            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / noteSamples;
                float envelope = Mathf.Sin(t * Mathf.PI);
                samples[offset + i] = Mathf.Sin(2f * Mathf.PI * freq * ((float)i / sampleRate)) * envelope * volume;
            }
        }

        AudioClip clip = AudioClip.Create("Melody", totalSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
