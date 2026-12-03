using UnityEngine;

/// <summary>
/// Ses merkezi: müzik ve efekt sesi buradan çalınır, ses seviyeleri GameSettings'ten gelir.
/// Sahneler arası kalır (DontDestroyOnLoad). Ses dosyaları eklenince PlayMusic / PlaySfx çağrılır.
/// </summary>
public class AudioHub : MonoBehaviour
{
    static AudioHub instance;
    AudioSource music;
    AudioSource sfx;
    AudioClip breakClip, mergeClip;   // Assets/Resources/Sfx altından yüklenir

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;   // telefonda oyun sırasında ekran kapanmasın
        if (instance != null) return;
        GameObject go = new GameObject("AudioHub");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AudioHub>();
    }

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        breakClip = Resources.Load<AudioClip>("Sfx/Break");
        mergeClip = Resources.Load<AudioClip>("Sfx/Merge");
        // Arka plan müziği (Assets/Resources/Music/Game): sahneler arası kesilmeden çalar
        music.clip = Resources.Load<AudioClip>("Music/Game");
        if (music.clip != null) music.Play();
    }

    void Update()
    {
        music.volume = GameSettings.Mute ? 0f : GameSettings.Music;
    }

    public static void PlayMusic(AudioClip clip)
    {
        if (instance == null || clip == null || instance.music.clip == clip) return;
        instance.music.clip = clip;
        instance.music.Play();
    }

    /// <summary>Blok kırılma sesi (hafif rastgele perde ile).</summary>
    public static void Break() { Play(instance != null ? instance.breakClip : null, 0.9f, 0.9f, 1.15f); }

    /// <summary>Kazma birleştirme sesi.</summary>
    public static void Merge() { Play(instance != null ? instance.mergeClip : null, 1f, 0.97f, 1.03f); }

    static void Play(AudioClip clip, float volume, float pitchMin, float pitchMax)
    {
        if (instance == null || clip == null || GameSettings.Mute) return;
        instance.sfx.pitch = Random.Range(pitchMin, pitchMax);
        instance.sfx.PlayOneShot(clip, volume * GameSettings.Sfx);
    }

    public static void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (instance == null || clip == null || GameSettings.Mute) return;
        instance.sfx.PlayOneShot(clip, volume * GameSettings.Sfx);
    }
}
