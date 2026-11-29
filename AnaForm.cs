using FaceRecognition.Modeller;
using FaceRecognition.Servisler;
using OpenCvSharp;
using OpenCvSharp.Extensions;

namespace FaceRecognition;

/// <summary>
/// Uygulamanın ana penceresi. Görüntü işleme servislerdedir; bu form
/// yalnızca arayüzü yönetir ve kameradan gelen kareleri güvenli biçimde gösterir.
/// </summary>
public partial class AnaForm : Form
{
    private readonly KameraYoneticisi _kamera = new();
    private readonly YuzTanimlayici _tanimlayici = new();
    private readonly VeriKumesi _veriKumesi = new();
    private YuzAlgilayici? _algilayici;

    /// <summary>Kameradan gelen en son kare (örnek eklemek için saklanır).</summary>
    private Mat? _sonKare;

    /// <summary>Son karede bulunan yüzler; örnek eklerken yeniden algılama yapılmaz.</summary>
    private IReadOnlyList<AlgilananYuz> _sonYuzler = Array.Empty<AlgilananYuz>();

    private readonly object _kareKilidi = new();

    // Onay kutularının değerleri arka plan iş parçacığından okunduğu için
    // doğrudan denetime erişmek yerine burada önbelleklenir.
    private bool _gizlilikAcik = true;
    private bool _tanimaAcik = true;

    public AnaForm()
    {
        InitializeComponent();
        OlaylariBagla();
        AlgilayiciyiHazirla();
        ModeliYuklemeyiDene();
        VeriKumesiniYansit();
        DurumuYansit();
    }

    private void OlaylariBagla()
    {
        btnKameraBaslat.Click += BtnKameraBaslat_Click;
        btnKameraDurdur.Click += BtnKameraDurdur_Click;
        btnGoruntuSec.Click += BtnGoruntuSec_Click;
        btnKameradanOrnek.Click += BtnKameradanOrnek_Click;
        btnDosyadanOrnek.Click += BtnDosyadanOrnek_Click;
        btnModeliEgit.Click += BtnModeliEgit_Click;
        btnModeliYukle.Click += BtnModeliYukle_Click;
        btnEtiketiSil.Click += BtnEtiketiSil_Click;
        numEsik.ValueChanged += (_, _) => _tanimlayici.Esik = (double)numEsik.Value;

        chkGizlilik.CheckedChanged += (_, _) => Volatile.Write(ref _gizlilikAcik, chkGizlilik.Checked);
        chkTanimaAcik.CheckedChanged += (_, _) => Volatile.Write(ref _tanimaAcik, chkTanimaAcik.Checked);
        Volatile.Write(ref _gizlilikAcik, chkGizlilik.Checked);
        Volatile.Write(ref _tanimaAcik, chkTanimaAcik.Checked);

        _kamera.KareHazir += Kamera_KareHazir;
        _kamera.Hata += (_, mesaj) => GuvenliCalistir(() => DurumYaz(mesaj));
        _kamera.DurumDegisti += (_, _) => GuvenliCalistir(DurumuYansit);

        FormClosing += AnaForm_FormClosing;
    }

    /// <summary>Haar cascade dosyasını yükler; yoksa kullanıcıyı bilgilendirir.</summary>
    private void AlgilayiciyiHazirla()
    {
        try
        {
            _algilayici = new YuzAlgilayici();
            DurumYaz($"Yüz algılayıcı hazır: {Path.GetFileName(_algilayici.CascadeYolu)}");
        }
        catch (FileNotFoundException hata)
        {
            _algilayici = null;
            btnKameraBaslat.Enabled = false;
            btnGoruntuSec.Enabled = false;
            HataGoster(
                $"Yüz algılama dosyası bulunamadı:\n{hata.FileName}\n\n"
                + "Projedeki 'varliklar' klasöründe haarcascade_frontalface_default.xml "
                + "dosyasının bulunduğundan emin olun.",
                hata);
        }
        catch (InvalidOperationException hata)
        {
            _algilayici = null;
            btnKameraBaslat.Enabled = false;
            btnGoruntuSec.Enabled = false;
            HataGoster("Yüz algılama dosyası okunamadı.", hata);
        }
    }

    /// <summary>Varsa kayıtlı modeli sessizce yükler.</summary>
    private void ModeliYuklemeyiDene()
    {
        _tanimlayici.Esik = (double)numEsik.Value;

        if (_tanimlayici.Yukle())
        {
            DurumYaz($"Kayıtlı model yüklendi ({_tanimlayici.EtiketAdlari.Count} etiket).");
        }
    }

    // ----------------------- Kamera -----------------------

