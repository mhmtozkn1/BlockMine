using UnityEngine;

/// <summary>Telefonda kısa titreşim. Ayarlardan kapatılabilir; Android dışında hiçbir şey yapmaz.</summary>
public static class Haptics
{
    public static void Pulse(long milliseconds = 30)
    {
        if (!GameSettings.Haptics) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            {
                vibrator.Call("vibrate", milliseconds);
            }
        }
        catch (System.Exception)
        {
            Handheld.Vibrate();
        }
#endif
    }
}
