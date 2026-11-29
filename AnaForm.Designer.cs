namespace FaceRecognition;

partial class AnaForm
{
    private System.ComponentModel.IContainer components = null!;

    // --- Üst araç çubuğu ---
    private Panel ustPanel = null!;
    private Button btnKameraBaslat = null!;
    private Button btnKameraDurdur = null!;
    private Button btnGoruntuSec = null!;
    private CheckBox chkTanimaAcik = null!;
    private CheckBox chkGizlilik = null!;
    private Label lblDurumGostergesi = null!;

    // --- Görüntü ---
    private Panel goruntuPanel = null!;
    private PictureBox resimKutusu = null!;

    // --- Sağ panel: eğitim ---
    private Panel sagPanel = null!;
    private GroupBox grpEgitim = null!;
    private Label lblEtiket = null!;
    private TextBox txtEtiket = null!;
    private Button btnKameradanOrnek = null!;
    private Button btnDosyadanOrnek = null!;
    private Button btnModeliEgit = null!;
    private Button btnModeliYukle = null!;
    private Label lblEsik = null!;
    private NumericUpDown numEsik = null!;
    private Label lblVeriKumesiBaslik = null!;
    private ListView lstVeriKumesi = null!;
    private ColumnHeader colEtiket = null!;
    private ColumnHeader colOrnek = null!;
    private Button btnEtiketiSil = null!;
    private Label lblBilgiNotu = null!;

    // --- Durum şeridi ---
    private StatusStrip durumSeridi = null!;
    private ToolStripStatusLabel durumEtiketi = null!;
    private ToolStripStatusLabel yuzEtiketi = null!;
    private ToolStripStatusLabel modelEtiketi = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();

            // OpenCV ve kamera kaynakları her durumda serbest bırakılmalıdır.
            _kamera.Dispose();
            _algilayici?.Dispose();
            _tanimlayici.Dispose();
            resimKutusu.Image?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        ustPanel = new Panel();
        btnKameraBaslat = new Button();
        btnKameraDurdur = new Button();
        btnGoruntuSec = new Button();
        chkTanimaAcik = new CheckBox();
        chkGizlilik = new CheckBox();
        lblDurumGostergesi = new Label();
        goruntuPanel = new Panel();
        resimKutusu = new PictureBox();
        sagPanel = new Panel();
        grpEgitim = new GroupBox();
        lblEtiket = new Label();
        txtEtiket = new TextBox();
        btnKameradanOrnek = new Button();
        btnDosyadanOrnek = new Button();
        btnModeliEgit = new Button();
        btnModeliYukle = new Button();
        lblEsik = new Label();
        numEsik = new NumericUpDown();
        lblVeriKumesiBaslik = new Label();
        lstVeriKumesi = new ListView();
        colEtiket = new ColumnHeader();
        colOrnek = new ColumnHeader();
        btnEtiketiSil = new Button();
        lblBilgiNotu = new Label();
        durumSeridi = new StatusStrip();
        durumEtiketi = new ToolStripStatusLabel();
        yuzEtiketi = new ToolStripStatusLabel();
        modelEtiketi = new ToolStripStatusLabel();

