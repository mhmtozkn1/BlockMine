using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menü: BlockMine > Kurulumu Çalıştır
/// Veri dosyalarını (blok, kazma, level, database) oluşturur ve sahneye GameManager'ı koyar.
/// Assets/Sprites altında uygun isimli görsel varsa onu kullanır, yoksa geçici (placeholder) görsel üretir.
/// Tekrar çalıştırmak güvenlidir: mevcut ayarlarınızı (can, hasar...) ezmez, sadece sprite'ları günceller.
/// </summary>
public static class BlockMineSetup
{
    const string DataDir = "Assets/Data";
    const string SpriteDir = "Assets/Sprites";
    const string MineScenePath = "Assets/Scenes/SampleScene.unity";   // Maden sahnesi
    const string PlaceholderDir = "Assets/Sprites/Placeholders";

    class BlockDef
    {
        public string file, display;
        public string[] aliases;
        public float hp;
        public int reward;
        public Color baseCol;
        public Color? spot;
        public int chainR;
        public float chainDmg;

        public BlockDef(string file, string display, string[] aliases, float hp, int reward,
                        Color baseCol, Color? spot, int chainR = 0, float chainDmg = 0f)
        {
            this.file = file; this.display = display; this.aliases = aliases; this.hp = hp; this.reward = reward;
            this.baseCol = baseCol; this.spot = spot; this.chainR = chainR; this.chainDmg = chainDmg;
        }
    }

    class LevelDef
    {
        public string name;
        public int rows;
        public Color bg;
        public (string key, float top, float bottom)[] spawns;
    }

