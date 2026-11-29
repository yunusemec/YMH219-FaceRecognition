# YMH219 - Yüz Algılama ve Tanıma (FaceRecognition)

OpenCvSharp kullanan bir Windows Forms uygulaması:

1. **Yüz algılama** — Haar cascade ile kameradan veya dosyadan gelen görüntüde
   yüzleri bulur, dikdörtgenle işaretler (birden fazla yüz desteklenir).
2. **Yüz tanıma** — LBPH (Local Binary Patterns Histograms) algoritmasıyla
   eğitilmiş modele göre kişiyi tahmin eder, etiket ve güven (mesafe) değerini yazar.
3. **Eğitim ekranı** — etiket girip kameradan/dosyadan örnek toplar, modeli eğitir
   ve `model.yml` olarak kaydeder.

Ders: YMH219 Nesne Tabanlı Programlama — görüntü işleme kütüphanesi kullanımı,
arka plan iş parçacığı ile arayüz etkileşimi ve kaynak yönetimi.

## 🔒 Gizlilik

Bu proje kişisel biyometrik veri üretir. Bu yüzden:

- `dataset/` klasörü ve `model.yml` dosyası **`.gitignore`** içindedir, depoya **gönderilmez**.
- Yüz örnekleri **yalnızca uygulamanın çalıştığı bilgisayarda** tutulur; hiçbir
  ağ gönderimi yoktur.
- Uygulamada **"Gizlilik: yüzü bulanıklaştır"** seçeneği vardır ve **varsayılan olarak açıktır**.
  Açıkken ekranda gösterilen görüntüde yüz bölgesi mozaiklenir; dikdörtgen, etiket ve
  güven değeri görünür kalır. Eğitim verisi bundan **etkilenmez** (örnekler net kaydedilir).
- **Bu depodaki tüm ekran görüntüleri bu gizlilik modu açıkken alınmıştır.**
- Başka birinin yüzünü eklemeden önce o kişinin açık rızasını alın.

## Kullanılan teknolojiler

| Teknoloji | Sürüm / Not |
| --- | --- |
| C# | 12 |
| .NET | 8.0 (`net8.0-windows`) |
| Windows Forms | `UseWindowsForms=true` |
| **OpenCvSharp4.Windows** (NuGet) | **4.10.0.20240616** — OpenCV + Windows yerel kütüphaneleri |
| **OpenCvSharp4.Extensions** (NuGet) | **4.10.0.20240616** — `Mat` → `Bitmap` dönüşümü |
| `haarcascade_frontalface_default.xml` | OpenCV 4.10 deposundan, `varliklar/` klasöründe |
| `OpenCvSharp.Face.LBPHFaceRecognizer` | Yüz tanıma (contrib modülü, OpenCvSharp4.Windows içinde gelir) |

## Kurulum ve çalıştırma

### `dotnet` komut satırı ile

```bash
git clone https://github.com/yunusemec/YMH219-FaceRecognition.git
cd YMH219-FaceRecognition
dotnet restore
dotnet build
dotnet run
```

### Visual Studio ile

1. `FaceRecognition.csproj` dosyasını Visual Studio 2022 ile açın.
2. NuGet paketleri otomatik geri yüklenir (ilk geri yükleme ~100 MB yerel kütüphane indirir).
3. `F5` ile çalıştırın.

