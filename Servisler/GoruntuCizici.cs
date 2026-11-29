using FaceRecognition.Modeller;
using OpenCvSharp;

// Bu dosyada Point/Size tipleri OpenCvSharp'tan kullanılır
// (System.Drawing ile adaş oldukları için takma ad verildi).
using Point = OpenCvSharp.Point;
using Size = OpenCvSharp.Size;

namespace FaceRecognition.Servisler;

/// <summary>
/// Algılanan yüzleri görüntü üzerine dikdörtgen ve etiketle çizen yardımcı sınıf.
/// </summary>
public static class GoruntuCizici
{
    private static readonly Scalar TaninanRenk = new(80, 200, 80);      // BGR: yeşil
    private static readonly Scalar BilinmeyenRenk = new(60, 60, 230);   // BGR: kırmızı
    private static readonly Scalar SadeceAlgiRenk = new(230, 180, 60);  // BGR: mavi

    /// <summary>Verilen yüzleri görüntü üzerine çizer (görüntü yerinde değiştirilir).</summary>
    public static void YuzleriCiz(Mat goruntu, IReadOnlyList<AlgilananYuz> yuzler)
    {
        ArgumentNullException.ThrowIfNull(goruntu);
        ArgumentNullException.ThrowIfNull(yuzler);

        foreach (AlgilananYuz yuz in yuzler)
        {
            Scalar renk = yuz.Mesafe < 0
                ? SadeceAlgiRenk
                : yuz.Taniniyor ? TaninanRenk : BilinmeyenRenk;

            Cv2.Rectangle(goruntu, yuz.Alan, renk, thickness: 2);

            // Etiketin arka planı, yazının okunabilir olması için doldurulur.
            string metin = yuz.CizimMetni;
            Size olcu = Cv2.GetTextSize(metin, HersheyFonts.HersheySimplex, 0.6, 1, out int taban);

            int etiketY = Math.Max(0, yuz.Alan.Y - olcu.Height - taban - 6);
            var arkaPlan = new Rect(yuz.Alan.X, etiketY, olcu.Width + 10, olcu.Height + taban + 8);
            Cv2.Rectangle(goruntu, arkaPlan, renk, thickness: -1);

            Cv2.PutText(
                goruntu,
                metin,
                new Point(yuz.Alan.X + 5, etiketY + olcu.Height + 3),
                HersheyFonts.HersheySimplex,
                0.6,
                new Scalar(255, 255, 255),
                thickness: 1,
                lineType: LineTypes.AntiAlias);
        }
    }

    /// <summary>Görüntünün sol üstüne bilgi satırı yazar.</summary>
    public static void BilgiYaz(Mat goruntu, string metin)
    {
        ArgumentNullException.ThrowIfNull(goruntu);

        if (string.IsNullOrWhiteSpace(metin))
        {
            return;
        }

        Cv2.PutText(
            goruntu,
            metin,
            new Point(10, 26),
            HersheyFonts.HersheySimplex,
            0.7,
            new Scalar(0, 0, 0),
            thickness: 3,
            lineType: LineTypes.AntiAlias);

        Cv2.PutText(
            goruntu,
            metin,
            new Point(10, 26),
            HersheyFonts.HersheySimplex,
            0.7,
            new Scalar(255, 255, 255),
            thickness: 1,
            lineType: LineTypes.AntiAlias);
    }
}
