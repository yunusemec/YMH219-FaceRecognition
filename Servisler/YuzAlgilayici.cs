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

        Rect[] alanlar = _siniflandirici.DetectMultiScale(
            gri,
            scaleFactor: 1.1,
            minNeighbors: 5,
            flags: HaarDetectionTypes.ScaleImage,
            minSize: new OpenCvSharp.Size(60, 60));

        return alanlar.Select(a => new AlgilananYuz(a)).ToList();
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