    private void BtnKameraBaslat_Click(object? sender, EventArgs e)
    {
        try
        {
            _kamera.Baslat();
            DurumYaz("Kamera açıldı.");
        }
        catch (InvalidOperationException hata)
        {
            HataGoster(hata.Message, hata);
        }
        catch (Exception hata)
        {
            HataGoster("Kamera başlatılırken beklenmeyen bir hata oluştu.", hata);
        }
    }

    private void BtnKameraDurdur_Click(object? sender, EventArgs e)
    {
        _kamera.Durdur();
        DurumYaz("Kamera durduruldu.");
    }

    /// <summary>
    /// Kameradan yeni kare geldiğinde çalışır. Bu metot ARKA PLAN iş parçacığındadır;
    /// görüntü işleme burada yapılır, arayüz güncellemesi Invoke ile yapılır.
    /// </summary>
    private void Kamera_KareHazir(object? sender, Mat kare)
    {
        if (_algilayici is null)
        {
            return;
        }

        try
        {
            using Mat kopya = kare.Clone();
            IReadOnlyList<AlgilananYuz> yuzler = YuzleriIsle(kopya);

            // Örnek ekleme için son kareyi ve bulunan yüzleri sakla.
            lock (_kareKilidi)
            {
                _sonKare?.Dispose();
                _sonKare = kare.Clone();
                _sonYuzler = yuzler;
            }

            if (GizlilikAcikMi())
            {
                GoruntuCizici.YuzleriBulaniklastir(kopya, yuzler);
            }

            GoruntuCizici.YuzleriCiz(kopya, yuzler);
            GoruntuyuGoster(kopya, yuzler.Count);
        }
        catch (OpenCVException hata)
        {
            GuvenliCalistir(() => DurumYaz($"Görüntü işleme hatası: {hata.Message}"));
        }
    }

    /// <summary>Gizlilik modunun açık olup olmadığını döndürür (iş parçacığı güvenli).</summary>
    private bool GizlilikAcikMi() => Volatile.Read(ref _gizlilikAcik);

    /// <summary>Görüntüdeki yüzleri bulur ve istenirse tanır.</summary>
    private IReadOnlyList<AlgilananYuz> YuzleriIsle(Mat goruntu)
    {
        if (_algilayici is null)
        {
            return Array.Empty<AlgilananYuz>();
        }

        IReadOnlyList<AlgilananYuz> yuzler = _algilayici.Algila(goruntu);

        bool tanimaYapilsin = Volatile.Read(ref _tanimaAcik) && _tanimlayici.ModelHazir;
        if (!tanimaYapilsin)
        {
            return yuzler;
        }

        foreach (AlgilananYuz yuz in yuzler)
        {
            using Mat hazir = YuzAlgilayici.YuzuHazirla(goruntu, yuz.Alan);
            _tanimlayici.Tani(hazir, yuz);
        }

        return yuzler;
    }

    /// <summary>
    /// OpenCV görüntüsünü Bitmap'e çevirip PictureBox'a koyar.
    /// Arayüz iş parçacığına Invoke ile geçilir; eski Bitmap serbest bırakılır.
    /// </summary>
    private void GoruntuyuGoster(Mat goruntu, int yuzSayisi)
    {
        Bitmap resim = BitmapConverter.ToBitmap(goruntu);

        GuvenliCalistir(() =>
        {
            Image? eski = resimKutusu.Image;
            resimKutusu.Image = resim;
            eski?.Dispose();
            yuzEtiketi.Text = $"Yüz: {yuzSayisi}";
        });
    }

    // ----------------------- Dosyadan görüntü -----------------------

    private void BtnGoruntuSec_Click(object? sender, EventArgs e)
    {
        string? dosya = GoruntuDosyasiSec("Algılanacak görüntüyü seçin");
        if (dosya is null)
        {
            return;
        }

        _kamera.Durdur();

        try
        {
            using Mat goruntu = Cv2.ImRead(dosya, ImreadModes.Color);
            if (goruntu.Empty())
            {
                Uyar("Seçilen dosya bir görüntü olarak okunamadı.");
                return;
            }

            IReadOnlyList<AlgilananYuz> yuzler = YuzleriIsle(goruntu);

            lock (_kareKilidi)
            {
                _sonKare?.Dispose();
                _sonKare = goruntu.Clone();
                _sonYuzler = yuzler;
            }

            using Mat cizili = goruntu.Clone();
            if (GizlilikAcikMi())
            {
                GoruntuCizici.YuzleriBulaniklastir(cizili, yuzler);
            }

            GoruntuCizici.YuzleriCiz(cizili, yuzler);
            GoruntuCizici.BilgiYaz(cizili, $"{Path.GetFileName(dosya)} - {yuzler.Count} yuz");
            GoruntuyuGoster(cizili, yuzler.Count);

            DurumYaz(yuzler.Count == 0
                ? "Görüntüde yüz bulunamadı."
                : $"Görüntüde {yuzler.Count} yüz bulundu: {string.Join(", ", yuzler.Select(y => y.CizimMetni))}");
        }
        catch (OpenCVException hata)
        {
            HataGoster("Görüntü işlenirken hata oluştu.", hata);
        }
    }

