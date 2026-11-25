using System.Collections.Generic;
using UnityEngine;

public enum GameState { Prepare, Round, RoundEnd, Victory }

/// <summary>
/// Oyun akışı: Hazırlan (kazma al / birleştir) -> DROP -> kazılır -> tüm kazmalar kırılınca tur biter
/// -> ödül -> tekrar. Bir level'ın tüm blokları kırılınca bir sonraki level, kalınan derinlikten devam eder.
/// </summary>
public class GameManager : MonoBehaviour
{
    public GameDatabase database;

    const float BaseCamY = 1.2f;

    GridManager grid;
    MergeBoard board;
    Camera cam;

    GameState state;
    int money, levelIndex, purchases, roundEarned, levelStartDepth;
    float stateTimer, bannerTimer;
    string banner = "";

    class Popup { public Vector3 pos; public string text; public float age; }
    readonly List<Popup> popups = new List<Popup>();

    GUIStyle labelStyle, buttonStyle;

    int shopLevel = 1;   // şu an mağazada satılan kazma seviyesi (bölgeye göre değişir)

    int Price
    {
        get
        {
            PickaxeData d = database.GetPickaxe(shopLevel);
            return Mathf.RoundToInt(d.buyCost * Mathf.Pow(database.toolCostGrowth, purchases));
        }
    }

    void Awake()
    {
        cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();

        // Editörde dizilmiş level önizlemesini sil; oyun kendi level'ını kurar.
        foreach (LevelPreview p in FindObjectsByType<LevelPreview>(FindObjectsSortMode.None))
        {
            if (p != null) Destroy(p.gameObject);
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

        grid = new GameObject("Grid").AddComponent<GridManager>();
        grid.torchSprite = database.torchSprite;
        grid.hitVfx = database.hitVfx;
        grid.breakVfx = database.breakVfx;
        grid.chainVfx = database.chainVfx;
        board = new GameObject("MergeBoard").AddComponent<MergeBoard>();
        board.Init(database, grid, cam);
        grid.BlockDestroyed += OnBlockDestroyed;
        NewGame();
    }

    void NewGame()
    {
        money = SaveData.GetMoney(database.startMoney);   // para sahneler arası ve oyun kapanınca korunur
        purchases = 0;
        shopLevel = 1;
        levelIndex = Mathf.Clamp(SaveData.GetLevel(), 0, database.levels.Length - 1);   // kaldığın level'dan devam
        board.Clear();
        LoadLevel(levelIndex);
        // Kazmalar sahne açılınca boş başlar; para kazma almaya yetmiyorsa oyuncu takılmasın diye bir kazmalık para verilir.
        if (money < Price) money = Price;
        state = GameState.Prepare;
    }

    void LoadLevel(int index)
    {
        levelStartDepth = 0;
        for (int i = 0; i < index; i++) levelStartDepth += database.levels[i].rows;
        LevelData lv = database.levels[index];
        grid.Build(lv, index);

        // Her bölge kendi ilk kazmasını satar (Tahta -> Demir -> Elmas).
        int newShop = Mathf.Max(1, lv.shopPickaxeLevel);
        if (newShop != shopLevel) { shopLevel = newShop; purchases = 0; }
        if (cam != null) cam.backgroundColor = lv.background;
    }

    void OnBlockDestroyed(Block b)
    {
        int gain = Mathf.RoundToInt(b.Data.reward * Upgrades.RewardMult);
        money += gain;
        roundEarned += gain;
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
    }

    void TryDrop()
    {
        if (state != GameState.Prepare || !board.AllIdle || board.Count == 0) return;
        roundEarned = 0;
        board.DropAll(grid);
        state = GameState.Round;
    }

    void OnApplicationPause(bool paused) { if (paused) SaveData.SetMoney(money); }
    void OnApplicationQuit() { SaveData.SetMoney(money); }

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
    }

    void FinishRound()
    {
        board.ReturnAll();   // kazmalar tamir edilip yerine döner
        SaveData.SetMoney(money);

        if (grid.IsCleared)
        {
            levelIndex++;
            if (levelIndex >= database.levels.Length)
            {
                state = GameState.Victory;
                SaveData.SetLevel(0);   // oyun bitti, bir sonraki açılış baştan
                return;
            }
            LoadLevel(levelIndex);
            SaveData.SetLevel(levelIndex);
            banner = "Level tamamlandı! Daha derine iniyoruz...";
            bannerTimer = 2.5f;
        }
        state = GameState.Prepare;
    }

    void UpdateCamera(float dt)
    {
        if (cam == null) return;
        cam.orthographicSize = Mathf.Max(5.5f, 3.6f / Mathf.Max(0.1f, cam.aspect));

        float targetY = BaseCamY;
        if (state == GameState.Round || state == GameState.RoundEnd)
        {
            float lowest = board.LowestActiveY();
            targetY = Mathf.Min(BaseCamY, lowest - 1.5f);
        }

        Vector3 p = cam.transform.position;
        p.x = 0f;
        p.y = Mathf.Lerp(p.y, targetY, 1f - Mathf.Exp(-6f * dt));
        p.z = -10f;
        cam.transform.position = p;
    }

