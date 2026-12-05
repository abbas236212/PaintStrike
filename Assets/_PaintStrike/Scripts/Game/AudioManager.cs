using UnityEngine;

/// <summary>
/// Plays all sound effects and the background music.
/// One AudioManager sits in every scene; other scripts call AudioManager.Play(...).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Sound effects")]
    public AudioClip shoot;
    public AudioClip splat;
    public AudioClip hurt;
    public AudioClip pickup;
    public AudioClip reload;
    public AudioClip click;
    public AudioClip explode;
    public AudioClip waveStart;
    public AudioClip win;
    public AudioClip lose;
    public AudioClip footstep;
    public AudioClip switchWeapon;
    public AudioClip hitConfirm;
    public AudioClip headshot;
    public AudioClip streak;
    public AudioClip grenadeThrow;
    public AudioClip victory;

    [Header("Ambience (wind, birds)")]
    public AudioClip ambient;
    [Range(0, 1)] public float ambientVolume = 0.35f;

    [Header("Music")]
    public AudioClip music;
    [Range(0, 1)] public float musicVolume = 0.25f;

    AudioSource sfx2D;
    AudioSource musicSource;

    void Awake()
    {
        Instance = this;
        sfx2D = gameObject.AddComponent<AudioSource>();
        sfx2D.playOnAwake = false;

        if (music != null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }
        if (ambient != null)
        {
            var amb = gameObject.AddComponent<AudioSource>();
            amb.clip = ambient; amb.loop = true; amb.volume = ambientVolume; amb.Play();
        }
        GameSession.ApplyGraphics();
    }

    /// Play a 2D sound (UI, player's own gun).
    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (Instance == null || clip == null) return;
        Instance.sfx2D.PlayOneShot(clip, volume);
    }

    /// Play a 3D sound at a world position (bot shots, hits, explosions).
    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) return;
        AudioSource.PlayClipAtPoint(clip, position, volume);
    }
}