    static Color C(int hex)
    {
        return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f);
    }

    [MenuItem("BlockMine/Kurulumu Çalıştır")]
    public static void RunSetup()
    {
        if (!OpenMineScene()) return;

        EnsureFolder(DataDir + "/Blocks");
        EnsureFolder(DataDir + "/Pickaxes");
        EnsureFolder(DataDir + "/Levels");
        EnsureFolder(SpriteDir + "/Blocks");
        EnsureFolder(SpriteDir + "/Pickaxes");
        EnsureFolder(PlaceholderDir);

        CheckInputHandling();
        FixSpriteImporters();

        // ---------------- Bloklar ----------------
        Color stone = C(0x9A9A9A);
        BlockDef[] defs =
        {
            new BlockDef("CimenliToprak", "Çimenli Toprak", new[]{"cimenlitoprak","grassdirt"}, 10f, 5, C(0x6FA84A), null),
            new BlockDef("Toprak", "Toprak", new[]{"toprak","dirt"}, 10f,   5,   C(0xD98C6C), null),
            new BlockDef("Tas",    "Taş",    new[]{"tas","stone"},           25f,   12,   stone,       null),
            new BlockDef("Komur",  "Kömür",  new[]{"komur","coal"},          50f,   30,  stone,       C(0x2B2B2B)),
            new BlockDef("Demir",  "Demir",  new[]{"demir","iron"},          100f,  75,  stone,       C(0xE0A878)),
            new BlockDef("Gumus",  "Gümüş",  new[]{"gumus","silver"},        160f,  138,  stone,       C(0xE8EEF5)),
            new BlockDef("Altin",  "Altın",  new[]{"altin","gold"},          250f,  225,  stone,       C(0xFFD23F)),
            new BlockDef("Elmas",  "Elmas",  new[]{"elmas","diamond"},       400f,  450, stone,       C(0x4FE3F0)),
            new BlockDef("Ruby",   "Ruby",   new[]{"ruby","yakut"},          800f,  1125, stone,       C(0xE0203A), 1, 120f),
        };

        Dictionary<string, BlockData> blockMap = new Dictionary<string, BlockData>();
        List<BlockData> blockList = new List<BlockData>();
        int realBlockSprites = 0;
        foreach (BlockDef d in defs)
        {
            Sprite sp = FindSprite(d.aliases);
            if (sp != null) realBlockSprites++;
            else sp = MakeBlockSprite(d.file, d.baseCol, d.spot);

            bool isNew;
            BlockData asset = LoadOrCreate<BlockData>(DataDir + "/Blocks/" + d.file + ".asset", out isNew);
            // Her kurulumda tüm alanlar yeniden yazılır (eski/varsayılan kalmış asset'ler düzelsin)
            {
                asset.displayName = d.display;
                asset.maxHealth = d.hp;
                asset.reward = d.reward;
                asset.chainRadius = d.chainR;
                asset.chainDamage = d.chainDmg;
            }
            asset.sprite = sp;
            asset.vfxColor = d.spot ?? d.baseCol;
            asset.lightDamageSprite = FindSprite(Suffixed(d.aliases, "hafif", "hafifkirik", "catlak1", "2"));
            asset.heavyDamageSprite = FindSprite(Suffixed(d.aliases, "kirik", "tamkirik", "catlak2", "3"));
            EditorUtility.SetDirty(asset);
            blockMap[d.file] = asset;
            blockList.Add(asset);
        }

        // Çimenli toprağın kendi hasar görseli yoksa düz toprağınkini kullan.
        BlockData grassBlock = blockMap["CimenliToprak"];
        BlockData dirtBlock = blockMap["Toprak"];
        if (grassBlock.lightDamageSprite == null) grassBlock.lightDamageSprite = dirtBlock.lightDamageSprite;
        if (grassBlock.heavyDamageSprite == null) grassBlock.heavyDamageSprite = dirtBlock.heavyDamageSprite;
        EditorUtility.SetDirty(grassBlock);

        // ---------------- Kazmalar (9 seviye: her bölgede 3) ----------------
        string[] pickNames = { "Tahta", "Gelişmiş Tahta", "Taş", "Demir", "Gelişmiş Demir", "Altın", "Elmas", "Gelişmiş Elmas", "Ruby" };
        string[][] pickAliases =
        {
            new[]{"kazmatahta","tahtakazma","woodpickaxe"},
            new[]{"kazmagelismistahta","gelismistahtakazma"},
            new[]{"kazmatas","taskazma","stonepickaxe"},
            new[]{"kazmademir","demirkazma","ironpickaxe"},
            new[]{"kazmagelismisdemir","gelismisdemirkazma"},
            new[]{"kazmaaltin","altinkazma","goldpickaxe"},
            new[]{"kazmaelmas","elmaskazma","diamondpickaxe"},
            new[]{"kazmagelismiselmas","gelismiselmaskazma"},
            new[]{"kazmaruby","rubykazma","rubypickaxe"},
        };
        float[] damage     = { 5f, 11f, 24f, 52f, 110f, 230f, 480f, 1000f, 2100f };
        int[]   durability = { 10, 12, 14, 16, 18, 20, 22, 24, 26 };
        float[] interval   = { 0.40f, 0.38f, 0.36f, 0.34f, 0.32f, 0.30f, 0.28f, 0.26f, 0.24f };
        int[]   buyCost    = { 20, 35, 60, 100, 170, 300, 600, 1000, 1800 };
        Color[] tints = { C(0xC08A5A), C(0xE0B97F), C(0x9A9A9A), C(0xD0D0D8), C(0x9FB6CD), C(0xFFD34D), C(0x5FE0F5), C(0x2AA7D8), C(0xFF4D5E) };

        Sprite genericPick = FindSprite("kazma", "pickaxe", "tool");
        List<PickaxeData> pickList = new List<PickaxeData>();
        int realPickSprites = 0;
        for (int lv = 1; lv <= pickNames.Length; lv++)
        {
            List<string> names = new List<string>(pickAliases[lv - 1]) { "kazma" + lv, "pickaxe" + lv, "tool" + lv };
            Sprite sp = FindSprite(names.ToArray());
            bool specific = sp != null;   // bu seviyeye özel görsel var mı?
            if (specific) realPickSprites++;
            else if (genericPick != null) { sp = genericPick; realPickSprites++; }
            else sp = MakePickaxeSprite();

            bool isNew;
            PickaxeData asset = LoadOrCreate<PickaxeData>(DataDir + "/Pickaxes/Pickaxe" + lv + ".asset", out isNew);
            {
                asset.damage = damage[lv - 1];
                asset.durability = durability[lv - 1];
                asset.hitInterval = interval[lv - 1];
                asset.fallSpeed = 9f;
                asset.buyCost = buyCost[lv - 1];
            }
            asset.level = lv;
            asset.displayName = pickNames[lv - 1];
            asset.sprite = sp;
            // Gerçek görsel (özel ya da ortak) varsa renklendirme yok; sadece geçici görselde seviyeyi renkle ayırt et.
            asset.tint = (specific || genericPick != null) ? Color.white : tints[lv - 1];
            EditorUtility.SetDirty(asset);
            pickList.Add(asset);
        }

        AssetDatabase.SaveAssets();

        // ---------------- Level'lar (8 adet, 3 derinlik bölgesi) ----------------
        LevelDef[] lvDefs =
        {
            new LevelDef { name = "Yüzey Madeni 1", rows = 10, bg = C(0x7EBDE9), spawns = new[]{ ("Toprak",1f,0.6f), ("Tas",0f,0.4f) } },
            new LevelDef { name = "Yüzey Madeni 2", rows = 10, bg = C(0x7C8FB5), spawns = new[]{ ("Toprak",0.5f,0f), ("Tas",1f,1f), ("Komur",0f,0.35f) } },
            new LevelDef { name = "Kömür Damarları (geçiş)", rows = 12, bg = C(0x6A6E85), spawns = new[]{ ("Tas",0.6f,0.2f), ("Komur",1f,1f), ("Demir",0f,0.5f) } },
            new LevelDef { name = "Demir Madeni", rows = 12, bg = C(0x54506A), spawns = new[]{ ("Tas",0.3f,0f), ("Komur",0.3f,0f), ("Demir",1f,1f), ("Gumus",0f,0.4f) } },
            new LevelDef { name = "Gümüş Madeni", rows = 12, bg = C(0x443F59), spawns = new[]{ ("Demir",0.5f,0.2f), ("Gumus",1f,1f), ("Altin",0f,0.3f) } },
            new LevelDef { name = "Altın Madeni (geçiş)", rows = 12, bg = C(0x38304A), spawns = new[]{ ("Gumus",0.3f,0f), ("Altin",1f,1f), ("Elmas",0f,0.5f) } },
            new LevelDef { name = "Kristal Derinliği 1", rows = 12, bg = C(0x2B2240), spawns = new[]{ ("Altin",0.4f,0.1f), ("Elmas",1f,1f), ("Ruby",0f,0.2f) } },
            new LevelDef { name = "Kristal Derinliği 2", rows = 12, bg = C(0x1E1230), spawns = new[]{ ("Elmas",1f,0.6f), ("Ruby",0.3f,1f) } },
        };

        int[] shopLevels = { 1, 1, 4, 4, 4, 7, 7, 7 };   // Tahta -> Demir -> Elmas
        List<LevelData> levelList = new List<LevelData>();
        for (int i = 0; i < lvDefs.Length; i++)
        {
            bool isNew;
            LevelData asset = LoadOrCreate<LevelData>(DataDir + "/Levels/Level" + (i + 1) + ".asset", out isNew);
            // Level verisi her kurulumda yenilenir (eski/boş level asset'leri düzelsin). Level ayarını elle değiştirmek istersen LevelData.seed ve rows dışında kurulum sonrası yap.
            {
                asset.levelName = lvDefs[i].name;
                asset.rows = lvDefs[i].rows;
                asset.background = lvDefs[i].bg;
                List<LevelData.SpawnEntry> entries = new List<LevelData.SpawnEntry>();
                foreach (var sp in lvDefs[i].spawns)
                {
                    entries.Add(new LevelData.SpawnEntry { block = blockMap[sp.key], weightTop = sp.top, weightBottom = sp.bottom });
                }
                asset.spawns = entries.ToArray();
            }
            asset.shopPickaxeLevel = shopLevels[i];
            // Arka plan görseli: Assets/Sprites/Backgrounds/Level1_Arkaplan.png, Level2_Arkaplan.png ...
            asset.backgroundSprite = FindSprite("level" + (i + 1) + "arkaplan", "level" + (i + 1) + "background");
            if (i == 0)
            {
                asset.backgroundSurface = 0.341f;   // görselde çimen/yüzey çizgisi (262 / 768 px)
                asset.backgroundWidth = 22f;
                asset.undergroundColor = C(0x211B1E);
            }
            asset.topRowBlock = (i == 0) ? blockMap["CimenliToprak"] : null;   // sadece Level 1'in en üst satırı çimenli
            EditorUtility.SetDirty(asset);
            levelList.Add(asset);
        }

        // ---------------- Database ----------------
        bool dbNew;
        GameDatabase db = LoadOrCreate<GameDatabase>(DataDir + "/GameDatabase.asset", out dbNew);
        db.blocks = blockList.ToArray();
        db.pickaxes = pickList.ToArray();
        db.levels = levelList.ToArray();
        db.torchSprite = FindSprite("mesale", "torch");
        db.boardSprite = FindSprite("mergeboard", "birlestirme");
        BuildVfxPrefabs(db);
        db.uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PressStart2P.ttf");
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();

        // ---------------- Sahne ----------------
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            GameObject go = new GameObject("GameManager");
            gm = go.AddComponent<GameManager>();
        }
        gm.database = db;
        EditorUtility.SetDirty(gm);

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.transform.position = new Vector3(0f, 1.2f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = lvDefs[0].bg;
            EditorUtility.SetDirty(cam);
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        AssetDatabase.SaveAssets();
        if (File.Exists(MineScenePath)) BuildMenuScenes(db, MineScenePath);
        // Sahne değişince Unity bellekteki asset'leri boşaltabilir; veritabanını diskten yeniden yükle.
        db = LoadDb();
        UiBuild.font = db.uiFont;
        BuildMineObjects(db);

        BuildPreview(db);
        BuildEndlessScene();

        string msg = "BlockMine kurulumu tamam.\n\n" +
                     "Blok görselleri: " + realBlockSprites + "/9 gerçek, kalanı geçici.\n" +
                     "Kazma görselleri: " + realPickSprites + "/9 gerçek, kalanı geçici.\n\n" +
                     "Level'lar Scene penceresine dizildi (Play'e basmadan görünür).\nŞimdi Play'e basabilirsiniz.";
        Debug.Log(msg);
        EditorUtility.DisplayDialog("BlockMine", msg, "Tamam");
    }

    // Sonsuz mod sahnesi: maden sahnesinin kopyası. Hazır dizili level'lar çıkarılır (50 level oyun sırasında üretilir)
    // ve GameManager.endless işaretlenir. Kurulum her çalışınca maden sahnesinden yeniden kopyalanır.
    static void BuildEndlessScene()
    {
        if (!File.Exists(MineScenePath)) return;
        var mine = EditorSceneManager.GetActiveScene();
        if (mine.path == MineScenePath) EditorSceneManager.SaveScene(mine);

        string dir = Path.GetDirectoryName(MineScenePath).Replace('\\', '/');
        string path = dir + "/Sonsuz.unity";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        if (!AssetDatabase.CopyAsset(MineScenePath, path)) { Debug.LogError("Sonsuz sahnesi oluşturulamadı."); return; }

        var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        foreach (GameObject root in sc.GetRootGameObjects())
        {
            if (root != null && root.GetComponentInChildren<LevelPreview>(true) != null) Object.DestroyImmediate(root);
        }
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null) { gm.endless = true; EditorUtility.SetDirty(gm); }
        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc, path);

        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(x => x.path == path);
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();

        EditorSceneManager.OpenScene(MineScenePath, OpenSceneMode.Single);   // maden sahnesine geri dön
    }

    [MenuItem("BlockMine/Değerleri Sıfırla")]
    public static void ResetData()
    {
        if (!EditorUtility.DisplayDialog("BlockMine",
                "Tüm blok, kazma ve level ayarları varsayılan değerlerle yeniden yazılacak. Devam edilsin mi?",
                "Evet", "İptal")) return;
        // Klasörü silmek yerine tüm değerleri yeniden yazıyoruz (kurulum artık her alanı baştan doldurur).
        RunSetup();
    }

    // ---------------- Level önizlemesi (Play'e basmadan Scene'de görünür) ----------------

    [MenuItem("BlockMine/Level'ları Sahneye Diz (Önizleme)")]
    public static void BuildPreviewMenu()
    {
        if (!OpenMineScene()) return;
        GameDatabase db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DataDir + "/GameDatabase.asset");
        if (db == null || db.levels == null || db.levels.Length == 0)
        {
            EditorUtility.DisplayDialog("BlockMine", "Önce BlockMine > Kurulumu Çalıştır'ı çalıştırın.", "Tamam");
            return;
        }
        EnsureFolder(PlaceholderDir);
        BuildPreview(db);
    }

    static void BuildPreview(GameDatabase db)
    {
        db = LoadDb() ?? db;
        foreach (LevelPreview old in Object.FindObjectsByType<LevelPreview>(FindObjectsSortMode.None))
        {
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        Sprite white = WhiteSprite();
        GameObject root = new GameObject("Level'lar (Play'de sırası gelen level oynanır)");
        root.AddComponent<LevelPreview>();

        GameObject firstLevel = null;
        AddVfxSamples(db);
        float y = 0f;
        int depth = 0;
        for (int i = 0; i < db.levels.Length; i++)
        {
            LevelData lv = db.levels[i];
            if (lv == null) continue;
            BlockData[,] layout = LevelBuilder.Generate(lv, i);
            int rows = layout.GetLength(1);

            GameObject lvObj = new GameObject("Level " + (i + 1) + " - " + lv.levelName);
            lvObj.transform.SetParent(root.transform, false);
            lvObj.transform.position = new Vector3(0f, y, 0f);
            PickaxeData shop = db.GetPickaxe(lv.shopPickaxeLevel);
            LevelRoot lr = lvObj.AddComponent<LevelRoot>();
            lr.index = i;
            lr.rows = rows;
            LevelPreview lp = lvObj.AddComponent<LevelPreview>();
            lp.title = "LEVEL " + (i + 1) + " - " + lv.levelName +
                       "\nDerinlik: " + depth + " - " + (depth + rows) + " m" +
                       "\nMağaza: " + (shop != null ? shop.displayName : "-") + " kazma";
            if (i == 0) firstLevel = lvObj;

            // Arka plan: görsel varsa görsel, yoksa düz renk şeridi
            if (lv.backgroundSprite != null)
            {
                LevelBackdrop.Create(lvObj.transform, lv, lvObj.transform.position);
            }
            else
            {
            GameObject bg = new GameObject("Arka plan");
            bg.transform.SetParent(lvObj.transform, false);
            bg.transform.position = new Vector3(0f, y - rows / 2f, 0f);
            bg.transform.localScale = new Vector3(GridManager.Columns + 2f, rows, 1f);
            SpriteRenderer bsr = bg.AddComponent<SpriteRenderer>();
            bsr.sprite = white;
            bsr.color = lv.background;
            bsr.sortingOrder = -10;
            }

            // Bloklar
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < GridManager.Columns; c++)
                {
                    BlockData d = layout[c, r];
                    if (d == null) continue;
                    GameObject go = new GameObject(d.displayName);
                    go.transform.SetParent(lvObj.transform, false);
                    go.transform.position = new Vector3((c - (GridManager.Columns - 1) / 2f) * GridManager.CellSize,
                                                        y - (r + 0.5f) * GridManager.CellSize, 0f);
                    go.AddComponent<Block>().EditorSetup(d, c, r);   // gerçek blok: oyun bunu oynar
                }
            }


            if (db.torchSprite != null && i >= Torch.FirstLevelIndex)
            {
                for (int r = 2; r < rows; r += 4)
                {
                    float ty = y - (r + 0.5f) * GridManager.CellSize;
                    Torch.Create(lvObj.transform, db.torchSprite, new Vector3(-GridManager.TorchX, ty, 0f), false, true);
                    Torch.Create(lvObj.transform, db.torchSprite, new Vector3(GridManager.TorchX, ty, 0f), true, true);
                }
            }

            y -= rows;
            depth += rows;
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);

        if (firstLevel != null)
        {
            Selection.activeGameObject = firstLevel;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        }
    }

    static void AddBoardPreview(Transform parent, GameDatabase db, Sprite white)
    {
        GameObject board = new GameObject("Kazma ızgarası (başlangıç)");
        board.transform.SetParent(parent, false);

        if (db.boardSprite != null)
        {
            GameObject panel = new GameObject("Birleştirme Paneli");
            panel.transform.SetParent(board.transform, false);
            panel.transform.position = new Vector3(MergeBoard.PanelCenter.x, MergeBoard.PanelCenter.y, 0f);
            panel.transform.localScale = Vector3.one * (db.boardSprite.rect.width / MergeBoard.PanelPixels / db.boardSprite.bounds.size.x);
            SpriteRenderer psr = panel.AddComponent<SpriteRenderer>();
            psr.sprite = db.boardSprite;
            psr.sortingOrder = -8;
        }
        else
        {
            for (int r = 0; r < MergeBoard.Rows; r++)
            {
                for (int c = 0; c < GridManager.Columns; c++)
                {
                    GameObject slot = new GameObject("Slot");
                    slot.transform.SetParent(board.transform, false);
                    slot.transform.position = new Vector3((c - (GridManager.Columns - 1) / 2f) * GridManager.CellSize, MergeBoard.RowY[r], 0f);
                    slot.transform.localScale = Vector3.one * 0.95f;
                    SpriteRenderer sr = slot.AddComponent<SpriteRenderer>();
                    sr.sprite = white;
                    sr.color = new Color(1f, 1f, 1f, 0.2f);
                    sr.sortingOrder = -5;
                }
            }
        }
    }

    static Sprite WhiteSprite()
    {
        string path = PlaceholderDir + "/White.png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] px = new Color[16];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        return SavePng(tex, path, 4);   // 4x4 piksel, 4 PPU = tam 1 birimlik kare
    }

    // ---------------- Ana Menü ve Mağaza sahneleri ----------------

    /// <summary>Kurulum/önizleme her zaman Maden sahnesinde çalışır (Ana Menü ya da Mağaza açıkken bozulmasın diye).</summary>
    static bool OpenMineScene()
    {
        if (!File.Exists(MineScenePath)) return true;   // sahne yoksa mevcut sahneyle devam
        if (EditorSceneManager.GetActiveScene().path == MineScenePath) return true;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        EditorSceneManager.OpenScene(MineScenePath, OpenSceneMode.Single);
        return true;
    }

    static void BuildMenuScenes(GameDatabase db, string minePath)
    {
        string dir = Path.GetDirectoryName(minePath).Replace('\\', '/');
        string menuPath = dir + "/AnaMenu.unity";
        string shopPath = dir + "/Magaza.unity";

        MakeScreenScene(menuPath, db, true);
        MakeScreenScene(shopPath, db, false);

        // Build Settings: Ana Menü, Maden, Mağaza
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(menuPath, true),
            new EditorBuildSettingsScene(minePath, true),
            new EditorBuildSettingsScene(shopPath, true),
        };

        // Maden sahnesine geri dön (önizleme orada kurulacak)
        EditorSceneManager.OpenScene(minePath, OpenSceneMode.Single);
    }

    static GameDatabase LoadDb()
    {
        return AssetDatabase.LoadAssetAtPath<GameDatabase>(DataDir + "/GameDatabase.asset");
    }

    static void MakeScreenScene(string path, GameDatabase db, bool menu)
    {
        var sc = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        db = LoadDb();   // NewScene sonrası asset referansı boşalmış olabilir
        UiBuild.font = db.uiFont;
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = menu ? new Color(0.10f, 0.08f, 0.14f) : new Color(0.12f, 0.10f, 0.08f);
        }
        UiBuild.EnsureEventSystem();
        if (menu) BuildMenuUi(db); else BuildShopUi(db);
        EditorSceneManager.SaveScene(sc, path);
    }

    static void BuildMenuUi(GameDatabase db)
    {
        Vector2 z = Vector2.zero, o = Vector2.one;
        Canvas canvas = UiBuild.MakeCanvas("Canvas");
        MenuScreen screen = canvas.gameObject.AddComponent<MenuScreen>();
        screen.database = db;

        // --- Arka plan: manzara görseli (ekranı kaplar, yavaşça kayar) + düşen kazmalar ---
        RectTransform clip = UiBuild.Full(canvas.transform, "Arka Plan");
        clip.gameObject.AddComponent<RectMask2D>();
        RectTransform scenery = UiBuild.Full(clip, "Manzara");
        Image sceneImg = scenery.gameObject.AddComponent<Image>();
        sceneImg.raycastTarget = false;
        Sprite bgSprite = (db.levels != null && db.levels.Length > 0 && db.levels[0] != null) ? db.levels[0].backgroundSprite : null;
        if (bgSprite != null)
        {
            sceneImg.sprite = bgSprite;
            AspectRatioFitter fit = scenery.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = bgSprite.rect.width / bgSprite.rect.height;
        }
        else sceneImg.color = new Color(0.10f, 0.08f, 0.14f);
        UiBuild.Img(clip, "Karartma", z, o, z, z, new Color(0.05f, 0.04f, 0.10f, 0.35f));
        RectTransform fall = UiBuild.Full(clip, "Düşen Kazmalar");
        MenuBackdrop bd = canvas.gameObject.AddComponent<MenuBackdrop>();
        bd.scenery = scenery;
        bd.fallLayer = fall;
        if (db.pickaxes != null)
        {
            List<Sprite> sp = new List<Sprite>();
            foreach (PickaxeData px in db.pickaxes) if (px != null && px.sprite != null) sp.Add(px.sprite);
            bd.pickaxeSprites = sp.ToArray();
        }

        UiBuild.Txt(canvas.transform, "Başlık", "BLOCKMINE", 96, TextAnchor.MiddleCenter, UiBuild.Gold,
                    UiBuild.V(0f, 0.76f), UiBuild.V(1f, 0.90f), UiBuild.V(20f, 0f), UiBuild.V(-20f, 0f));
        UiBuild.Txt(canvas.transform, "Alt başlık", "Birleştir - Kaz - Zengin Ol", 22, TextAnchor.MiddleCenter, Color.white,
                    UiBuild.V(0f, 0.71f), UiBuild.V(1f, 0.76f), UiBuild.V(20f, 0f), UiBuild.V(-20f, 0f));

        RectTransform list = UiBuild.Rect(canvas.transform, "Düğmeler", UiBuild.V(0f, 0.10f), UiBuild.V(1f, 0.70f), z, z);
        VerticalLayoutGroup vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.spacing = 20f;
        vl.childAlignment = TextAnchor.UpperCenter;
        vl.childControlWidth = true; vl.childControlHeight = true;
        vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;

        Color btn = new Color(0.25f, 0.38f, 0.55f, 1f);
        Text lbl;
        screen.continueButton = MenuButton(list, "Oyna", "OYNA", 40, btn, out lbl); screen.continueLabel = lbl;
        screen.newGameButton = MenuButton(list, "Yeni Oyun", "YENİ OYUN", 40, btn, out lbl);
        screen.endlessButton = MenuButton(list, "Sonsuz Mod", "SONSUZ MOD", 38, btn, out lbl); screen.endlessLabel = lbl;
        screen.shopButton = MenuButton(list, "Mağaza", "MAĞAZA", 40, btn, out lbl);
        screen.achievementsButton = MenuButton(list, "Başarımlar", "BAŞARIMLAR", 36, btn, out lbl);
        screen.settingsButton = MenuButton(list, "Ayarlar", "AYARLAR", 40, btn, out lbl);
        screen.helpButton = MenuButton(list, "Nasıl Oynanır", "NASIL OYNANIR", 34, btn, out lbl);
        screen.quitButton = MenuButton(list, "Çıkış", "ÇIKIŞ", 40, btn, out lbl);

        screen.moneyText = UiBuild.Txt(canvas.transform, "Para", "Para: 0", 20, TextAnchor.MiddleCenter, Color.white,
                    UiBuild.V(0f, 0f), UiBuild.V(1f, 0.08f), UiBuild.V(20f, 0f), UiBuild.V(-20f, 0f));

        BuildSettingsPanel(canvas.transform, screen);
        BuildHelpPanel(canvas.transform, screen, db);
        BuildAchievementsPanel(canvas.transform, screen);
    }

    // Ayarlar paneli: başlangıçta kapalı, AYARLAR düğmesiyle açılır
    static void BuildSettingsPanel(Transform canvas, MenuScreen screen)
    {
        Vector2 z = Vector2.zero, o = Vector2.one;
        Color btn = new Color(0.25f, 0.38f, 0.55f, 1f);
        Image dim = UiBuild.Img(canvas, "Ayarlar Paneli", z, o, z, z, new Color(0f, 0f, 0f, 0.7f));
        dim.raycastTarget = true;
        SettingsPanel sp = dim.gameObject.AddComponent<SettingsPanel>();
        screen.settings = sp;

        RectTransform box = UiBuild.Frame(dim.transform, "Çerçeve", UiBuild.V(0.5f, 0.5f), UiBuild.V(0.5f, 0.5f),
                                          UiBuild.V(-460f, -700f), UiBuild.V(460f, 700f), new Color(0.12f, 0.10f, 0.16f, 1f));
        System.Func<float, float, RectTransform> row = (top, h) =>
            UiBuild.Rect(box, "Satır", UiBuild.V(0f, 1f), UiBuild.V(1f, 1f), UiBuild.V(40f, top - h), UiBuild.V(-40f, top));

        UiBuild.Txt(row(-20f, 90f), "Başlık", "AYARLAR", 44, TextAnchor.MiddleCenter, UiBuild.Gold, z, o, z, z);
        UiBuild.Txt(row(-130f, 56f), "Müzik Yazısı", "MÜZİK SESİ", 28, TextAnchor.MiddleLeft, Color.white, z, o, z, z);
        sp.musicSlider = UiBuild.MakeSlider(row(-190f, 70f), "Müzik", z, o, z, z);
        UiBuild.Txt(row(-280f, 56f), "Efekt Yazısı", "EFEKT SESİ", 28, TextAnchor.MiddleLeft, Color.white, z, o, z, z);
        sp.sfxSlider = UiBuild.MakeSlider(row(-340f, 70f), "Efekt", z, o, z, z);

        Text l;
        sp.muteButton = UiBuild.Btn(row(-440f, 100f), "Ses Aç Kapa", "SES: AÇIK", 32, z, o, z, z, btn, out l); sp.muteLabel = l;
        sp.hapticsButton = UiBuild.Btn(row(-560f, 100f), "Titreşim", "TİTREŞİM: AÇIK", 32, z, o, z, z, btn, out l); sp.hapticsLabel = l;
        sp.effectsButton = UiBuild.Btn(row(-680f, 100f), "Efektler", "EFEKTLER: AÇIK", 32, z, o, z, z, btn, out l); sp.effectsLabel = l;
        sp.shakeButton = UiBuild.Btn(row(-800f, 100f), "Sarsıntı", "SARSINTI: AÇIK", 32, z, o, z, z, btn, out l); sp.shakeLabel = l;
        sp.creditsButton = UiBuild.Btn(row(-920f, 100f), "Hazırlayanlar", "HAZIRLAYANLAR", 32, z, o, z, z, btn, out l);
        sp.resetButton = UiBuild.Btn(row(-1040f, 100f), "İlerlemeyi Sıfırla", "İLERLEMEYİ SIFIRLA", 30, z, o, z, z, new Color(0.60f, 0.20f, 0.18f, 1f), out l);
        sp.closeButton = UiBuild.Btn(row(-1180f, 100f), "Kapat", "KAPAT", 36, z, o, z, z, new Color(0.25f, 0.50f, 0.30f, 1f), out l);

        // Sıfırlama onayı
        Image cdim = UiBuild.Img(dim.transform, "Onay Paneli", z, o, z, z, new Color(0f, 0f, 0f, 0.6f));
        cdim.raycastTarget = true;
        sp.confirmPanel = cdim.gameObject;
        RectTransform cbox = UiBuild.Frame(cdim.transform, "Çerçeve", UiBuild.V(0.5f, 0.5f), UiBuild.V(0.5f, 0.5f),
                                           UiBuild.V(-400f, -260f), UiBuild.V(400f, 260f), new Color(0.12f, 0.10f, 0.16f, 1f));
        UiBuild.Txt(cbox, "Soru", "Para, level ve yükseltmeler silinecek. Emin misin?", 30, TextAnchor.MiddleCenter, Color.white,
                    UiBuild.V(0f, 0.4f), o, UiBuild.V(30f, 0f), UiBuild.V(-30f, -20f));
        sp.yesButton = UiBuild.Btn(cbox, "Evet", "EVET", 34, UiBuild.V(0f, 0f), UiBuild.V(0.5f, 0.38f),
                                   UiBuild.V(30f, 30f), UiBuild.V(-15f, 0f), new Color(0.60f, 0.20f, 0.18f, 1f), out l);
        sp.noButton = UiBuild.Btn(cbox, "Hayır", "HAYIR", 34, UiBuild.V(0.5f, 0f), UiBuild.V(1f, 0.38f),
                                  UiBuild.V(15f, 30f), UiBuild.V(-30f, 0f), btn, out l);
        cdim.gameObject.SetActive(false);
        BuildCreditsPanel(dim.transform, sp);
        dim.gameObject.SetActive(false);
    }

    static void BuildAchievementsPanel(Transform canvas, MenuScreen screen)
    {
        Vector2 z = Vector2.zero, o = Vector2.one;
        Color green = new Color(0.25f, 0.50f, 0.30f, 1f);
        Image dim = UiBuild.Img(canvas, "Başarımlar Paneli", z, o, z, z, new Color(0f, 0f, 0f, 0.75f));
        dim.raycastTarget = true;
        AchievementsPanel ap = dim.gameObject.AddComponent<AchievementsPanel>();
        screen.achievements = ap;
        RectTransform box = UiBuild.Frame(dim.transform, "Çerçeve", UiBuild.V(0.5f, 0.5f), UiBuild.V(0.5f, 0.5f),
                                          UiBuild.V(-460f, -800f), UiBuild.V(460f, 800f), new Color(0.12f, 0.10f, 0.16f, 1f));
        ap.headerText = UiBuild.Txt(box, "Başlık", "BAŞARIMLAR", 36, TextAnchor.MiddleCenter, UiBuild.Gold,
                                    UiBuild.V(0f, 1f), UiBuild.V(1f, 1f), UiBuild.V(20f, -100f), UiBuild.V(-20f, -20f));
        ap.statsText = UiBuild.Txt(box, "İstatistikler", "", 20, TextAnchor.UpperLeft, Color.white,
                                   UiBuild.V(0f, 1f), UiBuild.V(1f, 1f), UiBuild.V(40f, -300f), UiBuild.V(-40f, -108f));
        int n = Achievements.All.Length;
        ap.rows = new AchievementsPanel.Row[n];
        for (int i = 0; i < n; i++)
        {
            float top = -310f - i * 70f;
            RectTransform r = UiBuild.Rect(box, "Başarım " + (i + 1), UiBuild.V(0f, 1f), UiBuild.V(1f, 1f),
                                           UiBuild.V(24f, top - 64f), UiBuild.V(-24f, top));
            AchievementsPanel.Row row = new AchievementsPanel.Row();
            row.bg = UiBuild.Img(r, "Zemin", z, o, z, z, new Color(0.17f, 0.15f, 0.22f, 1f));
            row.mark = UiBuild.Txt(r, "İşaret", "--", 24, TextAnchor.MiddleCenter, Color.white,
                                   UiBuild.V(0f, 0f), UiBuild.V(0f, 1f), UiBuild.V(8f, 0f), UiBuild.V(80f, 0f));
            row.title = UiBuild.Txt(r, "Başlık", Achievements.All[i].title, 22, TextAnchor.MiddleLeft, Color.white,
                                    UiBuild.V(0f, 0.5f), UiBuild.V(1f, 1f), UiBuild.V(95f, 0f), UiBuild.V(-10f, -4f));
            row.desc = UiBuild.Txt(r, "Açıklama", Achievements.All[i].desc, 15, TextAnchor.MiddleLeft, Color.white,
                                   UiBuild.V(0f, 0f), UiBuild.V(1f, 0.5f), UiBuild.V(95f, 4f), UiBuild.V(-10f, 0f));
            ap.rows[i] = row;
        }
        Text l;
        ap.closeButton = UiBuild.Btn(box, "Kapat", "KAPAT", 36, UiBuild.V(0.5f, 0f), UiBuild.V(0.5f, 0f),
                                     UiBuild.V(-200f, 24f), UiBuild.V(200f, 124f), green, out l);
        dim.gameObject.SetActive(false);
    }

    // Hazırlayanlar ekranı: Ayarlar panelinin içinde, HAZIRLAYANLAR düğmesiyle açılır
    static void BuildCreditsPanel(Transform parent, SettingsPanel sp)
    {
        Vector2 z = Vector2.zero, o = Vector2.one;
        Image dim = UiBuild.Img(parent, "Hazırlayanlar Paneli", z, o, z, z, new Color(0f, 0f, 0f, 0.85f));
        dim.raycastTarget = true;
        CreditsPanel cp = dim.gameObject.AddComponent<CreditsPanel>();
        sp.credits = cp;
        RectTransform box = UiBuild.Frame(dim.transform, "Çerçeve", UiBuild.V(0.5f, 0.5f), UiBuild.V(0.5f, 0.5f),
                                          UiBuild.V(-460f, -700f), UiBuild.V(460f, 700f), new Color(0.08f, 0.06f, 0.12f, 1f));
        RectTransform view = UiBuild.Rect(box, "Görünüm", z, o, UiBuild.V(30f, 150f), UiBuild.V(-30f, -30f));
        view.gameObject.AddComponent<RectMask2D>();
        cp.viewport = view;
        Text t = UiBuild.Txt(view, "Akan Yazı", "", 24, TextAnchor.UpperCenter, Color.white,
                             UiBuild.V(0f, 1f), UiBuild.V(1f, 1f), UiBuild.V(0f, -100f), UiBuild.V(0f, 0f));
        t.rectTransform.pivot = new Vector2(0.5f, 1f);
        t.supportRichText = true;
        cp.content = t;
        cp.members = new[]
        {
            new CreditsPanel.Member { name = "Mehmet Atakan Özkan", number = "", role = "Kod ve koordinasyon" },
            new CreditsPanel.Member { name = "Ali Edemen",          number = "", role = "Versiyon kontrol ve test" },
            new CreditsPanel.Member { name = "Muzaffer Efe Üzmez",  number = "", role = "Görsel tasarım" },
        };
        cp.extraLines = new[]
        {
            "<size=34><color=#E6C060>MÜZİK VE SES</color></size>\nArka plan müziği:\nGame Music Loop 7 - xtremefreddy (Pixabay)\nBlok kırma sesi:\nSmall Rock Break - LordSonny (Pixabay)",
            "<size=34><color=#E6C060>YAZI TİPLERİ</color></size>\nPress Start 2P, VT323\n(Google Fonts, SIL OFL)",
            "<size=34><color=#E6C060>YAPIM</color></size>\nUnity 6",
        };
        Text l;
        cp.closeButton = UiBuild.Btn(box, "Kapat", "KAPAT", 36, UiBuild.V(0.5f, 0f), UiBuild.V(0.5f, 0f),
                                     UiBuild.V(-200f, 24f), UiBuild.V(200f, 124f), new Color(0.25f, 0.50f, 0.30f, 1f), out l);
        dim.gameObject.SetActive(false);
    }

    static Sprite HelpPx(GameDatabase db, int i)
    {
        if (db.pickaxes == null || db.pickaxes.Length == 0) return null;
        PickaxeData p = db.pickaxes[Mathf.Clamp(i, 0, db.pickaxes.Length - 1)];
        return p != null ? p.sprite : null;
    }

    static Sprite HelpBlock(GameDatabase db, string part)
    {
        if (db.blocks == null) return null;
        string key = part.ToLowerInvariant();
        foreach (BlockData b in db.blocks)   // önce tam eşleşme (Toprak), sonra içeren (Çimenli Toprak)
            if (b != null && b.sprite != null && b.displayName != null && b.displayName.ToLowerInvariant() == key) return b.sprite;
        foreach (BlockData b in db.blocks)
            if (b != null && b.sprite != null && b.displayName != null && b.displayName.ToLowerInvariant().Contains(key)) return b.sprite;
        return null;
    }

    // Yardım satırına ikon (sprite) ya da sembol yazısı ekler. x: satırın solundan merkez uzaklığı.
    static void HelpIcon(Transform row, Sprite sp, float x, float size)
    {
        if (sp == null) return;
        Vector2 a = new Vector2(0f, 0.5f);
        Image im = UiBuild.Img(row, "İkon", a, a, new Vector2(x - size / 2f, -size / 2f), new Vector2(x + size / 2f, size / 2f), Color.white);
        im.sprite = sp;
        im.preserveAspect = true;
    }

    static void HelpSymbol(Transform row, string s, float x, Color col)
    {
        Vector2 a = new Vector2(0f, 0.5f);
        UiBuild.Txt(row, "Sembol", s, 40, TextAnchor.MiddleCenter, col, a, a, new Vector2(x - 40f, -30f), new Vector2(x + 40f, 30f));
    }

    static void BuildHelpPanel(Transform canvas, MenuScreen screen, GameDatabase db)
    {
        Vector2 z = Vector2.zero, o = Vector2.one;
        Image dim = UiBuild.Img(canvas, "Nasıl Oynanır Paneli", z, o, z, z, new Color(0f, 0f, 0f, 0.7f));
        dim.raycastTarget = true;
        screen.helpPanel = dim.gameObject;
        RectTransform box = UiBuild.Frame(dim.transform, "Çerçeve", UiBuild.V(0.5f, 0.5f), UiBuild.V(0.5f, 0.5f),
                                          UiBuild.V(-460f, -700f), UiBuild.V(460f, 700f), new Color(0.12f, 0.10f, 0.16f, 1f));
        UiBuild.Txt(box, "Başlık", "NASIL OYNANIR", 40, TextAnchor.MiddleCenter, UiBuild.Gold,
                    UiBuild.V(0f, 1f), UiBuild.V(1f, 1f), UiBuild.V(20f, -100f), UiBuild.V(-20f, -20f));

        Color gold = UiBuild.Gold;
        Sprite toprak = HelpBlock(db, "toprak"), tas = HelpBlock(db, "taş"), ruby = HelpBlock(db, "ruby");
        if (tas == null) tas = HelpBlock(db, "tas");

        string[] texts =
        {
            "MAĞAZA KAZMASINI AL VE BİRLEŞTİRME TAHTASINA KOY.",
            "AYNI SEVİYE İKİ KAZMAYI ÜST ÜSTE SÜRÜKLE: BİRLEŞİP YÜKSELİR.",
            "KAZMALARI BIRAK: DÜŞÜP BLOKLARI KIRAR, PARA KAZANIRSIN.",
            "AYNI SEVİYE KAZMALARI YAN YANA KOY: GÜÇ BONUSU ALIRLAR.",
            "RUBY KIRILINCA ÇEVRESİNE ZİNCİR HASAR VERİR.",
            "KAZMALAR KIRILINCA TUR BİTER. PARAYLA MAĞAZADAN YÜKSELT, TÜM LEVEL'LARI BİTİR!",
        };

        float top = -110f, rowH = 170f, gap = 12f;
        for (int i = 0; i < texts.Length; i++)
        {
            float y = top - i * (rowH + gap);
            RectTransform row = UiBuild.Rect(box, "Adım " + (i + 1), UiBuild.V(0f, 1f), UiBuild.V(1f, 1f),
                                             UiBuild.V(24f, y - rowH), UiBuild.V(-24f, y));
            UiBuild.Img(row, "Zemin", z, o, z, z, new Color(0.19f, 0.16f, 0.25f, 1f));
            UiBuild.Txt(row, "Numara", (i + 1).ToString(), 26, TextAnchor.UpperLeft, gold,
                        UiBuild.V(0f, 1f), UiBuild.V(0f, 1f), UiBuild.V(10f, -40f), UiBuild.V(50f, -6f));
            UiBuild.Txt(row, "Yazı", texts[i], 21, TextAnchor.MiddleLeft, Color.white,
                        z, o, UiBuild.V(400f, 8f), UiBuild.V(-14f, -8f));

            switch (i)
            {
                case 0:   // kazma al
                    HelpIcon(row, HelpPx(db, 0), 200f, 120f);
                    break;
                case 1:   // iki kazma = bir üst seviye
                    HelpIcon(row, HelpPx(db, 0), 60f, 80f);
                    HelpSymbol(row, "+", 125f, gold);
                    HelpIcon(row, HelpPx(db, 0), 190f, 80f);
                    HelpSymbol(row, "=", 255f, gold);
                    HelpIcon(row, HelpPx(db, 1), 330f, 90f);
                    break;
                case 2:   // kazma > blok
                    HelpIcon(row, HelpPx(db, 2), 80f, 110f);
                    HelpSymbol(row, ">", 175f, gold);
                    HelpIcon(row, toprak, 280f, 100f);
                    break;
                case 3:   // yan yana kazmalar = bonus
                    HelpIcon(row, HelpPx(db, 2), 70f, 90f);
                    HelpIcon(row, HelpPx(db, 2), 150f, 90f);
                    HelpSymbol(row, "=", 225f, gold);
                    UiBuild.Txt(row, "Bonus", "+%25", 30, TextAnchor.MiddleCenter, gold,
                                UiBuild.V(0f, 0.5f), UiBuild.V(0f, 0.5f), UiBuild.V(255f, -30f), UiBuild.V(385f, 30f));
                    break;
                case 4:   // ruby > çevredeki bloklar
                    HelpIcon(row, ruby, 70f, 100f);
                    HelpSymbol(row, ">", 150f, gold);
                    HelpIcon(row, tas, 230f, 70f);
                    HelpIcon(row, toprak, 305f, 70f);
                    break;
                case 5:   // yükselt
                    HelpIcon(row, HelpPx(db, 6), 200f, 120f);
                    break;
            }
        }

        Text l;
        screen.helpCloseButton = UiBuild.Btn(box, "Kapat", "KAPAT", 36, UiBuild.V(0.5f, 0f), UiBuild.V(0.5f, 0f),
                                             UiBuild.V(-200f, 24f), UiBuild.V(200f, 124f), new Color(0.25f, 0.50f, 0.30f, 1f), out l);
        dim.gameObject.SetActive(false);
    }

    static Button MenuButton(Transform parent, string name, string label, int size, Color col, out Text labelText)
    {
        Button b = UiBuild.Btn(parent, name, label, size, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, col, out labelText);
        LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 560f;
        le.preferredHeight = 100f;
        return b;
    }

    static void BuildShopUi(GameDatabase db)
    {
        Canvas canvas = UiBuild.MakeCanvas("Canvas");
        ShopScreen screen = canvas.gameObject.AddComponent<ShopScreen>();
        screen.database = db;

        UiBuild.Txt(canvas.transform, "Başlık", "MAĞAZA / YÜKSELTME", 38, TextAnchor.MiddleCenter, UiBuild.Gold,
                    UiBuild.V(0f, 1f), UiBuild.V(1f, 1f), UiBuild.V(20f, -150f), UiBuild.V(-20f, -50f));
        RectTransform moneyBox = UiBuild.Frame(canvas.transform, "Para kutusu", UiBuild.V(0.5f, 1f), UiBuild.V(0.5f, 1f),
                    UiBuild.V(-260f, -250f), UiBuild.V(260f, -165f), new Color(0.30f, 0.23f, 0.06f, 1f));
        screen.moneyText = UiBuild.Txt(moneyBox, "Para", "0", 30, TextAnchor.MiddleCenter, Color.white,
                    UiBuild.V(0f, 0f), UiBuild.V(1f, 1f), Vector2.zero, Vector2.zero);

        screen.rows = new ShopScreen.Row[Upgrades.Count];
        for (int i = 0; i < Upgrades.Count; i++)
        {
            float top = 290f + i * 210f;
            RectTransform c = UiBuild.Frame(canvas.transform, "Yükseltme " + (i + 1), UiBuild.V(0f, 1f), UiBuild.V(1f, 1f),
                    UiBuild.V(40f, -(top + 190f)), UiBuild.V(-40f, -top), new Color(0.10f, 0.08f, 0.10f, 1f));
            ShopScreen.Row row = new ShopScreen.Row();
            row.nameText = UiBuild.Txt(c, "Ad", "", 24, TextAnchor.MiddleLeft, UiBuild.Gold,
                    UiBuild.V(0.04f, 0.58f), UiBuild.V(0.62f, 0.94f), Vector2.zero, Vector2.zero);
            row.levelText = UiBuild.Txt(c, "Seviye", "", 17, TextAnchor.MiddleLeft, Color.white,
                    UiBuild.V(0.04f, 0.32f), UiBuild.V(0.62f, 0.58f), Vector2.zero, Vector2.zero);
            row.effectText = UiBuild.Txt(c, "Etki", "", 17, TextAnchor.MiddleLeft, new Color(0.5f, 0.85f, 1f),
                    UiBuild.V(0.04f, 0.06f), UiBuild.V(0.62f, 0.32f), Vector2.zero, Vector2.zero);
            Text bl;
            row.buy = UiBuild.Btn(c, "Yükselt", "YÜKSELT", 20, UiBuild.V(0.66f, 0.15f), UiBuild.V(0.97f, 0.85f),
                    Vector2.zero, Vector2.zero, new Color(0.25f, 0.5f, 0.3f, 1f), out bl);
            row.buyLabel = bl;
            screen.rows[i] = row;
        }

        Text back;
        screen.backButton = UiBuild.Btn(canvas.transform, "Geri", "GERİ", 30, UiBuild.V(0.5f, 0f), UiBuild.V(0.5f, 0f),
                    UiBuild.V(-220f, 40f), UiBuild.V(220f, 150f), new Color(0.25f, 0.38f, 0.55f, 1f), out back);
    }

    // ---------------- Maden sahnesi: Grid, MergeBoard ve HUD (Canvas) gerçek nesneler olarak ----------------

    static void BuildMineObjects(GameDatabase db)
    {
        db = LoadDb() ?? db;
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm == null) return;

        // Eski kopyaları temizle (kurulum tekrar çalışınca çoğalmasın)
        foreach (string n in new[] { "Grid", "MergeBoard", "HUD" })
        {
            GameObject old = GameObject.Find(n);
            while (old != null) { Object.DestroyImmediate(old); old = GameObject.Find(n); }
        }

        GameObject gridGo = new GameObject("Grid");
        GridManager grid = gridGo.AddComponent<GridManager>();

        GameObject boardGo = new GameObject("MergeBoard");
        MergeBoard board = boardGo.AddComponent<MergeBoard>();
        if (db.boardSprite != null)
        {
            GameObject panel = new GameObject("Birleştirme Paneli");
            panel.transform.SetParent(boardGo.transform, false);
            panel.transform.position = new Vector3(MergeBoard.PanelCenter.x, MergeBoard.PanelCenter.y, 0f);
            panel.transform.localScale = Vector3.one * (db.boardSprite.rect.width / MergeBoard.PanelPixels / db.boardSprite.bounds.size.x);
            SpriteRenderer psr = panel.AddComponent<SpriteRenderer>();
            psr.sprite = db.boardSprite;
            psr.sortingOrder = -8;
        }

        gm.grid = grid;
        gm.board = board;
        gm.hud = BuildHud(db);
        gm.atmosphere = gm.hud != null ? gm.hud.GetComponentInChildren<AtmosphereOverlay>() : null;
        EditorUtility.SetDirty(gm);

        UiBuild.EnsureEventSystem();
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
    }

    static HudView BuildHud(GameDatabase db)
    {
        UiBuild.font = db.uiFont;
        Vector2 z = Vector2.zero, o = Vector2.one;
        Canvas canvas = UiBuild.MakeCanvas("HUD");
        HudView hud = canvas.gameObject.AddComponent<HudView>();
        Color gold = UiBuild.Gold;

        // Işık atmosferi: HUD'un en arkasında, derin level'larda kenarları karartır (Level 1'de görünmez)
        Image atm = UiBuild.Img(canvas.transform, "Işık Atmosferi", z, o, z, z, new Color(0.02f, 0.01f, 0.06f, 0f));
        atm.gameObject.AddComponent<AtmosphereOverlay>().image = atm;

        // Üst çubuk: 3 panel
        RectTransform bar = UiBuild.Rect(canvas.transform, "Üst Çubuk", UiBuild.V(0f, 1f), UiBuild.V(1f, 1f), UiBuild.V(14f, -160f), UiBuild.V(-14f, -10f));

        RectTransform left = UiBuild.Frame(bar, "Para Paneli", UiBuild.V(0f, 0f), UiBuild.V(0.27f, 1f), z, z, new Color(0.30f, 0.23f, 0.06f, 1f));
        UiBuild.Txt(left, "Başlık", "KAZANILAN PARA", 17, TextAnchor.MiddleCenter, gold, UiBuild.V(0f, 0.6f), UiBuild.V(1f, 1f), z, z);
        hud.moneyText = UiBuild.Txt(left, "Para", "0", 24, TextAnchor.MiddleCenter, Color.white, UiBuild.V(0f, 0f), UiBuild.V(1f, 0.6f), z, z);

        RectTransform mid = UiBuild.Frame(bar, "Level Paneli", UiBuild.V(0.275f, 0f), UiBuild.V(0.725f, 1f), z, z, new Color(0.10f, 0.08f, 0.10f, 1f));
        hud.levelNameText = UiBuild.Txt(mid, "Bölge", "", 20, TextAnchor.MiddleCenter, gold, UiBuild.V(0f, 0.70f), UiBuild.V(1f, 1f), z, z);
        hud.levelCountText = UiBuild.Txt(mid, "Level", "1 / 8", 28, TextAnchor.MiddleCenter, Color.white, UiBuild.V(0f, 0.44f), UiBuild.V(1f, 0.72f), z, z);
        Image barBg = UiBuild.Img(mid, "İlerleme Zemini", UiBuild.V(0.05f, 0.36f), UiBuild.V(0.95f, 0.44f), z, z, new Color(0.2f, 0.12f, 0.1f, 1f));
        Image fill = UiBuild.Img(barBg.transform, "İlerleme", z, o, z, z, new Color(0.95f, 0.75f, 0.25f, 1f));
        hud.progressFill = fill.rectTransform;
        int n = Mathf.Max(1, db.pickaxes.Length);
        hud.pickaxeIcons = new Image[n];
        for (int i = 0; i < n; i++)
        {
            float x0 = 0.03f + i * (0.94f / n);
            Image slot = UiBuild.Img(mid, "Kazma Slotu " + (i + 1), UiBuild.V(x0, 0.03f), UiBuild.V(x0 + 0.94f / n - 0.008f, 0.33f), z, z, new Color(0.25f, 0.2f, 0.18f, 1f));
            Image icon = UiBuild.Img(slot.transform, "Kazma", z, o, new Vector2(3f, 3f), new Vector2(-3f, -3f), Color.white);
            icon.preserveAspect = true;
            hud.pickaxeIcons[i] = icon;
        }

        RectTransform right = UiBuild.Frame(bar, "Mağaza Paneli", UiBuild.V(0.73f, 0f), UiBuild.V(1f, 1f), z, z, new Color(0.10f, 0.20f, 0.42f, 1f));
        UiBuild.Txt(right, "Başlık", "MAĞAZA KAZMASI", 15, TextAnchor.MiddleCenter, new Color(0.45f, 0.8f, 1f), UiBuild.V(0f, 0.7f), UiBuild.V(1f, 1f), z, z);
        hud.shopBlockIcon = UiBuild.Img(right, "Blok", UiBuild.V(0.08f, 0.28f), UiBuild.V(0.40f, 0.72f), z, z, Color.white);
        hud.shopBlockIcon.preserveAspect = true;
        UiBuild.Txt(right, "Artı", "+", 30, TextAnchor.MiddleCenter, Color.white, UiBuild.V(0.40f, 0.28f), UiBuild.V(0.60f, 0.72f), z, z);
        hud.shopPickaxeIcon = UiBuild.Img(right, "Kazma", UiBuild.V(0.60f, 0.28f), UiBuild.V(0.92f, 0.72f), z, z, Color.white);
        hud.shopPickaxeIcon.preserveAspect = true;
        hud.depthText = UiBuild.Txt(right, "Derinlik", "", 14, TextAnchor.MiddleCenter, Color.white, UiBuild.V(0f, 0f), UiBuild.V(1f, 0.28f), z, z);

        // Hazırlık aşaması grubu
        RectTransform prep = UiBuild.Full(canvas.transform, "Hazırlık Grubu");
        Color blue = new Color(0.25f, 0.38f, 0.55f, 1f);
        Text t;
        hud.menuButton = UiBuild.Btn(prep, "Menü", "MENÜ", 22, UiBuild.V(0f, 1f), UiBuild.V(0f, 1f), UiBuild.V(14f, -245f), UiBuild.V(234f, -175f), blue, out t);
        hud.shopButton = UiBuild.Btn(prep, "Mağaza", "MAĞAZA", 22, UiBuild.V(1f, 1f), UiBuild.V(1f, 1f), UiBuild.V(-234f, -245f), UiBuild.V(-14f, -175f), blue, out t);
        hud.hintText = UiBuild.Txt(prep, "İpucu", "Aynı seviyedeki iki kazmayı üst üste sürükle: birleşir!", 17, TextAnchor.MiddleCenter, Color.white,
                    UiBuild.V(0f, 0f), UiBuild.V(1f, 0f), UiBuild.V(20f, 170f), UiBuild.V(-20f, 230f));
        hud.buyButton = UiBuild.Btn(prep, "Kazma Al", "Kazma Al", 22, UiBuild.V(0.5f, 0f), UiBuild.V(0.5f, 0f), UiBuild.V(-435f, 40f), UiBuild.V(-15f, 150f), blue, out t);
        hud.buyLabel = t;
        hud.dropButton = UiBuild.Btn(prep, "DROP", "DROP!", 30, UiBuild.V(0.5f, 0f), UiBuild.V(0.5f, 0f), UiBuild.V(15f, 40f), UiBuild.V(435f, 150f), blue, out t);
        hud.prepareGroup = prep.gameObject;

        // Kenarda: Kazma Güç Bonusu (MENÜ ve MAĞAZA düğmelerinin arasında)
        hud.synergyText = UiBuild.Txt(canvas.transform, "Kazma Güç Bonusu", "KAZMA GÜÇ BONUSU  +%0", 17, TextAnchor.MiddleCenter, Color.white,
                    UiBuild.V(0.5f, 1f), UiBuild.V(0.5f, 1f), UiBuild.V(-290f, -245f), UiBuild.V(290f, -175f));

        // Durum / duyuru yazıları
        hud.statusText = UiBuild.Txt(canvas.transform, "Durum", "", 26, TextAnchor.MiddleCenter, Color.white,
                    UiBuild.V(0f, 0f), UiBuild.V(1f, 0f), UiBuild.V(20f, 50f), UiBuild.V(-20f, 150f));
        hud.bannerText = UiBuild.Txt(canvas.transform, "Duyuru", "", 30, TextAnchor.MiddleCenter, Color.yellow,
                    UiBuild.V(0f, 0.55f), UiBuild.V(1f, 0.7f), UiBuild.V(20f, 0f), UiBuild.V(-20f, 0f));

        // Başarım bildirimi (kısa süre görünür)
        hud.toastText = UiBuild.Txt(canvas.transform, "Başarım Bildirimi", "", 24, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f),
                    UiBuild.V(0f, 1f), UiBuild.V(1f, 1f), UiBuild.V(20f, -360f), UiBuild.V(-20f, -270f));

        // Level bitirme ekranı
        RectTransform lc = UiBuild.Full(canvas.transform, "Level Bitti");
        Image lcDim = lc.gameObject.AddComponent<Image>();
        lcDim.color = new Color(0f, 0f, 0f, 0.7f);
        RectTransform lcBox = UiBuild.Frame(lc, "Çerçeve", UiBuild.V(0.5f, 0.5f), UiBuild.V(0.5f, 0.5f),
                    UiBuild.V(-440f, -420f), UiBuild.V(440f, 420f), new Color(0.12f, 0.10f, 0.16f, 1f));
        hud.levelCompleteTitle = UiBuild.Txt(lcBox, "Başlık", "LEVEL 1 TAMAMLANDI!", 34, TextAnchor.MiddleCenter, gold,
                    UiBuild.V(0f, 1f), UiBuild.V(1f, 1f), UiBuild.V(20f, -120f), UiBuild.V(-20f, -20f));
        hud.levelCompleteInfo = UiBuild.Txt(lcBox, "Bilgi", "", 24, TextAnchor.UpperLeft, Color.white,
                    z, o, UiBuild.V(50f, 150f), UiBuild.V(-50f, -140f));
        Text lcLabel;
        hud.levelCompleteNextButton = UiBuild.Btn(lcBox, "Devam Et", "DEVAM ET", 36, UiBuild.V(0.5f, 0f), UiBuild.V(0.5f, 0f),
                    UiBuild.V(-220f, 30f), UiBuild.V(220f, 130f), new Color(0.25f, 0.50f, 0.30f, 1f), out lcLabel);
        hud.levelCompleteGroup = lc.gameObject;
        lc.gameObject.SetActive(false);

        // Oyun sonu
        RectTransform vic = UiBuild.Full(canvas.transform, "Oyun Sonu");
        Image dim = vic.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.65f);
        UiBuild.Txt(vic, "Tebrikler", "TEBRİKLER!\nTüm leveli bitirdin.", 40, TextAnchor.MiddleCenter, Color.yellow,
                    UiBuild.V(0f, 0.5f), UiBuild.V(1f, 0.72f), UiBuild.V(20f, 0f), UiBuild.V(-20f, 0f));
        hud.restartButton = UiBuild.Btn(vic, "Baştan Başla", "BAŞTAN BAŞLA", 26, UiBuild.V(0.5f, 0.5f), UiBuild.V(0.5f, 0.5f),
                    UiBuild.V(-250f, -150f), UiBuild.V(250f, -30f), blue, out t);
        hud.victoryGroup = vic.gameObject;
        vic.gameObject.SetActive(false);

        return hud;
    }

    // ---------------- Efekt prefab'ları (Assets/Prefabs/VFX) ----------------

    static void BuildVfxPrefabs(GameDatabase db)
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/VFX");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/VFX/ParticleMat.mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat, "Assets/Prefabs/VFX/ParticleMat.mat");
        }
        //                           ad            adet  hız          ömür  boyut         yerçekimi
        db.hitVfx   = MakeVfx("Vfx_Vurus",   mat, 4,   1.5f, 3.0f,  0.25f, 0.05f, 0.09f, 1.5f, 0.1f);
        db.breakVfx = MakeVfx("Vfx_Kirilma", mat, 16,  2.0f, 4.5f,  0.55f, 0.08f, 0.17f, 2.0f, 0.3f);
        db.chainVfx = MakeVfx("Vfx_Zincir",  mat, 40,  3.0f, 7.0f,  0.60f, 0.10f, 0.22f, 0.0f, 0.2f);
        db.mergeVfx = MakeVfx("Vfx_Birlesme", mat, 24, 1.5f, 4.0f,  0.50f, 0.07f, 0.15f, -0.5f, 0.2f);
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
    }

    static GameObject MakeVfx(string name, Material mat, int count, float spMin, float spMax, float life,
                              float szMin, float szMax, float gravity, float radius)
    {
        string path = "Assets/Prefabs/VFX/" + name + ".prefab";
        GameObject go = new GameObject(name);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = life;
        main.startSpeed = new ParticleSystem.MinMaxCurve(spMin, spMax);
        main.startSize = new ParticleSystem.MinMaxCurve(szMin, szMax);
        main.gravityModifier = gravity;
        main.startColor = Color.white;
        main.maxParticles = 100;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.sortingOrder = 20;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void AddVfxSamples(GameDatabase db)
    {
        GameObject root = new GameObject("VFX Örnekleri (seçip Scene'de oynat)");
        root.AddComponent<LevelPreview>().removeAtPlay = true;   // Play'de gizlenir
        GameObject[] list = { db.hitVfx, db.breakVfx, db.chainVfx, db.mergeVfx };
        Color[] cols = { new Color(0.9f, 0.9f, 0.9f), new Color(0.6f, 0.45f, 0.3f), new Color(0.9f, 0.15f, 0.2f), new Color(1f, 0.9f, 0.4f) };
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i] == null) continue;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(list[i], root.transform);
            inst.name = list[i].name;
            inst.transform.position = new Vector3(-6f, 3.5f - i * 1.6f, 0f);
            ParticleSystem.MainModule m = inst.GetComponent<ParticleSystem>().main;
            m.startColor = cols[i];
        }
    }

    // ---------------- Yardımcılar ----------------

    static string[] Suffixed(string[] aliases, params string[] suffixes)
    {
        List<string> list = new List<string>();
        foreach (string s in suffixes)
            foreach (string a in aliases)
                list.Add(a + s);
        return list.ToArray();
    }

    static void CheckInputHandling()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return;
        SerializedObject so = new SerializedObject(assets[0]);
        SerializedProperty p = so.FindProperty("activeInputHandler");
        if (p != null && p.intValue == 0)
        {
            Debug.LogWarning("BlockMine: Active Input Handling 'Input Manager (Old)' görünüyor. " +
                             "Edit > Project Settings > Player > Other Settings > Active Input Handling değerini " +
                             "'Input System Package (New)' ya da 'Both' yapıp Unity'yi yeniden başlatın.");
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    static T LoadOrCreate<T>(string path, out bool isNew) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        isNew = asset == null;
        if (isNew)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    /// <summary>Assets/Sprites altına atılan PNG'lerin Sprite olarak içe aktarıldığından emin olur.</summary>
    static void FixSpriteImporters()
    {
        foreach (string g in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (p.StartsWith(PlaceholderDir)) continue;
            TextureImporter imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) continue;
            if (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
        }
    }

    static string Norm(string s)
    {
        s = s.ToLowerInvariant();
        s = s.Replace('ı', 'i').Replace('ş', 's').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('ç', 'c');
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (char ch in s) if (char.IsLetterOrDigit(ch)) sb.Append(ch);
        return sb.ToString();
    }

    static bool Matches(string file, string key)
    {
        return file == key || file == key + "1" || file == key + "blok" || file == key + "block" || file == key + "ore" ||
               file == "blok" + key || file == "block" + key;
    }

    /// <summary>Assets/Sprites altında (Placeholders hariç) verilen isimlerden biriyle eşleşen sprite'ı bulur.</summary>
    static Sprite FindSprite(params string[] names)
    {
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { SpriteDir });
        foreach (string n in names)
        {
            string key = Norm(n);
            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (p.StartsWith(PlaceholderDir)) continue;
                string file = Norm(Path.GetFileNameWithoutExtension(p));
                if (Matches(file, key))
                {
                    Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                    if (s != null) return s;
                }
            }
        }
        return null;
    }

    // ---------------- Geçici (placeholder) görseller ----------------

    static Sprite SavePng(Texture2D tex, string path, int ppu = 64)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            imp.filterMode = FilterMode.Point;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite MakeBlockSprite(string file, Color baseCol, Color? spot)
    {
        string path = PlaceholderDir + "/" + file + ".png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        const int N = 64;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        Color[] px = new Color[N * N];
        Color border = new Color(baseCol.r * 0.7f, baseCol.g * 0.7f, baseCol.b * 0.7f, 1f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                px[y * N + x] = (x < 3 || y < 3 || x >= N - 3 || y >= N - 3) ? border : baseCol;

        int seed = 7;
        foreach (char ch in file) seed = seed * 31 + ch;
        System.Random rng = new System.Random(seed);
        Color spotCol = spot.HasValue ? spot.Value
                      : new Color(baseCol.r * 0.85f, baseCol.g * 0.85f, baseCol.b * 0.85f, 1f);
        int count = spot.HasValue ? 9 : 14;
        for (int k = 0; k < count; k++)
        {
            int size = spot.HasValue ? rng.Next(5, 9) : rng.Next(3, 6);
            int cx = rng.Next(6, N - 6 - size);
            int cy = rng.Next(6, N - 6 - size);
            for (int y = cy; y < cy + size; y++)
                for (int x = cx; x < cx + size; x++)
                    px[y * N + x] = spotCol;
        }
        tex.SetPixels(px);
        tex.Apply();
        return SavePng(tex, path);
    }

    static Sprite MakePickaxeSprite()
    {
        string path = PlaceholderDir + "/Pickaxe.png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        const int N = 64;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        Color[] px = new Color[N * N];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0f, 0f, 0f, 0f);
        tex.SetPixels(px);

        Color handle = new Color(0.85f, 0.68f, 0.45f, 1f);
        Color head = Color.white;
        // sap
        for (float t = 0f; t <= 1f; t += 0.01f)
            Brush(tex, Mathf.Lerp(20f, 36f, t), Mathf.Lerp(6f, 46f, t), 2.5f, handle);
        // kafa
        for (float t = 0f; t <= 1f; t += 0.01f)
            Brush(tex, Mathf.Lerp(12f, 56f, t), Mathf.Lerp(40f, 52f, t) + Mathf.Sin(t * Mathf.PI) * 6f, 3.5f, head);
        tex.Apply();
        return SavePng(tex, path);
    }

    static void Brush(Texture2D tex, float cx, float cy, float r, Color c)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r)), x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + r));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r)), y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + r));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) tex.SetPixel(x, y, c);
    }
}
