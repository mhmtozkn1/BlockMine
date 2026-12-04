using UnityEngine;

public enum PickaxeState { Idle, Dragging, Digging, Broken, Done, Returning }

/// <summary>
/// Bir kazma. Izgarada (Idle) durur, sürüklenip birleştirilir.
/// Drop'ta kendi sütununda aşağı iner, blokları kırar. Dayanıklılığı bitince "kırılır" (tur biter)
/// ve tur sonunda tamir edilip yerine döner.
/// </summary>
public class Pickaxe : MonoBehaviour
{
    public PickaxeData data;
    public PickaxeState state = PickaxeState.Idle;
    public int slot;
    public int hitsLeft;

    public int Level { get { return data != null ? data.level : 1; } }
    public int Column { get { return slot % GridManager.Columns; } }
    public bool IsFinished { get { return state == PickaxeState.Broken || state == PickaxeState.Done; } }

    SpriteRenderer sr;
    BoxCollider2D col;
    MergeBoard board;
    GridManager grid;
    float hitTimer;
    float swing;
    float pop;
    float baseScale = 1f;

    public void Init(MergeBoard b, PickaxeData d, int slotIndex)
    {
        board = b;
        slot = slotIndex;
        sr = gameObject.AddComponent<SpriteRenderer>();
        col = gameObject.AddComponent<BoxCollider2D>();
        SetData(d);
        transform.position = board.SlotPosition(slot);
        SetSorting(10);
    }

    public void SetData(PickaxeData d)
    {
        data = d;
        hitsLeft = d.durability;
        sr.sprite = d.sprite != null ? d.sprite : SpriteUtil.White;
        sr.color = d.tint;

        Vector2 size = sr.sprite.bounds.size;
        baseScale = 0.9f / Mathf.Max(size.x, size.y);
        col.size = size;
        pop = 1f;  // birleşince küçük "pop" efekti
    }

    public void SetSorting(int order) { sr.sortingOrder = order; }

    public void BeginDig(GridManager g)
    {
        grid = g;
        state = PickaxeState.Digging;
        hitsLeft = data.durability;
        hitTimer = 0.15f;
        SetSorting(10);
    }

    public void ReturnToSlot()
    {
        state = PickaxeState.Returning;
        SetSorting(10);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        swing = Mathf.MoveTowards(swing, 0f, dt * 6f);
        pop = Mathf.MoveTowards(pop, 0f, dt * 3f);
        transform.localScale = Vector3.one * baseScale * (1f + 0.25f * pop);
        transform.rotation = Quaternion.Euler(0f, 0f, swing * 35f);

        if (state == PickaxeState.Digging) UpdateDig(dt);
        else if (state == PickaxeState.Returning) UpdateReturn(dt);
    }

    void UpdateDig(float dt)
    {
        Block top = grid.GetTopBlock(Column);
        if (top == null)
        {
            state = PickaxeState.Done;   // bu sütunda kırılacak blok kalmadı
            return;
        }

        // Kazma, bloğun hemen üstünde durur.
        float targetY = top.transform.position.y + 0.5f * GridManager.CellSize + 0.4f;
        Vector3 p = transform.position;
        if (p.y > targetY + 0.01f)
        {
            p.y = Mathf.MoveTowards(p.y, targetY, data.fallSpeed * dt);
            transform.position = p;
            return;
        }

        hitTimer -= dt;
        if (hitTimer <= 0f)
        {
            hitTimer = data.hitInterval * Upgrades.HitIntervalMult;
            float dmg = data.damage * Upgrades.DamageMult * board.SynergyMultiplier(this);
            IDamageable target = top;   // kazma hedefin türünü bilmez, sadece hasar verir
            target.TakeDamage(dmg);
            swing = 1f;
            hitsLeft--;
            if (hitsLeft <= 0)
            {
                state = PickaxeState.Broken;
                sr.color = new Color(0.4f, 0.4f, 0.4f, 1f);
            }
        }
    }

    void UpdateReturn(float dt)
    {
        Vector3 target = board.SlotPosition(slot);
        transform.position = Vector3.MoveTowards(transform.position, target, 16f * dt);
        if ((transform.position - target).sqrMagnitude < 0.0001f)
        {
            transform.position = target;
            state = PickaxeState.Idle;
            hitsLeft = data.durability;
            sr.color = data.tint;
        }
    }
}