    /// <summary>Görüntü dosyası seçtirir.</summary>
    private string? GoruntuDosyasiSec(string baslik)
    {
        using var pencere = new OpenFileDialog
        {
            Title = baslik,
            Filter = "Görüntü dosyaları (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|Tüm dosyalar (*.*)|*.*",
            CheckFileExists = true
        };

        return pencere.ShowDialog(this) == DialogResult.OK ? pencere.FileName : null;
    }

    // ----------------------- Eğitim -----------------------

    private void BtnKameradanOrnek_Click(object? sender, EventArgs e)
    {
        Mat? kare;
        IReadOnlyList<AlgilananYuz> yuzler;

        lock (_kareKilidi)
        {
            kare = _sonKare?.Clone();
            yuzler = _sonYuzler;
        }

        if (kare is null)
        {
            Uyar("Önce kamerayı başlatın veya bir görüntü seçin.");
            return;
        }

        using (kare)
        {
            // Canlı görüntüde zaten bulunmuş yüzler kullanılır; yeniden algılanmaz.
            OrnekEkle(kare, yuzler);
        }
    }

    private void BtnDosyadanOrnek_Click(object? sender, EventArgs e)
    {
        string? dosya = GoruntuDosyasiSec("Örnek olarak eklenecek görüntüyü seçin");
        if (dosya is null)
        {
            return;
        }

        using Mat goruntu = Cv2.ImRead(dosya, ImreadModes.Color);
        if (goruntu.Empty())
        {
            Uyar("Seçilen dosya bir görüntü olarak okunamadı.");
            return;
        }

        OrnekEkle(goruntu);
    }

    /// <summary>
    /// Verilen görüntüdeki yüzü etiketin veri kümesine ekler.
    /// </summary>
    /// <param name="goruntu">Kaynak görüntü.</param>
    /// <param name="hazirYuzler">
    /// Daha önce bulunmuş yüzler. Verilmezse görüntüde yeniden algılama yapılır.
    /// </param>
    private void OrnekEkle(Mat goruntu, IReadOnlyList<AlgilananYuz>? hazirYuzler = null)
    {
        string etiket = txtEtiket.Text.Trim();
        if (!VeriKumesi.EtiketGecerliMi(etiket, out string hataMetni))
        {
            Uyar(hataMetni);
            txtEtiket.Focus();
            return;
        }

        if (_algilayici is null)
        {
            Uyar("Yüz algılayıcı hazır değil.");
            return;
        }

        try
        {
            IReadOnlyList<AlgilananYuz> yuzler = hazirYuzler is { Count: > 0 }
                ? hazirYuzler
                : _algilayici.Algila(goruntu);

            if (yuzler.Count == 0)
            {
                Uyar("Görüntüde yüz bulunamadı. Kameraya düz bakın ve ışığı artırın.");
                return;
            }

            // Birden fazla yüz varsa en büyüğü (kameraya en yakın olan) alınır.
            AlgilananYuz secilen = yuzler.OrderByDescending(y => y.Alan.Width * y.Alan.Height).First();

            using Mat hazir = YuzAlgilayici.YuzuHazirla(goruntu, secilen.Alan);
            string yol = _veriKumesi.OrnekEkle(etiket, hazir);

            VeriKumesiniYansit();
            DurumYaz($"Örnek eklendi: {Path.GetFileName(yol)} ({etiket} için {_veriKumesi.OrnekSayisi(etiket)} örnek)");
        }
        catch (IOException hata)
        {
            HataGoster("Örnek dosyaya yazılamadı.", hata);
        }
        catch (ArgumentException hata)
        {
            HataGoster("Örnek eklenemedi.", hata);
        }
    }

