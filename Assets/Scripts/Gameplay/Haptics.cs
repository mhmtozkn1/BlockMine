using UnityEngine;

/// <summary>Telefonda kısa titreşim. Ayarlardan kapatılabilir; Android dışında hiçbir şey yapmaz.</summary>
public static class Haptics
{
    static float lastTime = -10f;

    public static void Pulse(long milliseconds = 30)
    {
        if (!GameSettings.Haptics) return;
        if (Time.unscaledTime - lastTime < 0.04f) return;   // art arda gelen çağrıları birleştir
        lastTime = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            {
                if (vibrator == null) return;
                using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (version.GetStatic<int>("SDK_INT") >= 26)
                    {
                        using (AndroidJavaClass effect = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (AndroidJavaObject e = effect.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1))
                            vibrator.Call("vibrate", e);
                        return;
                    }
                }
                vibrator.Call("vibrate", milliseconds);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("Titreşim başarısız: " + ex.Message);
        }
#endif
    }
}
