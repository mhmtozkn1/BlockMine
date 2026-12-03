using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameState { Prepare, Round, RoundEnd, Victory, LevelComplete }

/// <summary>
/// Oyun akışı: Hazırlan (kazma al / birleştir) -> DROP -> kazılır -> tüm kazmalar kırılınca tur biter
/// -> ödül -> tekrar. Bir level'ın tüm blokları kırılınca bir sonraki level, kalınan derinlikten devam eder.
/// </summary>
public class GameManager : MonoBehaviour
{
    public GameDatabase database;

    [Tooltip("İşaretliyse bu sahne Sonsuz mod: 50 level kodla üretilir, kayıt ve mağaza limitleri ayrıdır.")]
    public bool endless;

    const float BaseCamY = 1.2f;

    [Header("Sahne nesneleri (BlockMine > Kurulumu Çalıştır sahneye yerleştirir; boşsa oyun kendisi kurar)")]
    public GridManager grid;
    public MergeBoard board;
    public HudView hud;
    [Tooltip("Level derinleştikçe kararan ışık atmosferi (HUD'un en arkasındaki Image)")]
    public AtmosphereOverlay atmosphere;

    Camera cam;
    float camY;
    bool camInit;
    GameObject backdrop;

    GameState state;
    int money, levelIndex, purchases, roundEarned, levelStartDepth;
    float stateTimer, bannerTimer;
    string banner = "";

    // Level özeti ve başarım bildirimleri
    int levelEarned;
    float levelTime, pollTimer, toastTimer;
    string toast = "";
    readonly List<string> levelAchievements = new List<string>();

    class Popup { public Vector3 pos; public string text; public float age; }
    readonly List<Popup> popups = new List<Popup>();

    GUIStyle labelStyle;

    int shopLevel = 1;   // şu an mağazada satılan kazma seviyesi (bölgeye göre değişir)

    int Price
    {
        get
        {
            PickaxeData d = database.GetPickaxe(shopLevel);
            return Mathf.RoundToInt(d.buyCost * Mathf.Pow(database.toolCostGrowth, purchases));
        }
    }

    // Normal modda Scene'deki level'lar, sonsuz modda EndlessLevels'in ürettiği 50 level kullanılır.
    int LevelCount { get { return endless ? EndlessLevels.Count : database.levels.Length; } }
    LevelData GetLevel(int i) { return endless ? EndlessLevels.Get(database, i) : database.levels[i]; }
    LevelData currentLevel;

    void Awake()
    {
        SaveData.Endless = endless;   // kayıtlar bu sahnenin moduna göre okunur/yazılır
        cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();

        // Editörde duran efekt örneklerini Play'de gizle (level'lar Scene'de kalır ve oynanır).
        foreach (LevelPreview p in FindObjectsByType<LevelPreview>(FindObjectsSortMode.None))
        {
            if (p != null && p.removeAtPlay) Destroy(p.gameObject);
        }
    }

    void Start()
    {
        if (database == null || database.levels == null || database.levels.Length == 0)
        {
            Debug.LogError("GameManager: database boş. Menüden BlockMine > Kurulumu Çalıştır'ı çalıştırın.");
            enabled = false;
            return;
        }

        if (grid == null) grid = FindFirstObjectByType<GridManager>();
        if (grid == null) grid = new GameObject("Grid").AddComponent<GridManager>();
        grid.torchSprite = database.torchSprite;
        grid.hitVfx = database.hitVfx;
        grid.breakVfx = database.breakVfx;
        grid.chainVfx = database.chainVfx;
        if (board == null) board = FindFirstObjectByType<MergeBoard>();
        if (board == null) board = new GameObject("MergeBoard").AddComponent<MergeBoard>();
        board.Init(database, grid, cam);
        if (hud == null) hud = FindFirstObjectByType<HudView>();
        if (atmosphere == null) atmosphere = FindFirstObjectByType<AtmosphereOverlay>();
        WireHud();
        grid.BlockDestroyed += OnBlockDestroyed;
        NewGame();
    }