    // ---------- Basit arayüz (OnGUI) ----------

    void EnsureStyles()
    {
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.wordWrap = true;
            if (database.uiFont != null) labelStyle.font = database.uiFont;
        }
        if (buttonStyle == null)
        {
            buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.fontSize = 38;
            buttonStyle.fontStyle = FontStyle.Bold;
            buttonStyle.wordWrap = true;
            if (database.uiFont != null) { buttonStyle.font = database.uiFont; buttonStyle.fontSize = 22; }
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
        float W = Screen.width / s;
        float H = Screen.height / s;

        DrawPickaxeInfo(s);
        DrawPopups(s);

        DrawTopBar(W);

        if (bannerTimer > 0f)
            Label(new Rect(40f, H * 0.35f, W - 80f, 160f), banner, 56, TextAnchor.MiddleCenter, Color.yellow);

        if (state == GameState.Prepare)
        {
            float tw = 230f, th = 70f, ty = 178f;
            if (GUI.Button(new Rect(14f, ty, tw, th), "MENÜ", buttonStyle))
            {
                SaveData.SetMoney(money);
                UnityEngine.SceneManagement.SceneManager.LoadScene(SaveData.MenuScene);
            }
            if (GUI.Button(new Rect(W - 14f - tw, ty, tw, th), "MAĞAZA", buttonStyle))
            {
                SaveData.SetMoney(money);
                SaveData.ReturnScene = SaveData.MineScene;
                UnityEngine.SceneManagement.SceneManager.LoadScene(SaveData.ShopScene);
            }
        }

        if (state == GameState.Prepare)
        {
            float bw = 420f, bh = 120f, y = H - bh - 30f;
            Label(new Rect(20f, y - 70f, W - 40f, 60f),
                "Aynı seviyedeki iki kazmayı üst üste sürükle: birleşir!", 30, TextAnchor.MiddleCenter, Color.white);

            GUI.enabled = money >= Price && board.HasEmptySlot;
            if (GUI.Button(new Rect(W / 2f - bw - 15f, y, bw, bh), database.GetPickaxe(shopLevel).displayName + " Kazma Al\n(" + Price + " para)", buttonStyle)) TryBuy();

            GUI.enabled = board.Count > 0 && board.AllIdle;
            if (GUI.Button(new Rect(W / 2f + 15f, y, bw, bh), "DROP!", buttonStyle)) TryDrop();
            GUI.enabled = true;
        }
        else if (state == GameState.Round)
        {
            Label(new Rect(20f, H - 150f, W - 40f, 100f), "Kazı sürüyor...  (+" + roundEarned + ")", 44, TextAnchor.MiddleCenter, Color.white);
        }
        else if (state == GameState.RoundEnd)
        {
            Label(new Rect(20f, H - 170f, W - 40f, 120f), "Tur bitti!  Kazanç: +" + roundEarned, 54, TextAnchor.MiddleCenter, Color.yellow);
        }
        else if (state == GameState.Victory)
        {
            Label(new Rect(40f, H * 0.3f, W - 80f, 240f),
                "TEBRİKLER!\nTüm " + database.levels.Length + " leveli bitirdin.", 64, TextAnchor.MiddleCenter, Color.yellow);
            if (GUI.Button(new Rect(W / 2f - 220f, H * 0.6f, 440f, 120f), "Baştan Başla", buttonStyle)) NewGame();
        }

        GUI.matrix = oldMatrix;
    }


    // ---------- Üst panel (tasarıma göre: Para | Bölge/Level + kazma zinciri | Blok & kazma) ----------

    static readonly Color Gold = new Color(0.80f, 0.62f, 0.25f, 1f);
    static readonly Color GoldDark = new Color(0.45f, 0.32f, 0.10f, 1f);
    static readonly Color Stone = new Color(0.20f, 0.21f, 0.24f, 1f);

