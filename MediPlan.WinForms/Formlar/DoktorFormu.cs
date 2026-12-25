using System.Globalization;
using System.Net.Mail;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using MediPlan.Services;
using MediPlan.WinForms.Baslangic;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Doktor ekleme ve düzenleme penceresi.
/// </summary>
public class DoktorFormu : XtraForm
{
    private readonly DoktorServisi _doktorServisi;
    private readonly Doktor _doktor;
    private readonly bool _yeniKayit;
    private readonly List<Poliklinik> _poliklinikler;

    private readonly ComboBoxEdit _unvan = new();
    private readonly TextEdit _ad = new();
    private readonly TextEdit _soyad = new();
    private readonly ComboBoxEdit _poliklinik = new();
    private readonly TextEdit _odaNo = new();
    private readonly TextEdit _telefon = new();
    private readonly TextEdit _eposta = new();
    private readonly CheckEdit _aktif = new();
    private readonly LabelControl _hata = new();
    private readonly SimpleButton _kaydet = new();
    private readonly SimpleButton _vazgec = new();

    /// <summary>Kaydedilen doktorun numarası; liste bu satırı seçili gösterir.</summary>
    public int KaydedilenId => _doktor.Id;

    public DoktorFormu(DoktorServisi doktorServisi, PoliklinikServisi poliklinikServisi, Doktor? duzenlenecek = null)
    {
        _doktorServisi = doktorServisi;
        _yeniKayit = duzenlenecek is null;
        _doktor = duzenlenecek ?? new Doktor();

        _poliklinikler = poliklinikServisi.Listele()
            .OrderBy(p => p.Ad, StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true))
            .ToList();

        Text = _yeniKayit ? "Yeni doktor" : "Doktor düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(LogicalToDeviceUnits(480), LogicalToDeviceUnits(470));

        ArayuzuKur();
        Doldur();

