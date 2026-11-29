using OpenCvSharp;

namespace FaceRecognition.Modeller;

/// <summary>
/// Görüntüde bulunan tek bir yüzü ve (varsa) tanıma sonucunu temsil eder.
/// </summary>
public class AlgilananYuz
{
    /// <summary>Yüzün görüntü üzerindeki dikdörtgeni.</summary>
    public Rect Alan { get; }

    /// <summary>Tahmin edilen etiket. Tanıma yapılmadıysa boş olur.</summary>
    public string Etiket { get; private set; } = string.Empty;

    /// <summary>
    /// LBPH mesafesi. Küçük değer "daha benzer" demektir.
    /// Tanıma yapılmadıysa -1'dir.
    /// </summary>
    public double Mesafe { get; private set; } = -1;

    /// <summary>Yüz bilinen biriyle eşleşti mi?</summary>
    public bool Taniniyor => Mesafe >= 0 && !Etiket.Equals(Bilinmiyor, StringComparison.Ordinal);

    /// <summary>Eşik değerin üstünde kalan yüzler için kullanılan etiket.</summary>
    public const string Bilinmiyor = "Bilinmiyor";

    public AlgilananYuz(Rect alan)
    {
        Alan = alan;
    }

    /// <summary>Tanıma sonucunu yüze işler.</summary>
    public void SonucuAta(string etiket, double mesafe)
    {
        Etiket = etiket;
        Mesafe = mesafe;
    }

    /// <summary>Görüntü üzerine yazılacak etiket metni.</summary>
    public string CizimMetni
    {
        get
        {
            if (Mesafe < 0)
            {
                return "Yuz";
            }

            return $"{Etiket} ({Mesafe:0})";
        }
    }

    public override string ToString()
    {
        return $"{Alan.X},{Alan.Y} {Alan.Width}x{Alan.Height} -> {CizimMetni}";
    }
}
