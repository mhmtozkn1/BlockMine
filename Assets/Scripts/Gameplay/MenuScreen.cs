using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Ana Menü sahnesi. Düğmeler ve yazılar Scene'deki Canvas'ın altındadır.</summary>
public class MenuScreen : MonoBehaviour
{
    public GameDatabase database;
    public Button continueButton, newGameButton, shopButton, quitButton;
    public Text continueLabel, moneyText;

    void Start()
    {
        int saved = SaveData.GetLevel();
        int levelCount = database != null ? database.levels.Length : 8;
        bool hasSave = saved > 0 && saved < levelCount;

        continueLabel.text = hasSave ? "DEVAM ET\nLevel " + (saved + 1) : "OYNA";
        newGameButton.gameObject.SetActive(hasSave);
        moneyText.text = "Para: " + UiKit.Money(SaveData.GetMoney(database != null ? database.startMoney : 0));

        continueButton.onClick.AddListener(() => SceneManager.LoadScene(SaveData.MineScene));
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
        quitButton.onClick.AddListener(Application.Quit);
    }
}