        Shown += (_, _) => _ad.Focus();
    }

    private void ArayuzuKur()
    {
        _unvan.Properties.Items.AddRange(new object[] { "Dr.", "Uzm. Dr.", "Op. Dr.", "Dr. Öğr. Üyesi", "Doç. Dr.", "Prof. Dr." });

        _poliklinik.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _poliklinik.Properties.Items.Add("Poliklinik seçin...");
        foreach (Poliklinik p in _poliklinikler)
            _poliklinik.Properties.Items.Add(p.Ad);

        _ad.Properties.MaxLength = 50;
        _soyad.Properties.MaxLength = 50;
        _odaNo.Properties.MaxLength = 10;
        _telefon.Properties.MaxLength = 20;
        _eposta.Properties.MaxLength = 100;
        _aktif.Properties.Caption = "Aktif (yeni randevu verilebilir)";

        _hata.AutoSizeMode = LabelAutoSizeMode.None;
        _hata.Dock = DockStyle.Fill;
        _hata.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _hata.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _hata.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;

        _kaydet.Text = "Kaydet";
        _kaydet.Size = new Size(LogicalToDeviceUnits(110), LogicalToDeviceUnits(34));
        _kaydet.Appearance.BackColor = TemaYoneticisi.AnaRenk;
        _kaydet.Appearance.ForeColor = Color.White;
        _kaydet.Appearance.Options.UseBackColor = true;
        _kaydet.Appearance.Options.UseForeColor = true;
        _kaydet.Click += (_, _) => Kaydet();

        _vazgec.Text = "Vazgeç";
        _vazgec.Size = new Size(LogicalToDeviceUnits(110), LogicalToDeviceUnits(34));
        _vazgec.Margin = new Padding(LogicalToDeviceUnits(8), 0, 0, 0);
        _vazgec.DialogResult = DialogResult.Cancel;

        AcceptButton = _kaydet;
        CancelButton = _vazgec;

        var dugmeler = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };
        dugmeler.Controls.Add(_vazgec);
        dugmeler.Controls.Add(_kaydet);

        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 10,
            Padding = new Padding(LogicalToDeviceUnits(20)),
            BackColor = Color.Transparent
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 8; i++)
            kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        Satir(kok, 0, "Unvan", _unvan);
        Satir(kok, 1, "Ad *", _ad);
        Satir(kok, 2, "Soyad *", _soyad);
        Satir(kok, 3, "Poliklinik *", _poliklinik);
        Satir(kok, 4, "Oda no", _odaNo);
        Satir(kok, 5, "Telefon", _telefon);
        Satir(kok, 6, "E-posta", _eposta);

        _aktif.Margin = new Padding(0, LogicalToDeviceUnits(6), 0, LogicalToDeviceUnits(6));
        kok.Controls.Add(_aktif, 1, 7);

        kok.Controls.Add(_hata, 0, 8);
        kok.SetColumnSpan(_hata, 2);
        kok.Controls.Add(dugmeler, 0, 9);
        kok.SetColumnSpan(dugmeler, 2);

        Controls.Add(kok);
    }

    // Soldaki etiket + sağdaki giriş alanı olarak bir satır ekler.
    private void Satir(TableLayoutPanel tablo, int satir, string etiket, Control alan)
    {
        var yazi = new LabelControl
        {
            Text = etiket,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, LogicalToDeviceUnits(16), 0)
        };

        alan.Dock = DockStyle.Fill;
        alan.Margin = new Padding(0, LogicalToDeviceUnits(4), 0, LogicalToDeviceUnits(4));

        tablo.Controls.Add(yazi, 0, satir);
        tablo.Controls.Add(alan, 1, satir);
    }

    // Düzenleme ise mevcut bilgileri alanlara doldurur.
    private void Doldur()
    {
        _unvan.Text = _doktor.Unvan;
        _poliklinik.SelectedIndex = _poliklinikler.FindIndex(p => p.Id == _doktor.PoliklinikId) + 1;
        _aktif.Checked = _doktor.AktifMi;

        if (_yeniKayit)
            return;

        _ad.Text = _doktor.Ad;
        _soyad.Text = _doktor.Soyad;
        _odaNo.Text = _doktor.OdaNo ?? string.Empty;
        _telefon.Text = _doktor.Telefon ?? string.Empty;
        _eposta.Text = _doktor.Eposta ?? string.Empty;
    }

    private void Kaydet()
    {
        _hata.Text = string.Empty;

        try
        {
            // Ad ve soyad boşsa Kisi sınıfının kendi kontrolü hata fırlatır.
            _doktor.Ad = _ad.Text;
            _doktor.Soyad = _soyad.Text;

            if (_poliklinik.SelectedIndex <= 0)
                throw new DogrulamaHatasi("Lütfen bir poliklinik seçin.");

            string eposta = _eposta.Text.Trim();
            if (eposta.Length > 0 && !MailAddress.TryCreate(eposta, out _))
                throw new DogrulamaHatasi("E-posta adresi geçerli görünmüyor.");

            _doktor.Unvan = string.IsNullOrWhiteSpace(_unvan.Text) ? "Dr." : _unvan.Text.Trim();
            _doktor.PoliklinikId = _poliklinikler[_poliklinik.SelectedIndex - 1].Id;
            _doktor.OdaNo = BosIseNull(_odaNo.Text);
            _doktor.Telefon = BosIseNull(_telefon.Text);
            _doktor.Eposta = BosIseNull(eposta);
            _doktor.AktifMi = _aktif.Checked;

            if (_yeniKayit)
                _doktorServisi.Ekle(_doktor);
            else
                _doktorServisi.Guncelle(_doktor);

            DialogResult = DialogResult.OK;
        }
        catch (MediPlanHatasi hata)
        {
            _hata.Text = hata.Message;
        }
    }

    private static string? BosIseNull(string metin)
        => string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
}