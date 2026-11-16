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
        board = new GameObject("MergeBoard").AddComponent<MergeBoard>();
        board.Init(database, grid, cam);
        grid.BlockDestroyed += OnBlockDestroyed;
        NewGame();
    }

    void NewGame()
    {
        money = database.startMoney;
        purchases = 0;
        shopLevel = 1;
        levelIndex = 0;
        board.Clear();
        LoadLevel(0);
        board.SpawnPickaxe(1, 1);
        board.SpawnPickaxe(1, 3);
        state = GameState.Prepare;
    }

    void LoadLevel(int index)
    {
        levelStartDepth = 0;
        for (int i = 0; i < index; i++) levelStartDepth += database.levels[i].rows;
        LevelData lv = database.levels[index];
        grid.Build(lv);

        // Her bölge kendi ilk kazmasını satar (Tahta -> Demir -> Elmas).
        int newShop = Mathf.Max(1, lv.shopPickaxeLevel);
        if (newShop != shopLevel) { shopLevel = newShop; purchases = 0; }
        if (cam != null) cam.backgroundColor = lv.background;
    }

    void OnBlockDestroyed(Block b)
    {
        money += b.Data.reward;
        roundEarned += b.Data.reward;
        popups.Add(new Popup { pos = b.transform.position, text = "+" + b.Data.reward, age = 0f });
    }

    void TryBuy()
    {
        if (state != GameState.Prepare) return;
        int price = Price;
        if (money < price || !board.HasEmptySlot) return;
        money -= price;
        purchases++;
        board.SpawnPickaxe(shopLevel);
    }

    void TryDrop()
    {
        if (state != GameState.Prepare || !board.AllIdle || board.Count == 0) return;
        roundEarned = 0;
        board.DropAll(grid);
        state = GameState.Round;
    }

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

        if (grid.IsCleared)
        {
            levelIndex++;
            if (levelIndex >= database.levels.Length)
            {
                state = GameState.Victory;
                return;
            }
            LoadLevel(levelIndex);
            banner = "Level tamamlandı! Daha derine iniyoruz...";
            bannerTimer = 2.5f;
        }
        state = GameState.Prepare;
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
        }
        if (buttonStyle == null)
        {
            buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.fontSize = 38;
            buttonStyle.fontStyle = FontStyle.Bold;
            buttonStyle.wordWrap = true;
        }
    }

    void Label(Rect r, string text, int size, TextAnchor anchor, Color color)
    {
        labelStyle.fontSize = size;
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

        LevelData lv = database.levels[Mathf.Clamp(levelIndex, 0, database.levels.Length - 1)];
        Label(new Rect(24f, 14f, W - 48f, 56f), "Para: " + money, 46, TextAnchor.UpperLeft, Color.white);
        Label(new Rect(24f, 66f, W - 48f, 44f),
            "Level " + (Mathf.Min(levelIndex + 1, database.levels.Length)) + "/" + database.levels.Length + " - " + lv.levelName,
            32, TextAnchor.UpperLeft, Color.white);
        Label(new Rect(24f, 106f, W - 48f, 40f),
            "Derinlik: " + levelStartDepth + " - " + (levelStartDepth + grid.Rows) + " m",
            28, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.85f));

        if (bannerTimer > 0f)
            Label(new Rect(40f, H * 0.35f, W - 80f, 160f), banner, 56, TextAnchor.MiddleCenter, Color.yellow);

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
