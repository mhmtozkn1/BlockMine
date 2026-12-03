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

    public static void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (instance == null || clip == null || GameSettings.Mute) return;
        instance.sfx.PlayOneShot(clip, volume * GameSettings.Sfx);
    }
}
