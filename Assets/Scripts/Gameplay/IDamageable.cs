/// <summary>
/// Hasar alabilen her şey için ortak sözleşme. Kazma, hedefin ne olduğunu bilmeden sadece "hasar ver" der;
/// blok bu arayüzü uygular. Yeni bir hedef türü (ör. dayanıklı kaya, boss) eklemek kazma kodunu değiştirmez.
/// </summary>
public interface IDamageable
{
    void TakeDamage(float amount);
}