        ((System.ComponentModel.ISupportInitialize)resimKutusu).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numEsik).BeginInit();
        SuspendLayout();

        // ---------- Üst panel ----------
        ustPanel.Dock = DockStyle.Top;
        ustPanel.Height = 58;
        ustPanel.BackColor = Color.FromArgb(240, 242, 245);

        btnKameraBaslat.Text = "Kamerayı Başlat";
        btnKameraBaslat.Location = new Point(12, 12);
        btnKameraBaslat.Size = new Size(140, 34);
        btnKameraBaslat.BackColor = Color.FromArgb(214, 240, 219);
        btnKameraBaslat.FlatStyle = FlatStyle.System;

        btnKameraDurdur.Text = "Kamerayı Durdur";
        btnKameraDurdur.Location = new Point(160, 12);
        btnKameraDurdur.Size = new Size(140, 34);
        btnKameraDurdur.BackColor = Color.FromArgb(250, 224, 224);
        btnKameraDurdur.FlatStyle = FlatStyle.System;

        btnGoruntuSec.Text = "Görüntü Seç (dosyadan)";
        btnGoruntuSec.Location = new Point(308, 12);
        btnGoruntuSec.Size = new Size(180, 34);
        btnGoruntuSec.FlatStyle = FlatStyle.System;

        chkTanimaAcik.Text = "Tanımayı uygula";
        chkTanimaAcik.Location = new Point(500, 6);
        chkTanimaAcik.Size = new Size(150, 24);
        chkTanimaAcik.Checked = true;

        chkGizlilik.Text = "Gizlilik: yüzü bulanıklaştır";
        chkGizlilik.Location = new Point(500, 30);
        chkGizlilik.Size = new Size(190, 24);

        // Gizlilik varsayılan olarak AÇIK gelir: uygulama ilk açıldığında
        // ekranda yüz görünmez, kullanıcı isterse kapatır.
        chkGizlilik.Checked = true;

        lblDurumGostergesi.Text = "KAMERA KAPALI";
        lblDurumGostergesi.Location = new Point(700, 12);
        lblDurumGostergesi.Size = new Size(200, 34);
        lblDurumGostergesi.TextAlign = ContentAlignment.MiddleCenter;
        lblDurumGostergesi.BackColor = Color.Gainsboro;
        lblDurumGostergesi.ForeColor = Color.FromArgb(70, 70, 70);
        lblDurumGostergesi.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblDurumGostergesi.BorderStyle = BorderStyle.FixedSingle;

        ustPanel.Controls.Add(btnKameraBaslat);
        ustPanel.Controls.Add(btnKameraDurdur);
        ustPanel.Controls.Add(btnGoruntuSec);
        ustPanel.Controls.Add(chkTanimaAcik);
        ustPanel.Controls.Add(chkGizlilik);
        ustPanel.Controls.Add(lblDurumGostergesi);

        // ---------- Görüntü alanı ----------
        resimKutusu.Dock = DockStyle.Fill;
        resimKutusu.SizeMode = PictureBoxSizeMode.Zoom;
        resimKutusu.BackColor = Color.FromArgb(32, 36, 42);

        goruntuPanel.Dock = DockStyle.Fill;
        goruntuPanel.Padding = new Padding(10, 8, 6, 8);
        goruntuPanel.Controls.Add(resimKutusu);

        // ---------- Eğitim paneli ----------
        lblEtiket.Text = "Etiket (kişi adı):";
        lblEtiket.Location = new Point(14, 28);
        lblEtiket.Size = new Size(130, 22);

        txtEtiket.Location = new Point(14, 52);
        txtEtiket.Size = new Size(260, 25);
        txtEtiket.PlaceholderText = "örn: Yunus";

        btnKameradanOrnek.Text = "Kameradan Örnek Ekle";
        btnKameradanOrnek.Location = new Point(14, 86);
        btnKameradanOrnek.Size = new Size(260, 32);
        btnKameradanOrnek.FlatStyle = FlatStyle.System;

        btnDosyadanOrnek.Text = "Dosyadan Örnek Ekle";
        btnDosyadanOrnek.Location = new Point(14, 124);
        btnDosyadanOrnek.Size = new Size(260, 32);
        btnDosyadanOrnek.FlatStyle = FlatStyle.System;

        btnModeliEgit.Text = "Modeli Eğit ve Kaydet";
        btnModeliEgit.Location = new Point(14, 168);
        btnModeliEgit.Size = new Size(260, 34);
        btnModeliEgit.BackColor = Color.FromArgb(214, 229, 250);
        btnModeliEgit.FlatStyle = FlatStyle.System;

        btnModeliYukle.Text = "Kayıtlı Modeli Yükle";
        btnModeliYukle.Location = new Point(14, 208);
        btnModeliYukle.Size = new Size(260, 32);
        btnModeliYukle.FlatStyle = FlatStyle.System;

        lblEsik.Text = "Tanıma eşiği (LBPH mesafesi):";
        lblEsik.Location = new Point(14, 252);
        lblEsik.Size = new Size(190, 24);
        lblEsik.TextAlign = ContentAlignment.MiddleLeft;

        numEsik.Location = new Point(208, 250);
        numEsik.Size = new Size(66, 25);
        numEsik.Minimum = 20;
        numEsik.Maximum = 200;
        numEsik.Value = 80;

        lblVeriKumesiBaslik.Text = "Veri kümesi:";
        lblVeriKumesiBaslik.Location = new Point(14, 284);
        lblVeriKumesiBaslik.Size = new Size(260, 22);

        colEtiket.Text = "Etiket";
        colEtiket.Width = 160;
        colOrnek.Text = "Örnek";
        colOrnek.Width = 80;

        lstVeriKumesi.Location = new Point(14, 308);
        lstVeriKumesi.Size = new Size(260, 130);
        lstVeriKumesi.View = View.Details;
        lstVeriKumesi.FullRowSelect = true;
        lstVeriKumesi.GridLines = true;
        lstVeriKumesi.HideSelection = false;
        lstVeriKumesi.Columns.AddRange(new[] { colEtiket, colOrnek });

        btnEtiketiSil.Text = "Seçili Etiketi Sil";
        btnEtiketiSil.Location = new Point(14, 446);
        btnEtiketiSil.Size = new Size(260, 30);
        btnEtiketiSil.FlatStyle = FlatStyle.System;

        lblBilgiNotu.Text = "Gizlilik: Yüz örnekleri yalnızca bu bilgisayarda "
            + "dataset/ klasöründe tutulur, model.yml ile birlikte depoya "
            + "(git) gönderilmez.";
        lblBilgiNotu.Location = new Point(14, 484);
        lblBilgiNotu.Size = new Size(260, 70);
        lblBilgiNotu.ForeColor = Color.FromArgb(140, 80, 0);

        grpEgitim.Text = "Eğitim ve Model";
        grpEgitim.Dock = DockStyle.Fill;
        grpEgitim.Controls.Add(lblEtiket);
        grpEgitim.Controls.Add(txtEtiket);
        grpEgitim.Controls.Add(btnKameradanOrnek);
        grpEgitim.Controls.Add(btnDosyadanOrnek);
        grpEgitim.Controls.Add(btnModeliEgit);
        grpEgitim.Controls.Add(btnModeliYukle);
        grpEgitim.Controls.Add(lblEsik);
        grpEgitim.Controls.Add(numEsik);
        grpEgitim.Controls.Add(lblVeriKumesiBaslik);
        grpEgitim.Controls.Add(lstVeriKumesi);
        grpEgitim.Controls.Add(btnEtiketiSil);
        grpEgitim.Controls.Add(lblBilgiNotu);

        sagPanel.Dock = DockStyle.Right;
        sagPanel.Width = 300;
        sagPanel.Padding = new Padding(2, 8, 10, 8);
        sagPanel.Controls.Add(grpEgitim);

        // ---------- Durum şeridi ----------
        durumEtiketi.Text = "Hazır.";
        durumEtiketi.Spring = true;
        durumEtiketi.TextAlign = ContentAlignment.MiddleLeft;

        yuzEtiketi.Text = "Yüz: 0";
        yuzEtiketi.BorderSides = ToolStripStatusLabelBorderSides.Left;

        modelEtiketi.Text = "Model: yok";
        modelEtiketi.BorderSides = ToolStripStatusLabelBorderSides.Left;

        durumSeridi.Items.AddRange(new ToolStripItem[] { durumEtiketi, yuzEtiketi, modelEtiketi });

        // ---------- Form ----------
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1040, 680);
        MinimumSize = new Size(980, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "YMH219 - Yüz Algılama ve Tanıma";
        Controls.Add(goruntuPanel);
        Controls.Add(sagPanel);
        Controls.Add(ustPanel);
        Controls.Add(durumSeridi);

        ((System.ComponentModel.ISupportInitialize)resimKutusu).EndInit();
        ((System.ComponentModel.ISupportInitialize)numEsik).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
