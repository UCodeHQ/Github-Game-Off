using UnityEngine;

[DisallowMultipleComponent]
public sealed class MuseumMusic : MonoBehaviour
{
    public MuseumHeist heist;
    public FirstPersonCrew crew;
    public AudioSource exploration;
    public AudioSource alarm;
    public AudioSource getaway;
    [Range(0f, 1f)] public float volume = 0.35f;
    [Min(0.1f)] public float fadeSeconds = 2f;

    private void Update()
    {
        bool dead = crew && crew.CurrentHealth && crew.CurrentHealth.Dead;
        AudioSource wanted = !heist || dead ? null
            : heist.Finished ? getaway : heist.Alarm ? alarm : exploration;

        // Match the recordings before the master volume.
        Fade(exploration, wanted, 1f);
        Fade(alarm, wanted, 0.40f);
        Fade(getaway, wanted, 0.58f);
    }

    private void Fade(AudioSource source, AudioSource wanted, float gain)
    {
        if (!source || !source.clip)
            return;
        float target = source == wanted ? volume * gain * (MuseumIntro.IsPlaying ? 0.35f : 1f) : 0f;
        if (target > 0f && !source.isPlaying)
            source.Play();
        source.volume = Mathf.MoveTowards(source.volume, target,
            Time.unscaledDeltaTime * Mathf.Max(volume, 0.35f) * gain / Mathf.Max(0.1f, fadeSeconds));
        if (target == 0f && source.volume == 0f && source.isPlaying)
            source.Stop();
    }

    private void OnDisable()
    {
        foreach (var source in new[] { exploration, alarm, getaway })
        {
            if (!source) continue;
            source.Stop();
            source.volume = 0f;
        }
    }
}
