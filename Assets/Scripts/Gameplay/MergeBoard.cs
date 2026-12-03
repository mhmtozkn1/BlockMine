using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Üstteki 5x2'lik kazma ızgarası: kazma satın alma, sürükle-bırak ve birleştirme (merge).
/// Slot indeksi = satır * 5 + sütun. Sütun, kazmanın kazacağı blok sütunudur.
/// </summary>
public class MergeBoard : MonoBehaviour
{
    public const int Rows = 2;
    public const int SlotCount = GridManager.Columns * Rows;
    public int HighestLevel
    {
        get { int m = 0; foreach (Pickaxe p in Slots) if (p != null && p.Level > m) m = p.Level; return m; }
    }

    // Tasarımdaki panel: slotlar 198 px aralıklı, satırlar 216 px aralıklı (1 birim = 198 px)
    public const float PanelPixels = 198f;
    public static readonly float[] RowY = { 2.9f, 2.9f - 216f / 198f };
    public static readonly Vector2 PanelCenter = new Vector2(-1.25f / 198f, (2.9f + (2.9f - 216f / 198f)) / 2f + 30f / 198f);

    public readonly Pickaxe[] Slots = new Pickaxe[SlotCount];
    public bool InputEnabled = true;

    GameDatabase db;
    GridManager grid;
    Camera cam;
    Pickaxe dragged;
    Vector3 dragOffset;

    public void Init(GameDatabase database, GridManager g, Camera c)
    {
        db = database;
        grid = g;
        cam = c;

        bool hasPanel = transform.Find("Birleştirme Paneli") != null;   // sahnede hazırsa yenisini kurma
        if (hasPanel) { }
        else if (db.boardSprite != null)
        {
            GameObject panel = new GameObject("Birleştirme Paneli");
            panel.transform.SetParent(transform, false);
            panel.transform.position = new Vector3(PanelCenter.x, PanelCenter.y, 0f);
            panel.transform.localScale = Vector3.one * (db.boardSprite.rect.width / PanelPixels / db.boardSprite.bounds.size.x);
            SpriteRenderer psr = panel.AddComponent<SpriteRenderer>();
            psr.sprite = db.boardSprite;
            psr.sortingOrder = -8;
        }
        else
        {
            for (int i = 0; i < SlotCount; i++)
            {
                GameObject go = new GameObject("Slot " + i);
                go.transform.SetParent(transform, false);
                go.transform.position = SlotPosition(i);
                go.transform.localScale = Vector3.one * 0.95f;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteUtil.White;
                sr.color = new Color(1f, 1f, 1f, 0.2f);
                sr.sortingOrder = -5;
            }
        }
    }

    public Vector3 SlotPosition(int i)
    {
        int c = i % GridManager.Columns;
        int r = i / GridManager.Columns;
        return new Vector3(grid.ColumnX(c), RowY[r], 0f);
    }

    public int Count
    {
        get { int n = 0; foreach (Pickaxe p in Slots) if (p != null) n++; return n; }
    }

    public bool HasEmptySlot { get { return FirstEmptySlot() >= 0; } }

    public int FirstEmptySlot()
    {
        for (int i = 0; i < SlotCount; i++) if (Slots[i] == null) return i;
        return -1;
    }

    public Pickaxe SpawnPickaxe(int level, int slotIndex = -1)
    {
        if (slotIndex < 0) slotIndex = FirstEmptySlot();
        if (slotIndex < 0) return null;

        PickaxeData d = db.GetPickaxe(level);
        if (d == null) return null;

        GameObject go = new GameObject("Pickaxe");
        go.transform.SetParent(transform, false);
        Pickaxe p = go.AddComponent<Pickaxe>();
        p.Init(this, d, slotIndex);
        Slots[slotIndex] = p;
        return p;
    }

    /// <summary>Tahtadaki kazmaları kaydetmek için metne çevirir: slot başına seviye, 0 = boş.</summary>
    public string Serialize()
    {
        string[] parts = new string[SlotCount];
        for (int i = 0; i < SlotCount; i++) parts[i] = Slots[i] != null ? Slots[i].Level.ToString() : "0";
        return string.Join(",", parts);
    }

    /// <summary>Serialize ile kaydedilmiş kazmaları yerlerine koyar (boş metin = boş tahta).</summary>
    public void Restore(string data)
    {
        if (string.IsNullOrEmpty(data)) return;
        string[] parts = data.Split(',');
        for (int i = 0; i < SlotCount && i < parts.Length; i++)
        {
            int level;
            if (int.TryParse(parts[i], out level) && level > 0 && level <= db.pickaxes.Length) SpawnPickaxe(level, i);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (Slots[i] != null) Destroy(Slots[i].gameObject);
            Slots[i] = null;
        }
        dragged = null;
    }

