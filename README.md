# Fanus

Mobil, yatay ekran, gerçekçi 3D akvaryum ve balık yetiştirme oyunu. Unity ile yapılıyor.

Bu ilk sürüm bir **prototip**: küçük akvaryum, serbest kamera, 2 lepistes (Mercan ve İnci), elle yem atma, su değerleri, büyüme ve üreme. Grafikler geçici basit şekillerdir; gerçek 3D modeller geldiğinde değişecek.

Tasarım belgesi: [Fanus – Oyun Tasarım Belgesi ve Teknik Mimari](https://claude.ai/artifact/6UoTCB3zqy3EvXZQpUCePX)

## Açmak

1. [Unity Hub](https://unity.com/download) kur ve Unity 6 (6000.x LTS) sürümünü ekle. Android ve iOS modüllerini de seç.
2. Bu depoyu bilgisayarına indir (GitHub'da **Code > Download ZIP** ya da `git clone`).
3. Unity Hub'da **Add > Add project from disk** ile indirdiğin `fanus` klasörünü seç ve Unity 6 ile aç.
   İlk açılışta Unity eksik ayar dosyalarını (`ProjectSettings`, `Packages`, `.meta`) kendisi oluşturur; birkaç dakika sürebilir.
4. Açılan boş sahnede üstteki **Play** tuşuna bas. Akvaryum, balıklar ve kamera kodla kurulur.

Giriş sistemi sorulursa (Input System) **Yes** demen yeterli; kod hem eski hem yeni giriş sistemiyle çalışır.

İlk açılıştan sonra Unity'nin oluşturduğu `ProjectSettings`, `Packages` ve `.meta` dosyalarını da depoya ekle ki herkes aynı ayarlarla çalışsın.

## Oynanış (prototip)

| Hareket | Telefonda | Bilgisayarda |
| --- | --- | --- |
| Yem at | Suyun üstüne kısa dokun | Suyun üstüne tıkla |
| Kamerayı döndür | Tek parmakla sürükle | Sol tuşla sürükle |
| Kaydır | İki parmakla sürükle | Sağ tuşla sürükle |
| Yakınlaş | İki parmakla sıkıştır | Fare tekerleği |
| Ölü balığı çıkar | Balığa dokun | Balığa tıkla |

Sol panelde su değerleri ve ekipman (filtre, ısıtıcı, hava motoru, su değişimi), sağ panelde balıklar var.
**Hız** düğmesi testi hızlandırır: x60 ile 1 dakika 1 saate, x600 ile 6 saniye 1 saate denk gelir. Yavruları görmek için x600 kullanabilirsin.

Oyun kapanınca kaydedilir. Tekrar açtığında, sen yokken geçen süre (en fazla 7 gün) simüle edilir ve özeti gösterilir.

## Klasörler

```
Assets/Fanus/Scripts/Simulation   Unity'ye bağlı olmayan oyun kuralları (açlık, su, büyüme, üreme, genetik)
Assets/Fanus/Scripts/Game         Sahne, balık görünümü, kamera, giriş, arayüz, kayıt
Assets/Fanus/Tests/EditMode       Simülasyon testleri (Unity Test Runner)
Tools/SimTests                    Aynı testleri Unity olmadan çalıştırır
```

Simülasyon kuralları bilerek Unity'den ayrı tutuldu: ileride aynı C# kodu sunucuda da çalışacak ve oyun zamanının tek doğru kaynağı sunucu olacak.
Denge değerleri `GuppyRules.cs` dosyasındadır.

## Testler

Unity içinde: **Window > General > Test Runner > EditMode > Run All**.

Unity olmadan (.NET 8 gerekli):

```
dotnet test Tools/SimTests
```

GitHub'a her gönderimde bu testler otomatik çalışır.

## Sonraki adımlar

- Gerçek lepistes modeli ve animasyonu, su ve ışık shader'ları (URP)
- Bildirimleri telefona göndermek (Mobile Notifications paketi); zamanları şimdiden `NotificationPlanner` hesaplıyor
- Sunucu: hesap, kayıt ve zaman simülasyonu (Unity Gaming Services)
- Hastalık ve ilaç, yeni türler, dekorasyon
