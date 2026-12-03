using UnityEngine;

/// <summary>Ekran sarsıntısı: Add ile şiddet eklenir, her karede Step kamera kaymasını verir ve sönümler. Ayarlardan kapatılabilir.</summary>
public static class CameraShake
{
    static float trauma;

    public static void Add(float amount)
    {
        if (!GameSettings.Shake) return;
        trauma = Mathf.Min(1f, trauma + amount);
    }

    public static Vector2 Step(float dt)
    {
        if (trauma <= 0f) return Vector2.zero;
        trauma = Mathf.Max(0f, trauma - dt * 2.2f);
        float mag = trauma * trauma * 0.35f;
        return new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * mag;
    }
}
