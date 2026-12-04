using UnityEngine;

/// <summary>HUD'a yazılacak anlık oyun durumu. GameManager doldurur, HudPresenter ekrana yansıtır.</summary>
public struct HudSnapshot
{
    public int money;
    public int levelNumber, levelCount;
    public string levelName;
    public float progress;              // 0..1 toplam ilerleme
    public int bestPickaxeLevel;        // mümkün olan en yüksek kazma seviyesi (simgeleri açar)
    public int depthFrom, depthTo;
    public GameState state;
    public string shopPickaxeName;
    public int price;
    public bool canBuy, canDrop;
    public int roundEarned;
    public float bestSynergy;           // yan yana kazma bonus çarpanı (1 = bonus yok)
    public string banner, toast;        // boş = gösterme
}

/// <summary>
/// HUD'u güncelleyen sınıf. GameManager oyun mantığına, HudPresenter ise sadece ekrana yazmaya bakar (tek sorumluluk);
/// presenter oyun kurallarını bilmez, yalnızca kendisine verilen HudSnapshot'ı gösterir.
/// </summary>
public class HudPresenter
{
    readonly HudView hud;
    readonly GameDatabase db;
    readonly System.Globalization.CultureInfo tr = new System.Globalization.CultureInfo("tr-TR");

    public HudPresenter(HudView hud, GameDatabase db)
    {
        this.hud = hud;
        this.db = db;
    }

    /// <summary>Level değişince: kazma simgeleri, mağaza blok ve kazma simgesi.</summary>
    public void SetLevelSprites(LevelData lv, int shopLevel)
    {
        for (int i = 0; i < hud.pickaxeIcons.Length && i < db.pickaxes.Length; i++)
            hud.pickaxeIcons[i].sprite = db.pickaxes[i].sprite;

        BlockData main = null;
        if (lv.spawns != null && lv.spawns.Length > 0) main = lv.spawns[0].block;
        if (lv.topRowBlock != null) main = lv.topRowBlock;
        hud.shopBlockIcon.sprite = main != null ? main.sprite : null;
        hud.shopBlockIcon.enabled = main != null;
        PickaxeData shop = db.GetPickaxe(shopLevel);
        hud.shopPickaxeIcon.sprite = shop != null ? shop.sprite : null;
    }

    public void Refresh(HudSnapshot s)
    {
        hud.moneyText.text = UiKit.Money(s.money);
        hud.levelNameText.text = (s.levelName ?? "").ToUpper(tr);
        hud.levelCountText.text = s.levelNumber + " / " + s.levelCount;
        hud.progressFill.anchorMax = new Vector2(Mathf.Clamp01(s.progress), 1f);

        for (int i = 0; i < hud.pickaxeIcons.Length && i < db.pickaxes.Length; i++)
        {
            PickaxeData pd = db.pickaxes[i];
            Color c = pd.tint;
            c.a = pd.level <= s.bestPickaxeLevel ? 1f : 0.3f;
            hud.pickaxeIcons[i].color = c;
        }

        hud.depthText.text = "Derinlik " + s.depthFrom + "-" + s.depthTo + " m";

        bool prepare = s.state == GameState.Prepare;
        hud.prepareGroup.SetActive(prepare);
        if (prepare)
        {
            hud.buyLabel.text = s.shopPickaxeName + " Kazma Al\n(" + s.price + " para)";
            hud.buyButton.interactable = s.canBuy;
            hud.dropButton.interactable = s.canDrop;
        }

        if (s.state == GameState.Round) hud.statusText.text = "Kazı sürüyor...  (+" + s.roundEarned + ")";
        else if (s.state == GameState.RoundEnd) hud.statusText.text = "Tur bitti!  Kazanç: +" + s.roundEarned;
        else hud.statusText.text = "";

        // Kazma güç bonusu: yan yana aynı seviyeli kazmaların en yüksek bonusu
        if (hud.synergyText != null)
        {
            int pct = Mathf.RoundToInt((s.bestSynergy - 1f) * 100f);
            hud.synergyText.text = "KAZMA GÜÇ BONUSU  +%" + pct;
            hud.synergyText.color = pct > 0 ? new Color(1f, 0.6f, 0.15f) : new Color(1f, 1f, 1f, 0.55f);
        }

        hud.bannerText.text = s.banner ?? "";
        hud.victoryGroup.SetActive(s.state == GameState.Victory);
        if (hud.levelCompleteGroup != null) hud.levelCompleteGroup.SetActive(s.state == GameState.LevelComplete);
        if (hud.toastText != null) hud.toastText.text = s.toast ?? "";
    }
}
