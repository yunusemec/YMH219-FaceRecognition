using FaceRecognition.Modeller;
using OpenCvSharp;

namespace FaceRecognition.Servisler;

/// <summary>
/// Haar cascade sınıflandırıcısı ile görüntüdeki yüzleri bulan servis.
/// Tanıma yapmaz; yalnızca yüzlerin yerini tespit eder.
/// </summary>
public class YuzAlgilayici : IDisposable
{
    /// <summary>Cascade dosyasının proje içindeki göreli yolu.</summary>
    public const string CascadeDosyaAdi = "haarcascade_frontalface_default.xml";

    /// <summary>Eğitim ve tanımada kullanılan standart yüz boyutu.</summary>
    public static readonly OpenCvSharp.Size StandartYuzBoyutu = new(150, 150);

    private readonly CascadeClassifier _siniflandirici;

    // CascadeClassifier iş parçacığı güvenli değildir; kamera döngüsü ve
    // arayüz aynı anda algılama yapabileceği için erişim kilitlenir.
    private readonly object _kilit = new();
    private bool _atildi;

    /// <summary>Kullanılan cascade dosyasının tam yolu.</summary>
    public string CascadeYolu { get; }

    /// <summary>
    /// Cascade dosyasını yükler.
    /// </summary>
    /// <exception cref="FileNotFoundException">Cascade dosyası bulunamazsa.</exception>
    /// <exception cref="InvalidOperationException">Dosya okunamaz/bozuksa.</exception>
    public YuzAlgilayici(string? cascadeYolu = null)
    {
        CascadeYolu = cascadeYolu ?? VarsayilanCascadeYolu();

        if (!File.Exists(CascadeYolu))
        {
            throw new FileNotFoundException(
                $"Yüz algılama için gereken '{CascadeDosyaAdi}' dosyası bulunamadı.",
                CascadeYolu);
        }

        _siniflandirici = new CascadeClassifier(CascadeYolu);
        if (_siniflandirici.Empty())
        {
            throw new InvalidOperationException(
                $"'{CascadeDosyaAdi}' dosyası okunamadı veya bozuk. Dosyayı yeniden indirin.");
        }
    }

    /// <summary>Uygulama klasöründeki varsayılan cascade yolunu üretir.</summary>
    public static string VarsayilanCascadeYolu()
    {
        return Path.Combine(AppContext.BaseDirectory, "varliklar", CascadeDosyaAdi);
    }

    /// <summary>
    /// Verilen görüntüdeki yüzleri bulur.
    /// </summary>
    /// <param name="goruntu">Renkli veya gri görüntü.</param>
    /// <returns>Bulunan yüzlerin listesi (boş olabilir).</returns>
    public IReadOnlyList<AlgilananYuz> Algila(Mat goruntu)
    {
        ArgumentNullException.ThrowIfNull(goruntu);

        if (goruntu.Empty())
        {
            return Array.Empty<AlgilananYuz>();
        }

        using Mat gri = GriyeCevir(goruntu);

        // Histogram eşitleme, farklı ışık koşullarında algılamayı iyileştirir.
        Cv2.EqualizeHist(gri, gri);

        Rect[] alanlar;
        lock (_kilit)
        {
            alanlar = _siniflandirici.DetectMultiScale(
                gri,
                scaleFactor: 1.1,
                minNeighbors: 5,
                flags: HaarDetectionTypes.ScaleImage,
                minSize: new OpenCvSharp.Size(60, 60));
        }

        return CakisanlariBirlestir(alanlar).Select(a => new AlgilananYuz(a)).ToList();
    }

    /// <summary>
    /// Haar cascade aynı yüzü farklı ölçeklerde birden çok kez bulabilir.
    /// Büyük ölçüde çakışan dikdörtgenlerden yalnızca en büyüğü tutulur.
    /// </summary>
    /// <param name="alanlar">Ham algılama sonuçları.</param>
    /// <param name="esikOran">Çakışma oranı bu değerin üstündeyse aynı yüz sayılır.</param>
    private static List<Rect> CakisanlariBirlestir(IEnumerable<Rect> alanlar, double esikOran = 0.45)
    {
        var sonuc = new List<Rect>();

        // Büyükten küçüğe bakılır; büyük kutu korunur.
        foreach (Rect aday in alanlar.OrderByDescending(a => a.Width * a.Height))
        {
            bool ayniYuz = sonuc.Any(tutulan => CakismaOrani(tutulan, aday) > esikOran);
            if (!ayniYuz)
            {
                sonuc.Add(aday);
            }
        }

        return sonuc;
    }

    /// <summary>İki dikdörtgenin kesişim / birleşim (IoU) oranını hesaplar.</summary>
    private static double CakismaOrani(Rect birinci, Rect ikinci)
    {
        Rect kesisim = birinci.Intersect(ikinci);
        if (kesisim.Width <= 0 || kesisim.Height <= 0)
        {
            return 0;
        }

        double kesisimAlani = (double)kesisim.Width * kesisim.Height;
        double birlesimAlani = ((double)birinci.Width * birinci.Height)
            + ((double)ikinci.Width * ikinci.Height)
            - kesisimAlani;

        return birlesimAlani <= 0 ? 0 : kesisimAlani / birlesimAlani;
    }

    /// <summary>
    /// Yüz bölgesini kırpar, griye çevirir ve standart boyuta getirir.
    /// LBPH tüm örneklerin aynı boyutta olmasını ister.
    /// </summary>
    public static Mat YuzuHazirla(Mat goruntu, Rect alan)
    {
        ArgumentNullException.ThrowIfNull(goruntu);

        // Alanın görüntü sınırları dışına taşmamasını garanti et.
        Rect guvenli = alan.Intersect(new Rect(0, 0, goruntu.Width, goruntu.Height));
        if (guvenli.Width <= 0 || guvenli.Height <= 0)
        {
            throw new ArgumentException("Yüz alanı görüntünün dışında kalıyor.", nameof(alan));
        }

        using Mat kirpilmis = new(goruntu, guvenli);
        using Mat gri = GriyeCevir(kirpilmis);

        var hedef = new Mat();
        Cv2.Resize(gri, hedef, StandartYuzBoyutu);
        Cv2.EqualizeHist(hedef, hedef);
        return hedef;
    }

    /// <summary>Görüntü renkliyse gri tonlamaya çevirir.</summary>
    private static Mat GriyeCevir(Mat goruntu)
    {
        if (goruntu.Channels() == 1)
        {
            return goruntu.Clone();
        }

        var gri = new Mat();
        Cv2.CvtColor(goruntu, gri, ColorConversionCodes.BGR2GRAY);
        return gri;
    }

    public void Dispose()
    {
        if (_atildi)
        {
            return;
        }

        _atildi = true;
        _siniflandirici.Dispose();
        GC.SuppressFinalize(this);
    }
}
