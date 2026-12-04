using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Arayüzü (referans 1080x1920) her ekran oranında tamamen görünür tutar:
// dar/dikey ekranda genişliğe, geniş ekranda yüksekliğe göre ölçekler.
public class CanvasFit : MonoBehaviour
{
    const float RefAspect = 1080f / 1920f;
    int lastW, lastH;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        GameObject go = new GameObject("CanvasFit");
        DontDestroyOnLoad(go);
        go.AddComponent<CanvasFit>();
    }

    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnSceneLoaded(Scene s, LoadSceneMode m) { Apply(); }

    void Start() { Apply(); }

    void Update()
    {
        if (Screen.width != lastW || Screen.height != lastH) Apply();
    }

    void Apply()
    {
        lastW = Screen.width;
        lastH = Screen.height;
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float match = aspect > RefAspect ? 1f : 0f;
        CanvasScaler[] scalers = FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (CanvasScaler s in scalers)
        {
            if (s.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) continue;
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            s.matchWidthOrHeight = match;
        }
    }
}