    void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Frame(Rect r, Color inner)
    {
        Fill(r, GoldDark);
        Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), Gold);
        Fill(new Rect(r.x + 7f, r.y + 7f, r.width - 14f, r.height - 14f), inner);
    }

    void DrawSprite(Rect r, Sprite sp, float alpha = 1f)
    {
        if (sp == null || sp.texture == null) return;
        Rect tr = sp.textureRect;
        Rect uv = new Rect(tr.x / sp.texture.width, tr.y / sp.texture.height, tr.width / sp.texture.width, tr.height / sp.texture.height);
        float aspect = tr.width / tr.height;
        Rect fit = r;
        if (aspect > 1f) { fit.height = r.width / aspect; fit.y = r.y + (r.height - fit.height) / 2f; }
        else { fit.width = r.height * aspect; fit.x = r.x + (r.width - fit.width) / 2f; }
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTextureWithTexCoords(fit, sp.texture, uv);
        GUI.color = Color.white;
    }

    string Money(int v)
    {
        return v.ToString("N0", new System.Globalization.CultureInfo("tr-TR"));
    }

    void DrawTopBar(float W)
    {
        LevelData lv = database.levels[Mathf.Clamp(levelIndex, 0, database.levels.Length - 1)];
        float m = 14f, top = 10f, h = 150f, gap = 8f;
        float total = W - 2f * m - 2f * gap;
        float wL = total * 0.27f, wC = total * 0.46f, wR = total - wL - wC;
        Rect rL = new Rect(m, top, wL, h);
        Rect rC = new Rect(rL.xMax + gap, top, wC, h);
        Rect rR = new Rect(rC.xMax + gap, top, wR, h);

        if (Event.current.type == EventType.Repaint)
        {
            Fill(new Rect(0f, 0f, W, top + h + 8f), new Color(0.07f, 0.07f, 0.09f, 0.88f));
            Frame(rL, new Color(0.30f, 0.23f, 0.06f, 1f));
            Frame(rC, new Color(0.10f, 0.08f, 0.10f, 1f));
            Frame(rR, new Color(0.10f, 0.20f, 0.42f, 1f));
        }

        // Sol: para
        Label(new Rect(rL.x, rL.y + 12f, rL.width, 34f), "KAZANILAN PARA", 24, TextAnchor.MiddleCenter, Gold);
        Label(new Rect(rL.x + 8f, rL.y + 55f, rL.width - 16f, 70f), Money(money), 40, TextAnchor.MiddleCenter, Color.white);

        // Orta: bölge adı, level sayacı, ilerleme, kazma zinciri
        Label(new Rect(rC.x, rC.y + 10f, rC.width, 32f), lv.levelName.ToUpper(new System.Globalization.CultureInfo("tr-TR")), 26, TextAnchor.MiddleCenter, Gold);
        int lvNo = Mathf.Min(levelIndex + 1, database.levels.Length);
        Label(new Rect(rC.x, rC.y + 40f, rC.width, 40f), lvNo + " / " + database.levels.Length, 34, TextAnchor.MiddleCenter, Color.white);

        float bx = rC.x + 22f, bw = rC.width - 44f;
        if (Event.current.type == EventType.Repaint)
        {
            float prog = (lvNo - 1) / (float)database.levels.Length;
            if (grid != null && grid.TotalBlocks > 0)
                prog += (1f - grid.RemainingBlocks / (float)grid.TotalBlocks) / database.levels.Length;
            Fill(new Rect(bx, rC.y + 82f, bw, 12f), new Color(0.2f, 0.12f, 0.1f, 1f));
            Fill(new Rect(bx, rC.y + 82f, bw * Mathf.Clamp01(prog), 12f), new Color(0.95f, 0.75f, 0.25f, 1f));
        }

        int n = database.pickaxes.Length;
        int best = board != null ? board.HighestLevel : 0;
        float icon = Mathf.Min(44f, (bw - (n - 1) * 3f) / n);
        float ix = rC.x + (rC.width - (icon * n + (n - 1) * 3f)) / 2f;
        for (int i = 0; i < n; i++)
        {
            Rect ir = new Rect(ix + i * (icon + 3f), rC.y + 100f, icon, icon);
            Fill(ir, new Color(0.25f, 0.2f, 0.18f, 1f));
            PickaxeData pd = database.pickaxes[i];
            if (Event.current.type == EventType.Repaint)
                DrawSprite(new Rect(ir.x + 3f, ir.y + 3f, ir.width - 6f, ir.height - 6f), pd.sprite, pd.level <= Mathf.Max(best, shopLevel) ? 1f : 0.3f);
        }

        // Sağ: bu bölgenin ana bloğu + satılan kazma + derinlik
        Label(new Rect(rR.x, rR.y + 10f, rR.width, 32f), "MAĞAZA KAZMASI", 22, TextAnchor.MiddleCenter, new Color(0.45f, 0.8f, 1f));
        PickaxeData shop = database.GetPickaxe(shopLevel);
        BlockData mainBlock = null;
        if (lv.spawns != null && lv.spawns.Length > 0) mainBlock = lv.spawns[0].block;
        if (lv.topRowBlock != null) mainBlock = lv.topRowBlock;
        if (Event.current.type == EventType.Repaint)
        {
            float sz = 58f;
            if (mainBlock != null) DrawSprite(new Rect(rR.center.x - 38f - sz, rR.y + 48f, sz, sz), mainBlock.sprite);
            if (shop != null) DrawSprite(new Rect(rR.center.x + 38f, rR.y + 48f, sz, sz), shop.sprite);
        }
        Label(new Rect(rR.center.x - 38f, rR.y + 52f, 76f, 50f), "+", 40, TextAnchor.MiddleCenter, Color.white);
        Label(new Rect(rR.x, rR.y + 112f, rR.width, 30f),
            "Derinlik " + levelStartDepth + "-" + (levelStartDepth + grid.Rows) + " m", 22, TextAnchor.MiddleCenter, Color.white);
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