    void NewGame()
    {
        money = SaveData.GetMoney(database.startMoney);   // para sahneler arası ve oyun kapanınca korunur
        purchases = 0;
        shopLevel = 1;
        levelIndex = Mathf.Clamp(SaveData.GetLevel(), 0, LevelCount - 1);   // kaldığın level'dan devam
        board.Clear();
        LoadLevel(levelIndex);
        purchases = SaveData.GetPurchases();
        board.Restore(SaveData.GetBoard());   // kazmalar mağazaya/menüye gidip gelince korunur
        // Tahtada hiç kazma yoksa ve para kazma almaya yetmiyorsa oyuncu takılmasın diye bir kazmalık para verilir.
        if (board.Count == 0 && money < Price) money = Price;
        state = GameState.Prepare;
    }

    void LoadLevel(int index)
    {
        levelStartDepth = 0;
        for (int i = 0; i < index; i++) levelStartDepth += GetLevel(i).rows;
        levelEarned = 0;
        levelTime = 0f;
        levelAchievements.Clear();
        if (atmosphere != null) atmosphere.SetLevel(index, LevelCount);
        LevelData lv = GetLevel(index);
        currentLevel = lv;
        grid.Build(lv, index);
        if (backdrop != null) Destroy(backdrop);
        backdrop = grid.ActiveRoot == null ? LevelBackdrop.Create(null, lv, Vector3.zero) : null;   // Scene'deki level'ın kendi arka planı varsa o kullanılır

        // Her bölge kendi ilk kazmasını satar (Tahta -> Demir -> Elmas).
        int newShop = Mathf.Max(1, lv.shopPickaxeLevel);
        if (newShop != shopLevel) { shopLevel = newShop; purchases = 0; }
        if (cam != null) cam.backgroundColor = lv.background;
        RefreshHudSprites(lv);
    }

    void OnBlockDestroyed(Block b)
    {
        float lvReward = currentLevel != null && currentLevel.rewardMult > 0f ? currentLevel.rewardMult : 1f;
        int gain = Mathf.RoundToInt(b.Data.reward * Upgrades.RewardMult * lvReward);
        money += gain;
        roundEarned += gain;
        levelEarned += gain;
        GameStats.AddBlock(b.Data.chainRadius > 0, gain);
        popups.Add(new Popup { pos = b.transform.position, text = "+" + gain, age = 0f });
    }

    void TryBuy()
    {
        if (state != GameState.Prepare) return;
        int price = Price;
        if (money < price || !board.HasEmptySlot) return;
        money -= price;
        purchases++;
        board.SpawnPickaxe(shopLevel);
        SaveData.SetMoney(money);
        SaveBoard();
    }

    void TryDrop()
    {
        if (state != GameState.Prepare || !board.AllIdle || board.Count == 0) return;
        roundEarned = 0;
        SaveBoard();   // tur sırasında oyun kapanırsa kazmalar bu halleriyle geri gelir
        board.DropAll(grid);
        state = GameState.Round;
    }

    // Tahtadaki kazmaları kaydeder. Tur sürerken (kazmalar aşağıdayken) üstüne yazmaz.
    void SaveBoard()
    {
        if (board == null || (state != GameState.Prepare && state != GameState.LevelComplete)) return;
        SaveData.SetBoard(board.Serialize());
        SaveData.SetPurchases(purchases);
    }

    void OnApplicationPause(bool paused) { if (paused) { SaveData.SetMoney(money); SaveBoard(); } }
    void OnApplicationQuit() { SaveData.SetMoney(money); SaveBoard(); }

    void Update()
    {
        if (grid == null) return;
        float dt = Time.deltaTime;

        for (int i = popups.Count - 1; i >= 0; i--)
        {
            popups[i].age += dt;
            if (popups[i].age > 1f) popups.RemoveAt(i);
        }
        if (bannerTimer > 0f) bannerTimer -= dt;
        if (toastTimer > 0f) toastTimer -= dt;
        if (state != GameState.LevelComplete && state != GameState.Victory) levelTime += dt;
        pollTimer -= dt;
        if (pollTimer <= 0f) { pollTimer = 0.5f; PollAchievements(); }

        if (state == GameState.Round)
        {
            if (board.AllFinished())
            {
                state = GameState.RoundEnd;
                stateTimer = 1.3f;
            }
        }
        else if (state == GameState.RoundEnd)
        {
            stateTimer -= dt;
            if (stateTimer <= 0f) FinishRound();
        }

        UpdateCamera(dt);
        UpdateHud();
    }

