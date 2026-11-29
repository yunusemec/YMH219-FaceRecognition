using OpenCvSharp;

namespace FaceRecognition.Servisler;

/// <summary>
/// Eğitim örneklerinin tutulduğu klasörü yöneten servis.
/// Her etiket için <c>dataset/&lt;etiket&gt;/*.png</c> yapısı kullanılır.
/// Gizlilik nedeniyle bu klasör depoya (git) alınmaz.
/// </summary>
public class VeriKumesi
{
    /// <summary>Veri kümesi klasörünün tam yolu.</summary>
    public string Klasor { get; }

    /// <summary>Varsayılan konumda bir veri kümesi oluşturur.</summary>
    public VeriKumesi()
        : this(Path.Combine(AppContext.BaseDirectory, "dataset"))
    {
    }

    /// <summary>Belirtilen klasörde bir veri kümesi oluşturur.</summary>
    public VeriKumesi(string klasor)
    {
        if (string.IsNullOrWhiteSpace(klasor))
        {
            throw new ArgumentException("Klasör yolu boş olamaz.", nameof(klasor));
        }

        Klasor = klasor;
        Directory.CreateDirectory(Klasor);
    }

    /// <summary>Veri kümesindeki etiketleri (alt klasör adlarını) alfabetik döndürür.</summary>
    public IReadOnlyList<string> Etiketler()
    {
        if (!Directory.Exists(Klasor))
        {
            return Array.Empty<string>();
        }

        return Directory.GetDirectories(Klasor)
            .Select(k => Path.GetFileName(k))
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .OrderBy(a => a, StringComparer.CurrentCultureIgnoreCase)
            .ToList()!;
    }

    /// <summary>Bir etikete ait örnek sayısını döndürür.</summary>
    public int OrnekSayisi(string etiket)
    {
        string klasor = EtiketKlasoru(etiket);
        return Directory.Exists(klasor) ? Directory.GetFiles(klasor, "*.png").Length : 0;
    }

    /// <summary>Veri kümesindeki toplam örnek sayısı.</summary>
    public int ToplamOrnekSayisi()
    {
        return Etiketler().Sum(OrnekSayisi);
    }

    /// <summary>Etiket adının klasör adı olarak kullanılabilir olup olmadığını denetler.</summary>
    public static bool EtiketGecerliMi(string? etiket, out string hata)
    {
        hata = string.Empty;

        if (string.IsNullOrWhiteSpace(etiket))
        {
            hata = "Etiket boş olamaz.";
            return false;
        }

        string temiz = etiket.Trim();
        if (temiz.Length < 2 || temiz.Length > 30)
        {
            hata = "Etiket 2-30 karakter arasında olmalıdır.";
            return false;
        }

        if (temiz.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            hata = "Etiket dosya adında kullanılamayan karakter içeriyor.";
            return false;
        }

        return true;
    }

    /// <summary>Verilen etiketin klasör yolunu üretir.</summary>
    public string EtiketKlasoru(string etiket)
    {
        return Path.Combine(Klasor, etiket.Trim());
    }

    /// <summary>
    /// Hazırlanmış (gri, 150x150) bir yüz örneğini etiket klasörüne kaydeder.
    /// </summary>
    /// <returns>Kaydedilen dosyanın yolu.</returns>
    public string OrnekEkle(string etiket, Mat yuz)
    {
        ArgumentNullException.ThrowIfNull(yuz);

        if (!EtiketGecerliMi(etiket, out string hata))
        {
            throw new ArgumentException(hata, nameof(etiket));
        }

        string klasor = EtiketKlasoru(etiket);
        Directory.CreateDirectory(klasor);

        string dosya = Path.Combine(klasor, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
        if (!Cv2.ImWrite(dosya, yuz))
        {
            throw new IOException($"Örnek kaydedilemedi: {dosya}");
        }

        return dosya;
    }

    /// <summary>Bir etiketi ve tüm örneklerini siler.</summary>
    public void EtiketiSil(string etiket)
    {
        string klasor = EtiketKlasoru(etiket);
        if (Directory.Exists(klasor))
        {
            Directory.Delete(klasor, recursive: true);
        }
    }

    /// <summary>
    /// Eğitim için tüm örnekleri yükler.
    /// </summary>
    /// <param name="etiketAdlari">Sayısal kimliklerin karşılık geldiği etiket adları.</param>
    /// <returns>Görüntüler ve her görüntünün sayısal etiket kimliği.</returns>
    public (List<Mat> Goruntular, List<int> Kimlikler) EgitimVerisiniYukle(out List<string> etiketAdlari)
    {
        var goruntular = new List<Mat>();
        var kimlikler = new List<int>();
        etiketAdlari = new List<string>();

        foreach (string etiket in Etiketler())
        {
            string[] dosyalar = Directory.GetFiles(EtiketKlasoru(etiket), "*.png");
            if (dosyalar.Length == 0)
            {
                continue;
            }

            int kimlik = etiketAdlari.Count;
            etiketAdlari.Add(etiket);

            foreach (string dosya in dosyalar)
            {
                Mat goruntu = Cv2.ImRead(dosya, ImreadModes.Grayscale);
                if (goruntu.Empty())
                {
                    goruntu.Dispose();
                    continue;
                }

                // Tüm örnekler aynı boyutta olmalıdır.
                if (goruntu.Width != YuzAlgilayici.StandartYuzBoyutu.Width
                    || goruntu.Height != YuzAlgilayici.StandartYuzBoyutu.Height)
                {
                    var olcekli = new Mat();
                    Cv2.Resize(goruntu, olcekli, YuzAlgilayici.StandartYuzBoyutu);
                    goruntu.Dispose();
                    goruntu = olcekli;
                }

                goruntular.Add(goruntu);
                kimlikler.Add(kimlik);
            }
        }

        return (goruntular, kimlikler);
    }
}
