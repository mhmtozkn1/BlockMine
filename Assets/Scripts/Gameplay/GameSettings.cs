using UnityEngine;

/// <summary>Oyuncu ayarları (ses, titreşim, efektler). PlayerPrefs'te saklanır; ilerleme sıfırlansa da korunur.</summary>
public static class GameSettings
{
    public static float Music
    {
        get { return PlayerPrefs.GetFloat("set_music", 0.7f); }
        set { PlayerPrefs.SetFloat("set_music", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static float Sfx
    {
        get { return PlayerPrefs.GetFloat("set_sfx", 0.8f); }
        set { PlayerPrefs.SetFloat("set_sfx", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static bool Mute
    {
        get { return PlayerPrefs.GetInt("set_mute", 0) == 1; }
        set { PlayerPrefs.SetInt("set_mute", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool Haptics
    {
        get { return PlayerPrefs.GetInt("set_haptics", 1) == 1; }
        set { PlayerPrefs.SetInt("set_haptics", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool Shake
    {
        get { return PlayerPrefs.GetInt("set_shake", 1) == 1; }
        set { PlayerPrefs.SetInt("set_shake", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool Effects
    {
        get { return PlayerPrefs.GetInt("set_vfx", 1) == 1; }
        set { PlayerPrefs.SetInt("set_vfx", value ? 1 : 0); PlayerPrefs.Save(); }
    }
}
