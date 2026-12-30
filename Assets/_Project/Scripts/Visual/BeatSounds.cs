using UnityEngine;

/// <summary>
/// The sounds of the pulsar, made by code: the hum of the fusion, its shocks, a heart, a note that climbs with the chain, and a low one for a miss.
/// They hold the place of the real ones.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class BeatSounds : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float _volume = 0.5f;

    private const int SampleRate = 44100;

    // Notes that sound well together whatever their order, in half tones
    private static readonly int[] Scale = { 0, 3, 5, 7, 10 };
    private const int MaxNote = 14;

    private AudioSource _heartSource;
    private AudioSource _noteSource;
    private AudioSource _humSource;
    private AudioClip _hum;
    private AudioClip _boom;
    private AudioClip _heart;
    private AudioClip _note;
    private AudioClip _miss;

    private void Awake()
    {
        // The note and the hum change the pitch of their source: each one needs its own
        _heartSource = GetComponent<AudioSource>();
        _noteSource = gameObject.AddComponent<AudioSource>();
        _humSource = gameObject.AddComponent<AudioSource>();
        foreach (AudioSource source in new[] { _heartSource, _noteSource, _humSource })
        {
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }
        _heart = CreateClip("Heart", 0.22f, 130f, 42f, 14f, 0f, 0f);
        _note = CreateClip("Note", 0.35f, 330f, 330f, 9f, 0.35f, 0f);
        _miss = CreateClip("Miss", 0.25f, 95f, 70f, 10f, 0.6f, 0f);
        _boom = CreateClip("Boom", 2.2f, 150f, 30f, 2f, 0.3f, 0.55f);
        _hum = CreateHum();
        _humSource.clip = _hum;
        _humSource.loop = true;
        _humSource.volume = 0f;
    }

    private void OnDestroy()
    {
        Destroy(_heart);
        Destroy(_note);
        Destroy(_miss);
        Destroy(_boom);
        Destroy(_hum);
    }

    /// <summary>
    /// A deep shock.
    /// </summary>
    public void PlayBoom(float force) => _heartSource.PlayOneShot(_boom, _volume * force * 1.6f);

    /// <summary>
    /// Sets the hum of the Suns that turn. Call it at each frame.
    /// </summary>
    /// <param name="strength">From 0, silent, to 1.</param>
    /// <param name="pitch">1 for its lowest note.</param>
    public void SetHum(float strength, float pitch)
    {
        if (strength > 0f && !_humSource.isPlaying) _humSource.Play();
        else if (strength <= 0f && _humSource.isPlaying) _humSource.Stop();
        _humSource.volume = _volume * strength * 0.55f;
        _humSource.pitch = pitch;
    }

    /// <summary>
    /// The beat itself, whatever the player does.
    /// </summary>
    /// <param name="force">1 for a healthy heart.</param>
    public void PlayHeart(float force = 1f) => _heartSource.PlayOneShot(_heart, _volume * force);

    /// <summary>
    /// A good click. The longer the chain, the higher the note.
    /// </summary>
    public void PlayGood(int chain)
    {
        int note = Mathf.Min(chain - 1, MaxNote);
        int halfTones = note / Scale.Length * 12 + Scale[note % Scale.Length];
        _noteSource.pitch = Mathf.Pow(2f, halfTones / 12f);
        _noteSource.PlayOneShot(_note, _volume * 0.6f);
    }

    public void PlayMiss() => _heartSource.PlayOneShot(_miss, _volume * 0.6f);

    /// <summary>
    /// Makes a short sound that slides from a frequency to another and fades.
    /// </summary>
    /// <param name="overtone">Strength of the octave above.</param>
    /// <param name="noise">Part of rough noise, like stones.</param>
    private static AudioClip CreateClip(string label, float duration, float startFrequency, float endFrequency, float fade, float overtone, float noise)
    {
        float[] samples = new float[(int)(duration * SampleRate)];
        float phase = 0f;
        float rough = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float time = i / (float)SampleRate;
            phase += 2f * Mathf.PI * Mathf.Lerp(endFrequency, startFrequency, Mathf.Exp(-time * (duration > 1f ? 5f : 25f))) / SampleRate;
            rough = Mathf.Lerp(rough, Random.Range(-1f, 1f), 0.06f); // Only the low part of the noise

            // No click at the start nor at the end
            float volume = Mathf.Min(1f, time * 400f) * Mathf.Exp(-time * fade) * Mathf.Min(1f, (duration - time) * 60f);
            float tone = (Mathf.Sin(phase) + overtone * Mathf.Sin(phase * 2f)) / (1f + overtone);
            samples[i] = Mathf.Clamp(tone * (1f - noise * 0.5f) + rough * noise * 3f * Mathf.Exp(-time * 3f), -1f, 1f) * volume;
        }
        return CreateClip(label, samples);
    }

    /// <summary>
    /// One second that can loop: every wave in it ends where it starts.
    /// </summary>
    private static AudioClip CreateHum()
    {
        float[] samples = new float[SampleRate];
        for (int i = 0; i < samples.Length; i++)
        {
            float turn = 2f * Mathf.PI * i / SampleRate;
            float throb = 0.75f + 0.25f * Mathf.Sin(turn * 4f);
            samples[i] = (Mathf.Sin(turn * 44f) + 0.5f * Mathf.Sin(turn * 66f) + 0.35f * Mathf.Sin(turn * 89f) + 0.2f * Mathf.Sin(turn * 132f)) * 0.45f * throb;
        }
        return CreateClip("Hum", samples);
    }

    private static AudioClip CreateClip(string label, float[] samples)
    {
        AudioClip clip = AudioClip.Create(label, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