    private void BtnModeliEgit_Click(object? sender, EventArgs e)
    {
        List<Mat> goruntular = new();

        try
        {
            (goruntular, List<int> kimlikler) = _veriKumesi.EgitimVerisiniYukle(out List<string> etiketAdlari);

            if (goruntular.Count == 0)
            {
                Uyar("Veri kümesi boş. Önce en az iki kişi için örnek ekleyin.");
                return;
            }

            Cursor = Cursors.WaitCursor;
            _tanimlayici.Egit(goruntular, kimlikler, etiketAdlari);

            DurumYaz($"Model eğitildi: {etiketAdlari.Count} etiket, {goruntular.Count} örnek. Kaydedildi: {Path.GetFileName(_tanimlayici.ModelYolu)}");
            // Not: Tam dosya yolu gösterilmez; yol kullanıcı adını içerdiği için
            // ekran görüntüsü paylaşıldığında kişisel bilgi sızdırabilir.
            MessageBox.Show(
                $"Model başarıyla eğitildi.\n\nEtiketler: {string.Join(", ", etiketAdlari)}\n"
                + $"Toplam örnek: {goruntular.Count}\n"
                + $"Model dosyası: {Path.GetFileName(_tanimlayici.ModelYolu)} (uygulama klasöründe)",
                "Eğitim tamamlandı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (InvalidOperationException hata)
        {
            Uyar(hata.Message);
        }
        catch (OpenCVException hata)
        {
            HataGoster("Model eğitilirken OpenCV hatası oluştu.", hata);
        }
        catch (IOException hata)
        {
            HataGoster("Model dosyası yazılamadı.", hata);
        }
        finally
        {
            foreach (Mat goruntu in goruntular)
            {
                goruntu.Dispose();
            }

            Cursor = Cursors.Default;
            DurumuYansit();
        }
    }

    private void BtnModeliYukle_Click(object? sender, EventArgs e)
    {
        if (_tanimlayici.Yukle())
        {
            DurumYaz($"Model yüklendi: {string.Join(", ", _tanimlayici.EtiketAdlari)}");
        }
        else
        {
            Uyar($"Kayıtlı model bulunamadı.\n\nBeklenen dosya: {_tanimlayici.ModelYolu}");
        }

        DurumuYansit();
    }

    private void BtnEtiketiSil_Click(object? sender, EventArgs e)
    {
        if (lstVeriKumesi.SelectedItems.Count == 0)
        {
            Uyar("Önce listeden bir etiket seçin.");
            return;
        }

        string etiket = lstVeriKumesi.SelectedItems[0].Text;
        DialogResult cevap = MessageBox.Show(
            $"'{etiket}' etiketine ait tüm örnekler silinecek. Devam edilsin mi?",
            "Etiketi Sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (cevap != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _veriKumesi.EtiketiSil(etiket);
            VeriKumesiniYansit();
            DurumYaz($"'{etiket}' silindi. Değişikliğin tanımaya yansıması için modeli yeniden eğitin.");
        }
        catch (IOException hata)
        {
            HataGoster("Etiket klasörü silinemedi.", hata);
        }
    }

    // ----------------------- Arayüz -----------------------

    /// <summary>Veri kümesi listesini tazeler.</summary>
    private void VeriKumesiniYansit()
    {
        lstVeriKumesi.BeginUpdate();
        try
        {
            lstVeriKumesi.Items.Clear();
            foreach (string etiket in _veriKumesi.Etiketler())
            {
                var satir = new ListViewItem(etiket);
                satir.SubItems.Add(_veriKumesi.OrnekSayisi(etiket).ToString());
                lstVeriKumesi.Items.Add(satir);
            }
        }
        finally
        {
            lstVeriKumesi.EndUpdate();
        }

        lblVeriKumesiBaslik.Text = $"Veri kümesi ({_veriKumesi.ToplamOrnekSayisi()} örnek):";
    }

    /// <summary>Kamera / model durumunu göstergelere yansıtır.</summary>
    private void DurumuYansit()
    {
        if (_kamera.Calisiyor)
        {
            lblDurumGostergesi.Text = "KAMERA AÇIK";
            lblDurumGostergesi.BackColor = Color.FromArgb(46, 160, 67);
            lblDurumGostergesi.ForeColor = Color.White;
        }
        else
        {
            lblDurumGostergesi.Text = "KAMERA KAPALI";
            lblDurumGostergesi.BackColor = Color.Gainsboro;
            lblDurumGostergesi.ForeColor = Color.FromArgb(70, 70, 70);
        }

        btnKameraBaslat.Enabled = !_kamera.Calisiyor && _algilayici is not null;
        btnKameraDurdur.Enabled = _kamera.Calisiyor;

        modelEtiketi.Text = _tanimlayici.ModelHazir
            ? $"Model: {string.Join(", ", _tanimlayici.EtiketAdlari)}"
            : "Model: yok";
    }

    /// <summary>Verilen işi arayüz iş parçacığında çalıştırır.</summary>
    private void GuvenliCalistir(Action islem)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke(islem);
            }
            catch (ObjectDisposedException)
            {
                // Form kapanmış olabilir.
            }

            return;
        }

        islem();
    }

    private void AnaForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _kamera.Durdur();

        lock (_kareKilidi)
        {
            _sonKare?.Dispose();
            _sonKare = null;
        }
    }

    private void DurumYaz(string metin)
    {
        durumEtiketi.Text = metin;
    }

    private void Uyar(string metin)
    {
        MessageBox.Show(metin, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void HataGoster(string mesaj, Exception hata)
    {
        DurumYaz($"Hata: {mesaj}");
        MessageBox.Show(
            $"{mesaj}\n\nTeknik ayrıntı: {hata.Message}",
            "Hata",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }
}
