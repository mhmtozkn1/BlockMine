using UnityEngine;

/// <summary>Izgaradaki tek bir blok. Hasar alır, canı bitince kırılır.</summary>
public class Block : MonoBehaviour, IDamageable
{
    [SerializeField] BlockData data;
    [SerializeField] int col, row;

    public BlockData Data { get { return data; } }
    float MaxHealth { get { return data.maxHealth * (grid != null ? grid.HealthMult : 1f); } }
    public int Col { get { return col; } }
    public int Row { get { return row; } }

    GridManager grid;
    SpriteRenderer sr;
    float health;
    float punch;
    float baseScale = 1f;
    bool broken;

    /// <summary>Çalışma anında kodla oluşturulan blok.</summary>
    public void Init(GridManager g, BlockData d, int c, int r)
    {
        data = d;
        col = c;
        row = r;
        Adopt(g);
    }

    /// <summary>Editörde Scene'e gerçek blok yerleştirir (görsel + veri; oyun başlayınca Adopt çağrılır).</summary>
    public void EditorSetup(BlockData d, int c, int r)
    {
        data = d;
        col = c;
        row = r;
        EnsureRenderer();
        ApplySprite(d.sprite != null ? d.sprite : SpriteUtil.White);
    }

    void EnsureRenderer()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 0;
    }

    /// <summary>Oyun başlarken bloğu ızgaraya bağlar ve canını doldurur (Scene'deki hazır bloklar için de).</summary>
    public void Adopt(GridManager g)
    {
        grid = g;
        EnsureRenderer();
        health = MaxHealth;
        punch = 0f;
        broken = false;
        UpdateVisual();
    }

    void Update()
    {
        if (punch > 0f)
        {
            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 5f);
            transform.localScale = Vector3.one * baseScale * (1f - 0.12f * punch);
        }
    }

    public void TakeDamage(float amount)
    {
        if (broken) return;
        health -= amount;
        punch = 1f;
        UpdateVisual();
        if (health > 0f) Vfx.Play(grid.hitVfx, transform.position + Vector3.up * 0.35f, Data.vfxColor);
        if (health <= 0f) Break();
    }

    // Sprite ne kadar büyük olursa olsun blok GENİŞLİĞİ tam 1 birim olsun (blokların arasında boşluk kalmasın).
    // Yüksekliği daha fazlaysa (ör. çimen uçları) fazlalık yukarı taşar.
    void ApplySprite(Sprite s)
    {
        sr.sprite = s;
        Vector2 size = s.bounds.size;
        baseScale = 1f / size.x;
        transform.localScale = Vector3.one * baseScale;
    }

    // Cana göre sağlam / hafif kırık / çok kırık görseli seçer.
    void UpdateVisual()
    {
        float t = Mathf.Clamp01(health / MaxHealth);
        Sprite target = Data.sprite != null ? Data.sprite : SpriteUtil.White;
        bool hasStages = Data.lightDamageSprite != null || Data.heavyDamageSprite != null;

        if (t <= 0.33f && Data.heavyDamageSprite != null) target = Data.heavyDamageSprite;
        else if (t <= 0.66f && Data.lightDamageSprite != null) target = Data.lightDamageSprite;

        ApplySprite(target);

        // Hasar görselleri yoksa yedek olarak blok kararır.
        sr.color = hasStages ? Color.white : Color.Lerp(new Color(0.55f, 0.55f, 0.55f, 1f), Color.white, t);
    }

    void Break()
    {
        broken = true;
        SpawnDebris();
        Vfx.Play(grid.breakVfx, transform.position, Data.vfxColor);
        Haptics.Pulse(45);
        AudioHub.Break();
        if (Data.chainRadius > 0) CameraShake.Add(0.4f);
        else if (Data.reward >= 225) CameraShake.Add(0.12f);
        grid.OnBlockBroken(this);   // para + zincirleme reaksiyon burada
        Destroy(gameObject);
    }

    void SpawnDebris()
    {
        for (int i = 0; i < 6; i++)
        {
            GameObject go = new GameObject("Debris");
            go.transform.position = transform.position + (Vector3)(Random.insideUnitCircle * 0.25f);
            go.transform.localScale = Vector3.one * baseScale * 0.3f;

            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = sr.sprite;
            r.color = sr.color;
            r.sortingOrder = 5;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2f;
            rb.linearVelocity = new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(1f, 4f));
            rb.angularVelocity = Random.Range(-360f, 360f);

            Destroy(go, 0.9f);
        }
    }
}
