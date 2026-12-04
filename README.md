# BlockMine

2D merge & dig madencilik oyunu (Unity). **Grup 10** oyun geliştirme dersi projesi.

> Durum: Geliştirme aşamasında (Coming Soon)

## Oyun Fikri

BlockMine, oyuncunun bir maden alanındaki blokları kırmak için madencilik araçları satın aldığı, aynı seviyedeki araçları birleştirerek (merge) daha güçlü araçlar elde ettiği ve fizik motorunun bu araçları blokların üzerine düşürerek kazı işini yaptığı bir oyundur.

Amaç, kırılan bloklardan kazanılan parayla araçları geliştirmek, daha derin madenlere inmek ve kendi madencilik imparatorluğunu kurmaktır.

Oyun, Google Play'deki **Merge Miners** oyunundan esinlenmiştir. Proje bu temel yapıyı kendi tasarımımızla yeniden üretir ve üzerine özgün unsurlar ekler.

Referans: [Merge Miners – Google Play](https://play.google.com/store/apps/details?id=com.tcg.fpsdungeonminer)

## Hedeflenen Oyuncu Deneyimi

Kolay öğrenilen, kısa oturumlarda oynanabilen ve rahatlatıcı bir deneyim hedeflenir. Blokların kırılması, araçların birleşmesi ve para kazanmanın verdiği tatmin duygusuyla oyuncunun sürekli ilerleme hissi yaşaması amaçlanır. Zorlayıcı bir kaybetme mekaniği yerine "bir tık daha güçlen" döngüsü ön plandadır.

## Temel Mekanikler

- **Araç satın alma:** Kazanılan parayla temel seviye kazma araçları alınır.
- **Birleştirme (Merge):** Aynı seviyedeki iki araç birleştirilerek bir üst seviye, daha hızlı kazan araç elde edilir.
- **Fizik tabanlı kazı:** Araçlar maden alanına bırakılır, çarpışma ve yerçekimi ile blokları kırar. Blokların dayanıklılığı derinlikle artar.
- **Para ve yükseltmeler:** Kırılan bloklar para verir. Para ile araç gücü, kazı hızı ve gelir çarpanı yükseltilir.
- **Level ilerleyişi:** Bir level'daki bloklar kırıldığında bir sonraki level, kalınan derinlikten devam eder.

## Sahne ve Level Yapısı

Oyun üç sahneden oluşur: **Ana Menü**, **Maden Sahnesi** (asıl oynanış) ve **Mağaza / Yükseltme Ekranı**.

Maden sahnesi toplam **8 level**'dan oluşur. Her level, bir önceki level'ın bittiği derinlikten başlar; oyuncu tek bir madenin içinde gerçekten aşağı indiğini hisseder. Derinlik arttıkça bloklar değerli ve sert hale gelir, arka plan koyulaşır. 3. ve 6. level'lar geçiş level'ıdır ve iki bölgenin bloklarını birlikte içerir.

| Bölge | Level | Blok Türleri | Ortam |
|---|---|---|---|
| 1 – Yüzey Madeni | 1 – 3 | Toprak, taş, kömür | Açık gökyüzü, çimenli yüzey, düşük sertlik |
| 2 – Derin Maden | 3 – 6 | Demir, gümüş, altın | Koyulaşan mağara arka planı, orta sertlik |
| 3 – Kristal Derinliği | 6 – 8 | Elmas, ruby | Karanlık ortam, parlayan kristaller, en yüksek sertlik ve ödül |

## Özgün Unsurlar

- **Zincirleme Reaksiyon Blokları:** Haritada nadir bulunan özel bloklar (ör. patlayıcı veya kristal blok) kırıldığında çevresindeki blokları da kırar. Oyuncu araçlarını nereye bırakacağını stratejik olarak seçer.
- **Araç Sinerjisi Bonusu:** Yan yana duran aynı türdeki araçlar kısa süreli ek hasar bonusu kazanır. Bu, araçları rastgele değil planlı yerleştirmeyi teşvik eder.

## Krediler
- Blok kırma sesi: "Small Rock Break" - LordSonny (Pixabay). İlk 0,55 saniyesi kırpılıp kullanıldı.
- Kazma birleştirme sesi: ekip tarafından üretildi.
- Fontlar: Press Start 2P, VT323 (Google Fonts, SIL OFL).
- Arka plan müziği: "Game Music Loop 7" - xtremefreddy (Gaston A-P), Pixabay. Döngü için kısaltılıp kenar geçişi düzenlendi.

## Yapay Zekâ Kullanımı

Bu projede üretken yapay zekâ araçlarından yararlanılmıştır. Özellikle kod, metinler ve dokümantasyon için Claude (Anthropic) ile çalışılmıştır. Fikir, tasarım kararları, test ve entegrasyon ekip tarafından yapılmıştır.