    void FinishRound()
    {
        board.ReturnAll();   // kazmalar tamir edilip yerine döner
        SaveData.SetMoney(money);

        if (grid.IsCleared)
        {
            if (endless) GameStats.NoteEndlessLevels(levelIndex + 1);
            else GameStats.NoteLevelsCompleted(levelIndex + 1);
            PollAchievements();
            CameraShake.Add(0.3f);
            if (hud != null && hud.levelCompleteGroup != null)
            {
                ShowLevelComplete();
                state = GameState.LevelComplete;
                SaveBoard();
                return;
            }
            AdvanceLevel();
            return;
        }
        state = GameState.Prepare;
        SaveBoard();
    }

    // Level bitirme ekranını doldurur
    void ShowLevelComplete()
    {
        int sec = Mathf.RoundToInt(levelTime);
        string info =
            "Kazanılan para:  +" + UiKit.Money(levelEarned) + "\n" +
            "Süre:  " + (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00") + "\n" +
            "Toplam para:  " + UiKit.Money(money) + "\n" +
            "En yüksek bakiye:  " + UiKit.Money(GameStats.MaxMoney);
        if (levelAchievements.Count > 0)
            info += "\n\nYENİ BAŞARIM:\n" + string.Join("\n", levelAchievements.ToArray());
        hud.levelCompleteTitle.text = "LEVEL " + (levelIndex + 1) + " TAMAMLANDI!";
        hud.levelCompleteInfo.text = info;
        bool last = levelIndex + 1 >= LevelCount;
        Text nextLabel = hud.levelCompleteNextButton.GetComponentInChildren<Text>();
        if (nextLabel != null) nextLabel.text = last ? "BİTİR" : "DEVAM ET";
    }

    // Level bitirme ekranından sonra bir sonraki level'a (ya da oyun sonuna) geçer
    void AdvanceLevel()
    {
        levelIndex++;
        if (levelIndex >= LevelCount)
        {
            state = GameState.Victory;
            SaveData.SetLevel(0);   // oyun bitti, bir sonraki açılış baştan
            return;
        }
        LoadLevel(levelIndex);
        SaveData.SetLevel(levelIndex);
        banner = "Daha derine iniyoruz...";
        bannerTimer = 2.5f;
        state = GameState.Prepare;
        SaveBoard();
    }

    // İstatistikleri günceller, yeni açılan başarımları bildirir
    void PollAchievements()
    {
        GameStats.NoteMoney(money);
        if (board != null) GameStats.NotePickaxe(board.HighestLevel);
        List<Achievement> fresh = Achievements.CheckNew();
        foreach (Achievement a in fresh)
        {
            levelAchievements.Add(a.title);
            toast = toastTimer > 0f ? toast + "\n" + a.title : "BAŞARIM: " + a.title;
            toastTimer = 3.5f;
        }
        if (fresh.Count > 0) GameStats.Save();
    }

    void UpdateCamera(float dt)
    {
        if (cam == null) return;
        cam.orthographicSize = Mathf.Max(5.5f, 3.4f / Mathf.Max(0.1f, cam.aspect));

        float targetY = BaseCamY;
        if (state == GameState.Round || state == GameState.RoundEnd)
        {
            float lowest = board.LowestActiveY();
            targetY = Mathf.Min(BaseCamY, lowest - 1.5f);
        }

        if (!camInit) { camY = cam.transform.position.y; camInit = true; }
        camY = Mathf.Lerp(camY, targetY, 1f - Mathf.Exp(-6f * dt));
        Vector2 shake = CameraShake.Step(Time.unscaledDeltaTime);
        cam.transform.position = new Vector3(shake.x, camY + shake.y, -10f);
    }

    // ---------- Arayüz (Canvas / HudView) ----------

    void WireHud()
    {
        if (hud == null) { Debug.LogWarning("GameManager: sahnede HUD (HudView) yok. BlockMine > Kurulumu Çalıştır ile oluşturun."); return; }
        hud.hintText.text = "Aynı seviyeli iki kazmayı üst üste sürükle: birleşir! Aynı seviyeleri yan yana koyarsan GÜÇ BONUSU alırlar.";
        hud.buyButton.onClick.AddListener(TryBuy);
        hud.dropButton.onClick.AddListener(TryDrop);
        hud.menuButton.onClick.AddListener(() => LeaveTo(SaveData.MenuScene, SaveData.MenuScene));
        hud.shopButton.onClick.AddListener(() => LeaveTo(SaveData.ShopScene, SaveData.CurrentMineScene));
        hud.restartButton.onClick.AddListener(() => { SaveData.SetLevel(0); SaveData.SetBoard(""); SaveData.SetPurchases(0); NewGame(); });
        if (hud.levelCompleteNextButton != null) hud.levelCompleteNextButton.onClick.AddListener(() => { if (state == GameState.LevelComplete) AdvanceLevel(); });
    }

    void LeaveTo(string scene, string returnScene)
    {
        SaveData.SetMoney(money);
        SaveBoard();
        SaveData.ReturnScene = returnScene;
        SceneManager.LoadScene(scene);
    }

    void RefreshHudSprites(LevelData lv)
    {
        if (hud == null) return;
        for (int i = 0; i < hud.pickaxeIcons.Length && i < database.pickaxes.Length; i++)
            hud.pickaxeIcons[i].sprite = database.pickaxes[i].sprite;

        BlockData main = null;
        if (lv.spawns != null && lv.spawns.Length > 0) main = lv.spawns[0].block;
        if (lv.topRowBlock != null) main = lv.topRowBlock;
        hud.shopBlockIcon.sprite = main != null ? main.sprite : null;
        hud.shopBlockIcon.enabled = main != null;
        PickaxeData shop = database.GetPickaxe(shopLevel);
        hud.shopPickaxeIcon.sprite = shop != null ? shop.sprite : null;
    }

    void UpdateHud()
    {
        if (hud == null) return;
        var tr = new System.Globalization.CultureInfo("tr-TR");
        int count = LevelCount;
        LevelData lv = GetLevel(Mathf.Clamp(levelIndex, 0, count - 1));
        int lvNo = Mathf.Min(levelIndex + 1, count);

        hud.moneyText.text = UiKit.Money(money);
        hud.levelNameText.text = lv.levelName.ToUpper(tr);
        hud.levelCountText.text = lvNo + " / " + count;

        float prog = (lvNo - 1) / (float)count;
        if (grid != null && grid.TotalBlocks > 0)
            prog += (1f - grid.RemainingBlocks / (float)grid.TotalBlocks) / count;
        hud.progressFill.anchorMax = new Vector2(Mathf.Clamp01(prog), 1f);

        int best = Mathf.Max(board.HighestLevel, shopLevel);
        for (int i = 0; i < hud.pickaxeIcons.Length && i < database.pickaxes.Length; i++)
        {
            PickaxeData pd = database.pickaxes[i];
            Color c = pd.tint;
            c.a = pd.level <= best ? 1f : 0.3f;
            hud.pickaxeIcons[i].color = c;
        }

        hud.depthText.text = "Derinlik " + levelStartDepth + "-" + (levelStartDepth + grid.Rows) + " m";

        bool prepare = state == GameState.Prepare;
        hud.prepareGroup.SetActive(prepare);
        if (prepare)
        {
            PickaxeData shop = database.GetPickaxe(shopLevel);
            hud.buyLabel.text = shop.displayName + " Kazma Al\n(" + Price + " para)";
            hud.buyButton.interactable = money >= Price && board.HasEmptySlot;
            hud.dropButton.interactable = board.Count > 0 && board.AllIdle;
        }

        if (state == GameState.Round) hud.statusText.text = "Kazı sürüyor...  (+" + roundEarned + ")";
        else if (state == GameState.RoundEnd) hud.statusText.text = "Tur bitti!  Kazanç: +" + roundEarned;
        else hud.statusText.text = "";

        // Kazma güç bonusu (araç sinerjisi): yan yana aynı seviyeli kazmaların en yüksek bonusu
        if (hud.synergyText != null)
        {
            float bestSyn = 1f;
            foreach (Pickaxe px in board.Slots)
            {
                if (px == null || (px.state != PickaxeState.Idle && px.state != PickaxeState.Digging)) continue;
                bestSyn = Mathf.Max(bestSyn, board.SynergyMultiplier(px));
            }
            int pct = Mathf.RoundToInt((bestSyn - 1f) * 100f);
            hud.synergyText.text = "KAZMA GÜÇ BONUSU  +%" + pct;
            hud.synergyText.color = pct > 0 ? new Color(1f, 0.6f, 0.15f) : new Color(1f, 1f, 1f, 0.55f);
        }

        hud.bannerText.text = bannerTimer > 0f ? banner : "";
        hud.victoryGroup.SetActive(state == GameState.Victory);
        if (hud.levelCompleteGroup != null) hud.levelCompleteGroup.SetActive(state == GameState.LevelComplete);
        if (hud.toastText != null) hud.toastText.text = toastTimer > 0f ? toast : "";
    }

    // ---------- Dünya üzerindeki yazılar (OnGUI): kazma seviyesi / dayanıklılık, para pop-up'ları ----------

    void EnsureStyles()
    {
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.wordWrap = true;
            if (database.uiFont != null) labelStyle.font = database.uiFont;
        }
    }

