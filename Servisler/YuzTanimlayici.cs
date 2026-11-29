using System.Text.Json;
using FaceRecognition.Modeller;
using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition.Servisler;

/// <summary>
/// LBPH (Local Binary Patterns Histograms) algoritmasıyla yüz tanıyan servis.
/// Model dosyası ve etiket listesi diske yazılır; gizlilik nedeniyle bu
/// dosyalar depoya alınmaz.
/// </summary>
public class YuzTanimlayici : IDisposable
{
    /// <summary>Eşik değeri: LBPH mesafesi bu değerin üstündeyse yüz "Bilinmiyor" sayılır.</summary>
    public const double VarsayilanEsik = 80.0;

    private LBPHFaceRecognizer? _tanimlayici;
    private List<string> _etiketAdlari = new();
    private bool _atildi;

    /// <summary>Model dosyasının yolu.</summary>
    public string ModelYolu { get; }

    /// <summary>Etiket adlarının saklandığı dosyanın yolu.</summary>
    public string EtiketYolu { get; }

    /// <summary>Eğitilmiş bir model yüklü mü?</summary>
    public bool ModelHazir => _tanimlayici is not null && _etiketAdlari.Count > 0;

    /// <summary>Modeldeki etiket adları.</summary>
    public IReadOnlyList<string> EtiketAdlari => _etiketAdlari;

    /// <summary>Tanıma eşiği. Mesafe bu değerin üstündeyse "Bilinmiyor" denir.</summary>
    public double Esik { get; set; } = VarsayilanEsik;

    /// <summary>Varsayılan konumda bir tanıyıcı oluşturur.</summary>
    public YuzTanimlayici()
        : this(Path.Combine(AppContext.BaseDirectory, "model.yml"))
    {
    }

    /// <summary>Belirtilen model yolunda bir tanıyıcı oluşturur.</summary>
    public YuzTanimlayici(string modelYolu)
    {
        if (string.IsNullOrWhiteSpace(modelYolu))
        {
            throw new ArgumentException("Model yolu boş olamaz.", nameof(modelYolu));
        }

        ModelYolu = modelYolu;
        EtiketYolu = Path.ChangeExtension(modelYolu, ".etiketler.json");
    }

    /// <summary>
    /// Verilen örneklerle yeni bir LBPH modeli eğitir ve diske kaydeder.
    /// </summary>
    /// <param name="goruntular">Gri tonlamalı, aynı boyutta yüz görüntüleri.</param>
    /// <param name="kimlikler">Her görüntünün sayısal etiket kimliği.</param>
    /// <param name="etiketAdlari">Kimliklerin karşılık geldiği adlar.</param>
    /// <exception cref="InvalidOperationException">Yeterli veri yoksa.</exception>
    public void Egit(IReadOnlyList<Mat> goruntular, IReadOnlyList<int> kimlikler, IReadOnlyList<string> etiketAdlari)
    {
        ArgumentNullException.ThrowIfNull(goruntular);
        ArgumentNullException.ThrowIfNull(kimlikler);
        ArgumentNullException.ThrowIfNull(etiketAdlari);

        if (goruntular.Count == 0 || goruntular.Count != kimlikler.Count)
        {
            throw new InvalidOperationException("Eğitim için geçerli örnek bulunamadı.");
        }

        if (etiketAdlari.Count < 2)
        {
            throw new InvalidOperationException(
                "Model eğitmek için en az 2 farklı etiket gerekir. "
                + "Lütfen ikinci bir kişi için de örnek ekleyin.");
        }

        _tanimlayici?.Dispose();
        _tanimlayici = LBPHFaceRecognizer.Create();
        _tanimlayici.Train(goruntular, kimlikler.ToArray());

        _etiketAdlari = etiketAdlari.ToList();

        _tanimlayici.Write(ModelYolu);
        File.WriteAllText(EtiketYolu, JsonSerializer.Serialize(_etiketAdlari));
    }

    /// <summary>
    /// Diskteki modeli ve etiket listesini yükler.
    /// </summary>
    /// <returns>Model yüklendiyse true; dosya yoksa false.</returns>
    public bool Yukle()
    {
        if (!File.Exists(ModelYolu) || !File.Exists(EtiketYolu))
        {
            return false;
        }

        try
        {
            List<string>? adlar = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(EtiketYolu));
            if (adlar is null || adlar.Count == 0)
            {
                return false;
            }

            _tanimlayici?.Dispose();
            _tanimlayici = LBPHFaceRecognizer.Create();
            _tanimlayici.Read(ModelYolu);
            _etiketAdlari = adlar;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (OpenCVException)
        {
            return false;
        }
    }

    /// <summary>
    /// Hazırlanmış bir yüz görüntüsünü tanır ve sonucu yüze işler.
    /// </summary>
    /// <param name="yuz">Gri tonlamalı, standart boyutta yüz.</param>
    /// <param name="hedef">Sonucun yazılacağı nesne.</param>
    public void Tani(Mat yuz, AlgilananYuz hedef)
    {
        ArgumentNullException.ThrowIfNull(yuz);
        ArgumentNullException.ThrowIfNull(hedef);

        if (!ModelHazir || _tanimlayici is null)
        {
            return;
        }

        _tanimlayici.Predict(yuz, out int kimlik, out double mesafe);

        // LBPH'de mesafe KÜÇÜKSE benzerlik YÜKSEKTİR.
        bool gecerli = kimlik >= 0 && kimlik < _etiketAdlari.Count && mesafe <= Esik;
        hedef.SonucuAta(gecerli ? _etiketAdlari[kimlik] : AlgilananYuz.Bilinmiyor, mesafe);
    }

    /// <summary>Modeli ve etiket dosyasını siler.</summary>
    public void ModeliSil()
    {
        _tanimlayici?.Dispose();
        _tanimlayici = null;
        _etiketAdlari.Clear();

        if (File.Exists(ModelYolu))
        {
            File.Delete(ModelYolu);
        }

        if (File.Exists(EtiketYolu))
        {
            File.Delete(EtiketYolu);
        }
    }

    public void Dispose()
    {
        if (_atildi)
        {
            return;
        }

        _atildi = true;
        _tanimlayici?.Dispose();
        _tanimlayici = null;
        GC.SuppressFinalize(this);
    }
}
