using OpenCvSharp;

namespace FaceRecognition.Servisler;

/// <summary>
/// Kameradan kare okuyan servis. Okuma işi ayrı bir <see cref="Task"/> içinde
/// yapılır; her kare <see cref="KareHazir"/> olayıyla bildirilir.
/// Arayüz güncellemesi çağıran tarafın sorumluluğundadır (Invoke gerekir).
/// </summary>
public class KameraYoneticisi : IDisposable
{
    private VideoCapture? _kamera;
    private CancellationTokenSource? _iptal;
    private Task? _dongu;
    private bool _atildi;

    /// <summary>Kamera şu anda çalışıyor mu?</summary>
    public bool Calisiyor { get; private set; }

    /// <summary>Kullanılan kameranın sıra numarası.</summary>
    public int KameraIndeksi { get; private set; }

    /// <summary>Saniyede alınacak kare sayısı.</summary>
    public int SaniyedekiKare { get; set; } = 20;

    /// <summary>Yeni bir kare hazır olduğunda tetiklenir. Mat çağrı sonrası serbest bırakılır.</summary>
    public event EventHandler<Mat>? KareHazir;

    /// <summary>Okuma döngüsünde hata oluştuğunda tetiklenir.</summary>
    public event EventHandler<string>? Hata;

    /// <summary>Kamera durumu değiştiğinde tetiklenir.</summary>
    public event EventHandler? DurumDegisti;

    /// <summary>
    /// Kamerayı açar ve kare okuma döngüsünü başlatır.
    /// </summary>
    /// <param name="indeks">Kamera sıra numarası (genelde 0).</param>
    /// <exception cref="InvalidOperationException">Kamera açılamazsa.</exception>
    public void Baslat(int indeks = 0)
    {
        if (Calisiyor)
        {
            return;
        }

        _kamera = new VideoCapture(indeks);
        if (!_kamera.IsOpened())
        {
            _kamera.Dispose();
            _kamera = null;
            throw new InvalidOperationException(
                "Kamera açılamadı. Bilgisayarda kamera bulunmuyor olabilir, "
                + "başka bir uygulama kamerayı kullanıyor olabilir veya "
                + "Windows gizlilik ayarlarından kamera erişimi kapalı olabilir.");
        }

        KameraIndeksi = indeks;
        Calisiyor = true;
        _iptal = new CancellationTokenSource();
        _dongu = Task.Run(() => OkumaDongusu(_iptal.Token));

        DurumDegisti?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Kamerayı durdurur ve kaynakları serbest bırakır.</summary>
    public void Durdur()
    {
        if (!Calisiyor)
        {
            return;
        }

        Calisiyor = false;
        _iptal?.Cancel();

        try
        {
            _dongu?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // Döngü iptal edildi.
        }

        _dongu = null;
        _iptal?.Dispose();
        _iptal = null;

        _kamera?.Release();
        _kamera?.Dispose();
        _kamera = null;

        DurumDegisti?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Kameradan sürekli kare okuyan arka plan döngüsü.</summary>
    private void OkumaDongusu(CancellationToken iptal)
    {
        int beklemeMs = Math.Max(1, 1000 / Math.Max(1, SaniyedekiKare));

        try
        {
            while (!iptal.IsCancellationRequested && _kamera is not null)
            {
                using var kare = new Mat();
                if (!_kamera.Read(kare) || kare.Empty())
                {
                    // Geçici bir okuma hatası olabilir; kısa bekleyip devam et.
                    Thread.Sleep(beklemeMs);
                    continue;
                }

                KareHazir?.Invoke(this, kare);
                Thread.Sleep(beklemeMs);
            }
        }
        catch (OperationCanceledException)
        {
            // Beklenen durum.
        }
        catch (ObjectDisposedException)
        {
            // Kamera kapatıldı.
        }
        catch (Exception hata)
        {
            Hata?.Invoke(this, $"Kamera okuma hatası: {hata.Message}");
        }
    }

    public void Dispose()
    {
        if (_atildi)
        {
            return;
        }

        _atildi = true;
        Durdur();
        GC.SuppressFinalize(this);
    }
}