    void Label(Rect r, string text, int size, TextAnchor anchor, Color color)
    {
        // Piksel font geniş olduğu için boyutu küçültüyoruz
        labelStyle.fontSize = database.uiFont != null ? Mathf.Max(8, Mathf.RoundToInt(size * 0.55f)) : size;
        labelStyle.alignment = anchor;
        labelStyle.normal.textColor = new Color(0f, 0f, 0f, color.a);
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, labelStyle);
        labelStyle.normal.textColor = color;
        GUI.Label(r, text, labelStyle);
    }

    void OnGUI()
    {
        if (database == null || board == null || cam == null) return;
        EnsureStyles();

        float s = Mathf.Min(Screen.width, Screen.height) / 1080f;
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        DrawPickaxeInfo(s);
        DrawPopups(s);
        GUI.matrix = oldMatrix;
    }

    void DrawPickaxeInfo(float s)
    {
        float pxPerUnit = Screen.height / (2f * cam.orthographicSize) / s;   // arayüz birimiyle 1 dünya birimi
        foreach (Pickaxe p in board.Slots)
        {
            if (p == null) continue;
            Vector3 sp = cam.WorldToScreenPoint(p.transform.position);
            if (sp.z < 0f) continue;
            float gx = sp.x / s;
            float gy = (Screen.height - sp.y) / s;

            Label(new Rect(gx - 60f, gy + 0.42f * pxPerUnit, 120f, 40f), "Lv " + p.Level, 28, TextAnchor.MiddleCenter, Color.white);

            if (Event.current.type == EventType.Repaint &&
                (p.state == PickaxeState.Digging || p.state == PickaxeState.Broken || p.state == PickaxeState.Done))
            {
                float ratio = Mathf.Clamp01(p.hitsLeft / (float)p.data.durability);
                Rect bg = new Rect(gx - 0.4f * pxPerUnit, gy - 0.62f * pxPerUnit, 0.8f * pxPerUnit, 10f);
                GUI.color = Color.black;
                GUI.DrawTexture(bg, Texture2D.whiteTexture);
                GUI.color = Color.Lerp(Color.red, Color.green, ratio);
                GUI.DrawTexture(new Rect(bg.x, bg.y, bg.width * ratio, bg.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }

    void DrawPopups(float s)
    {
        foreach (Popup p in popups)
        {
            Vector3 sp = cam.WorldToScreenPoint(p.pos);
            if (sp.z < 0f) continue;
            float a = 1f - p.age;
            Rect r = new Rect(sp.x / s - 60f, (Screen.height - sp.y) / s - 20f - p.age * 80f, 120f, 44f);
            Label(r, p.text, 36, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.3f, a));
        }
    }
}
