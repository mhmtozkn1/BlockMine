using UnityEngine;

/// <summary>
/// Parçacık efektleri (toz, kıvılcım, merge patlaması). Efektler Assets/Prefabs/VFX altındaki prefab'lardır;
/// Editörde seçip Scene'de oynatarak (Particle Effect paneli) ayarlayabilirsiniz.
/// </summary>
public static class Vfx
{
    public static void Play(GameObject prefab, Vector3 pos, Color color)
    {
        if (prefab == null || !GameSettings.Effects) return;
        GameObject go = Object.Instantiate(prefab, pos, Quaternion.identity);
        foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.MainModule m = ps.main;
            m.startColor = color;
            ps.Play();
        }
        Object.Destroy(go, 2f);
    }
}
