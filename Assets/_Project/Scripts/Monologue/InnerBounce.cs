using UnityEngine;

/// <summary>
/// Once the player knows where the balls go: when nothing falls in the hole and the view is close to it, a small ball bounces somewhere inside.
/// The sound is made by code, like the ones of the pulsar.
/// </summary>
public class InnerBounce : MonoBehaviour
{
    private const int SampleRate = 44100;
    private const float Duration = 1.9f;
    private const int Bounces = 7;
    private const float FirstInterval = 0.5f;
    private const float Shortening = 0.74f;
    private const float Volume = 0.22f;
    private const float QuietDuration = 12f;
    private static readonly Vector2 _pause = new Vector2(9f, 22f);

    private NothingSenses _senses;
    private AudioSource _source;
    private AudioClip _clip;
    private float _nextTime;

    public void Listen(NothingSenses senses) => _senses = senses;

    private void Update()
    {
        if (_senses == null || Time.time < _nextTime) return;

        _nextTime = Time.time + Random.Range(_pause.x, _pause.y);
        if (!NothingVoice.HasTold("inside") || !_senses.IsFaceToFace || _senses.SinceMeal < QuietDuration) return;

        if (_source == null)
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _clip = CreateClip();
        }
        _source.pitch = Random.Range(0.92f, 1.06f);
        _source.PlayOneShot(_clip, Volume * GameSettings.Get(SettingId.Sfx));
    }

    private void OnDestroy()
    {
        if (_clip != null) Destroy(_clip);
    }

    /// <summary>
    /// Dull knocks, closer and closer and weaker and weaker, as if behind a wall.
    /// </summary>
    private static AudioClip CreateClip()
    {
        float[] samples = new float[(int)(Duration * SampleRate)];
        float start = 0f;
        float interval = FirstInterval;
        float strength = 1f;
        for (int bounce = 0; bounce < Bounces; bounce++)
        {
            for (int i = (int)(start * SampleRate); i < samples.Length; i++)
            {
                float time = i / (float)SampleRate - start;
                if (time > 0.3f) break;

                float fade = Mathf.Min(1f, time * 300f) * Mathf.Exp(-time * 22f) * Mathf.Min(1f, (Duration - i / (float)SampleRate) * 40f);
                samples[i] += Mathf.Sin(2f * Mathf.PI * (150f * time + 1.6f * (1f - Mathf.Exp(-time * 30f)))) * fade * strength;
            }
            start += interval;
            interval *= Shortening;
            strength *= 0.72f;
        }

        AudioClip clip = AudioClip.Create("Inner bounce", samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