> Gereksinimler: Windows x64, .NET 8 SDK, kamera (canlı mod için).
> Cascade dosyası derlemede otomatik olarak `bin\...\varliklar\` altına kopyalanır.

## Kullanım: veri kümesi oluşturma ve eğitim

1. **Kamerayı Başlat**'a basın; yüzünüz mavi dikdörtgenle işaretlenir ("Yuz").
2. Sağdaki **Etiket (kişi adı)** kutusuna bir ad yazın (örn. `Yunus`).
3. **Kameradan Örnek Ekle**'ye arka arkaya basarak **en az 10 örnek** toplayın.
   Her basışta başınızı biraz çevirin, ifadenizi değiştirin.
   Örnekler `dataset/<etiket>/*.png` altına 150×150 gri görüntü olarak yazılır.
4. **İkinci bir etiket** için 2-3. adımları tekrarlayın (başka bir kişi ya da
   kendinizin belirgin biçimde farklı bir hâli — gözlüklü/şapkalı gibi).
   LBPH eğitimi **en az 2 etiket** ister.
5. **Modeli Eğit ve Kaydet**'e basın. Model `model.yml`, etiketler
   `model.etiketler.json` dosyasına yazılır.
6. Artık kamerada yüzünüz yeşil kutuyla **etiket + mesafe** değeriyle gösterilir.
   Sonraki açılışlarda model otomatik yüklenir (**Kayıtlı Modeli Yükle** ile elle de yüklenebilir).

### LBPH mesafesi ve eşik

LBPH `Predict` iki şey döndürür: tahmin edilen etiket ve bir **mesafe**.
**Mesafe küçükse benzerlik yüksektir** (0 = birebir aynı). Uygulamada
**Tanıma eşiği** varsayılan **80**'dir: mesafe eşiğin üstündeyse yüz
`Bilinmiyor` olarak kırmızı kutuyla gösterilir. Ekran görüntülerinde
34–78 arası değerler görülmektedir.

## Temel özellikler

**Asgari gereksinimler**

- **Kamera Başlat / Durdur** — `VideoCapture`, ayrı `Task` içinde okuma döngüsü,
  `PictureBox`'a `Invoke` ile güvenli güncelleme
- **Görüntü Seç (dosyadan)** — `OpenFileDialog` ile seçilen görüntüde algılama
- Yüzler dikdörtgenle işaretlenir, **birden fazla yüz desteklenir**
- Dikdörtgenin üstünde **tahmin edilen etiket + güven (LBPH mesafesi)**;
  eşik üstündekiler **"Bilinmiyor"**
- **Eğitim ekranı**: etiket gir → kameradan/dosyadan örnek ekle →
  `dataset/<etiket>/*.png` → **Modeli Eğit** → `model.yml` kaydet/yükle
- Kamera, cascade dosyası veya model yoksa **anlaşılır Türkçe hata**; uygulama çökmez

**İsteğe bağlı olarak eklenenler**

- **Gizlilik modu** (varsayılan açık): yüz bölgesini mozaikler
- **Çakışan kutuların birleştirilmesi**: Haar cascade aynı yüzü farklı
  ölçeklerde birden çok bulabiliyordu; IoU > 0.45 olanlar tek kutuya indirildi
- **Tanıma eşiğinin** arayüzden ayarlanabilmesi
- Veri kümesi listesi (etiket + örnek sayısı) ve **Seçili Etiketi Sil**
- Tanımayı geçici olarak kapatıp yalnızca algılama yapma

## Sınıf yapısı

| Sınıf | Sorumluluk |
| --- | --- |
| `Modeller.AlgilananYuz` | Bulunan bir yüzün dikdörtgeni, tahmin edilen etiketi ve LBPH mesafesi. `Taniniyor`, `CizimMetni` property'leri |
| `Servisler.YuzAlgilayici` | `CascadeClassifier` sarmalayıcısı. `Algila()` ile çoklu yüz algılama, histogram eşitleme, çakışan kutuların birleştirilmesi, `YuzuHazirla()` ile 150×150 gri örnek üretme. `IDisposable` |
| `Servisler.YuzTanimlayici` | `LBPHFaceRecognizer` sarmalayıcısı. `Egit()`, `Yukle()`, `Tani()`, `ModeliSil()`. Eşiğe göre "Bilinmiyor" kararı. `IDisposable` |
| `Servisler.VeriKumesi` | `dataset/<etiket>/*.png` yapısının yönetimi: etiket listesi, örnek ekleme/silme, eğitim verisini yükleme |
| `Servisler.KameraYoneticisi` | `VideoCapture` ile ayrı `Task` içinde kare okuma. `KareHazir`, `Hata`, `DurumDegisti` olayları. `IDisposable` |
| `Servisler.GoruntuCizici` | Dikdörtgen, etiket ve bilgi yazısı çizimi; gizlilik modunda mozaikleme |
| `AnaForm` | Yalnızca arayüz: düğmeler, veri kümesi listesi, durum göstergesi, hata mesajları |
| `Program` | Giriş noktası ve genel hata yakalayıcı |

### İş parçacığı notu

Kamera döngüsü arka planda çalışır. İki ayrıntı önemlidir:

1. **Arayüz güncellemesi** `BeginInvoke` ile arayüz iş parçacığına taşınır
   (`GuvenliCalistir`), aksi hâlde `InvalidOperationException` alınır.
2. **`CascadeClassifier` iş parçacığı güvenli değildir.** Kamera döngüsü ile
   arayüz aynı anda algılama yapınca örnek ekleme sessizce başarısız oluyordu;
   algılama çağrısı `lock` ile korundu.

## Ekran görüntüleri

> Tüm görüntüler **gizlilik modu açıkken** alınmıştır: yüz bölgesi mozaiklidir,
> dikdörtgen / etiket / mesafe değeri görünür.

**Açılış — kayıtlı model otomatik yüklendi (2 etiket, 20 örnek)**

![Ana ekran](screenshots/01-ana-ekran.png)

**Örnek toplama — mavi kutu "Yuz": henüz model yok, yalnızca algılama var**

![Örnek toplama](screenshots/02-ornek-toplama.png)

**Eğitim tamamlandı**

![Eğitim tamamlandı](screenshots/03-egitim-tamamlandi.png)

**Canlı tanıma — yeşil kutu, etiket ve LBPH mesafesi (`Yunus-Gozluklu`, mesafe 70 < eşik 80)**

![Canlı tanıma](screenshots/04-canli-tanima.png)

**Dosyadan görüntü ile algılama ve tanıma**

![Dosyadan algılama](screenshots/05-dosyadan-algilama.png)

**Eşik davranışı — mesafe 80'in üstünde kalan yüz kırmızı "Bilinmiyor" kutusuyla gösterilir**

![Bilinmiyor eşiği](screenshots/06-bilinmiyor-esigi.png)

> Bu karede iki kutu var: soldaki gerçek yüz `Yunus-Gozluklu (77)` olarak tanındı,
> sağdaki ise **düşük ışıkta oluşan bir yanlış pozitif algılamadır**. Haar cascade
> orayı yüz sandı, fakat LBPH mesafesi **159** çıktığı için eşiğin (80) çok üstünde
> kaldı ve `Bilinmiyor` olarak işaretlendi. Yani eşik mekanizması, algılama hatalarının
> yanlış bir kişiye etiketlenmesini engelliyor.

## Bilinen sınırlamalar / geliştirme notları

- **Haar cascade yalnızca cepheden bakan yüzleri** iyi bulur. Profilden,
  çok eğik veya düşük ışıkta algılama başarısız olabilir. Test sırasında arkadan
  ışık geldiğinde algılama belirgin biçimde zorlandı; karanlık ortamda ise
  yüz olmayan bölgeler **yanlış pozitif** olarak işaretlenebildi (bkz. son ekran
  görüntüsü). Bu durumda eşik devreye girip sonucu `Bilinmiyor` yapıyor.
  `minNeighbors` değerini artırmak yanlış pozitifleri azaltır.
- **LBPH basit bir yöntemdir.** Işık, açı ve mesafe değişimlerine duyarlıdır;
  az örnekle eğitildiğinde yanlış eşleşme olabilir. Modern alternatifler
  (FaceNet, ArcFace gibi gömme tabanlı yöntemler) çok daha başarılıdır.
- Test, aynı kişinin iki farklı görünümüyle (`Yunus`, `Yunus-Gozluklu`) yapılmıştır;
  bu iki sınıf birbirine çok benzediği için ayırt etme performansı, iki farklı
  kişiyle yapılacak testten daha düşüktür.
- Tanıma **her karede** çalışır; çok sayıda yüz olan yüksek çözünürlüklü
  görüntülerde kare hızı düşebilir. Gerekirse tanıma birkaç karede bir yapılabilir.
- Uygulama **canlılık (liveness) denetimi yapmaz**; kameraya tutulan bir fotoğraf
  da tanınabilir. Güvenlik amaçlı kimlik doğrulama için uygun değildir.
- Model dosyası (`model.yml`) ~2.5 MB'tır ve depoya alınmaz; klonlayan kişi
  kendi veri kümesini oluşturup modeli yeniden eğitmelidir.

## Öğrenci

**Yunus Emeç** — **235541044** — YMH219 Nesne Tabanlı Programlama
