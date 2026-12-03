using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Ana Menü sahnesi. Düğmeler ve yazılar Scene'deki Canvas'ın altındadır.</summary>
public class MenuScreen : MonoBehaviour
{
    public GameDatabase database;
    public Button continueButton, newGameButton, endlessButton, shopButton, achievementsButton, settingsButton, helpButton, quitButton;
    public Text continueLabel, endlessLabel, moneyText;
    public SettingsPanel settings;
    public AchievementsPanel achievements;
    public GameObject helpPanel;
    public Button helpCloseButton;

    void Start()
    {
        SaveData.Endless = false;   // menü ve mağaza (menüden) normal modun kaydını gösterir
        int saved = SaveData.GetLevel();
        int levelCount = database != null ? database.levels.Length : 8;
        bool hasSave = saved > 0 && saved < levelCount;

        continueLabel.text = hasSave ? "DEVAM ET\nLevel " + (saved + 1) : "OYNA";
        newGameButton.gameObject.SetActive(hasSave);
        moneyText.text = "Para: " + UiKit.Money(SaveData.GetMoney(database != null ? database.startMoney : 0));

        if (endlessButton != null)
        {
            int es = SaveData.PeekLevel(true);
            bool eSave = es > 0 && es < EndlessLevels.Count;
            if (endlessLabel != null) endlessLabel.text = eSave ? "SONSUZ MOD\nLevel " + (es + 1) : "SONSUZ MOD";
            endlessButton.onClick.AddListener(() =>
            {
                SaveData.Endless = true;
                SceneManager.LoadScene(SaveData.EndlessScene);
            });
        }
        continueButton.onClick.AddListener(() => { SaveData.Endless = false; SceneManager.LoadScene(SaveData.MineScene); });
        newGameButton.onClick.AddListener(() =>
        {
            SaveData.SetLevel(0);   // para ve yükseltmeler korunur
            SceneManager.LoadScene(SaveData.MineScene);
        });
        shopButton.onClick.AddListener(() =>
        {
            SaveData.ReturnScene = SaveData.MenuScene;
            SceneManager.LoadScene(SaveData.ShopScene);
        });
        if (achievementsButton != null && achievements != null) achievementsButton.onClick.AddListener(achievements.Open);
        if (settingsButton != null && settings != null) settingsButton.onClick.AddListener(settings.Open);
        if (helpButton != null && helpPanel != null) helpButton.onClick.AddListener(() => helpPanel.SetActive(true));
        if (helpCloseButton != null && helpPanel != null) helpCloseButton.onClick.AddListener(() => helpPanel.SetActive(false));

        // Tarayıcıda (WebGL) uygulama kapatılamaz, düğmeyi gizle
        if (Application.platform == RuntimePlatform.WebGLPlayer) quitButton.gameObject.SetActive(false);
        else quitButton.onClick.AddListener(Application.Quit);
    }

    void Update()
    {
        // Android geri tuşu: açık panel varsa kapat
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (helpPanel != null && helpPanel.activeSelf) helpPanel.SetActive(false);
            else if (settings != null && settings.credits != null && settings.credits.gameObject.activeSelf) settings.credits.Close();
            else if (achievements != null && achievements.gameObject.activeSelf) achievements.Close();
            else if (settings != null && settings.gameObject.activeSelf) settings.Close();
        }
    }
}
