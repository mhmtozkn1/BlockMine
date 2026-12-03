using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Ayarlar paneli: ses, titreşim, efekt ve ilerlemeyi sıfırlama. Tüm elemanlar Scene'de Canvas altındadır.</summary>
public class SettingsPanel : MonoBehaviour
{
    public Slider musicSlider, sfxSlider;
    public Button muteButton, hapticsButton, effectsButton, shakeButton, creditsButton, resetButton, closeButton, yesButton, noButton;
    public Text muteLabel, hapticsLabel, effectsLabel, shakeLabel;
    public GameObject confirmPanel;
    public CreditsPanel credits;   // HAZIRLAYANLAR ekranı

    bool wired;

    void Awake()
    {
        if (wired) return;
        wired = true;
        musicSlider.onValueChanged.AddListener(v => GameSettings.Music = v);
        sfxSlider.onValueChanged.AddListener(v => GameSettings.Sfx = v);
        muteButton.onClick.AddListener(() => { GameSettings.Mute = !GameSettings.Mute; Refresh(); });
        hapticsButton.onClick.AddListener(() =>
        {
            GameSettings.Haptics = !GameSettings.Haptics;
            Refresh();
            Haptics.Pulse(100);   // açılınca örnek titreşim
        });
        effectsButton.onClick.AddListener(() => { GameSettings.Effects = !GameSettings.Effects; Refresh(); });
        if (shakeButton != null) shakeButton.onClick.AddListener(() =>
        {
            GameSettings.Shake = !GameSettings.Shake;
            Refresh();
            CameraShake.Add(0.3f);   // açılınca örnek sarsıntı (menüde kamera yoksa etkisizdir)
        });
        if (creditsButton != null && credits != null) creditsButton.onClick.AddListener(credits.Open);
        resetButton.onClick.AddListener(() => confirmPanel.SetActive(true));
        noButton.onClick.AddListener(() => confirmPanel.SetActive(false));
        yesButton.onClick.AddListener(() =>
        {
            SaveData.ResetProgress();
            SceneManager.LoadScene(SaveData.MenuScene);
        });
        closeButton.onClick.AddListener(Close);
    }

    void OnEnable()
    {
        confirmPanel.SetActive(false);
        Refresh();
    }

    void Refresh()
    {
        musicSlider.SetValueWithoutNotify(GameSettings.Music);
        sfxSlider.SetValueWithoutNotify(GameSettings.Sfx);
        muteLabel.text = "SES: " + (GameSettings.Mute ? "KAPALI" : "AÇIK");
        hapticsLabel.text = "TİTREŞİM: " + (GameSettings.Haptics ? "AÇIK" : "KAPALI");
        effectsLabel.text = "EFEKTLER: " + (GameSettings.Effects ? "AÇIK" : "KAPALI");
        if (shakeLabel != null) shakeLabel.text = "SARSINTI: " + (GameSettings.Shake ? "AÇIK" : "KAPALI");
    }

    public void Open() { gameObject.SetActive(true); }
    public void Close() { gameObject.SetActive(false); }
}