    // ---------- Tur akışı ----------

    public void DropAll(GridManager g)
    {
        InputEnabled = false;
        foreach (Pickaxe p in Slots)
        {
            if (p != null && p.state == PickaxeState.Idle) p.BeginDig(g);
        }
    }

    public bool AllFinished()
    {
        bool any = false;
        foreach (Pickaxe p in Slots)
        {
            if (p == null) continue;
            any = true;
            if (!p.IsFinished) return false;
        }
        return any;
    }

    public bool AllIdle
    {
        get
        {
            foreach (Pickaxe p in Slots)
            {
                if (p != null && p.state != PickaxeState.Idle) return false;
            }
            return true;
        }
    }

    public void ReturnAll()
    {
        foreach (Pickaxe p in Slots)
        {
            if (p != null) p.ReturnToSlot();
        }
        InputEnabled = true;
    }

    /// <summary>Kamera takibi için: kazmaların en derindeki y konumu.</summary>
    public float LowestActiveY()
    {
        float y = float.MaxValue;
        foreach (Pickaxe p in Slots)
        {
            if (p == null) continue;
            if (p.state == PickaxeState.Digging || p.state == PickaxeState.Broken || p.state == PickaxeState.Done)
                y = Mathf.Min(y, p.transform.position.y);
        }
        return y;
    }

    /// <summary>Özgün mekanik (Araç Sinerjisi): yan sütundaki her aynı seviyeli kazma +%25 güç verir (en fazla 2 kat).</summary>
    public float SynergyMultiplier(Pickaxe p)
    {
        int neighbours = 0;
        foreach (Pickaxe o in Slots)
        {
            if (o == null || o == p) continue;
            // Bırakmadan önce (Idle) de sayılır: oyuncu yan yana dizince bonusu hemen görür. Kırılan/biten kazma bonus vermez.
            if (o.state != PickaxeState.Digging && o.state != PickaxeState.Idle) continue;
            if (o.Level != p.Level) continue;
            if (Mathf.Abs(o.Column - p.Column) == 1) neighbours++;
        }
        return Mathf.Min(2f, 1f + 0.25f * neighbours);
    }

    // ---------- Sürükle-bırak ----------

    void Update()
    {
        if (!InputEnabled || cam == null) return;
        Pointer ptr = Pointer.current;
        if (ptr == null) return;

        Vector2 sp = ptr.position.ReadValue();
        Vector3 wp = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, Mathf.Abs(cam.transform.position.z)));
        wp.z = 0f;

        if (dragged == null && ptr.press.wasPressedThisFrame)
        {
            Collider2D hit = Physics2D.OverlapPoint(wp);
            if (hit != null)
            {
                Pickaxe p = hit.GetComponent<Pickaxe>();
                if (p != null && p.state == PickaxeState.Idle)
                {
                    dragged = p;
                    p.state = PickaxeState.Dragging;
                    p.SetSorting(20);
                    dragOffset = p.transform.position - wp;
                }
            }
        }

        if (dragged != null)
        {
            if (ptr.press.isPressed) dragged.transform.position = wp + dragOffset;
            if (ptr.press.wasReleasedThisFrame)
            {
                Release(dragged, wp);
                dragged = null;
            }
        }
    }

    void Release(Pickaxe p, Vector3 wp)
    {
        int target = NearestSlot(wp, 0.9f);
        if (target < 0 || target == p.slot) { p.ReturnToSlot(); return; }

        Pickaxe other = Slots[target];
        if (other == null)
        {
            Slots[p.slot] = null;
            Slots[target] = p;
            p.slot = target;
            p.ReturnToSlot();
        }
        else if (other.Level == p.Level && p.Level < db.pickaxes.Length)
        {
            // MERGE: aynı seviyeli iki kazma -> bir üst seviye
            Slots[p.slot] = null;
            Destroy(p.gameObject);
            other.SetData(db.GetPickaxe(other.Level + 1));
            Vfx.Play(db.mergeVfx, other.transform.position, new Color(1f, 0.9f, 0.4f));
            Haptics.Pulse(80);
            AudioHub.Merge();
            CameraShake.Add(0.15f);
            GameStats.AddMerge();
        }
        else
        {
            // Farklı seviye: yer değiştir
            int old = p.slot;
            Slots[old] = other;
            other.slot = old;
            Slots[target] = p;
            p.slot = target;
            p.ReturnToSlot();
            other.ReturnToSlot();
        }
    }

    int NearestSlot(Vector3 wp, float maxDist)
    {
        int best = -1;
        float bestD = maxDist;
        for (int i = 0; i < SlotCount; i++)
        {
            float d = Vector2.Distance(wp, SlotPosition(i));
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }
}
