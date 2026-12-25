using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using MediPlan.Services;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Hasta ekleme ve düzenleme penceresi.
/// Yeni hasta için hasta verilmez, düzenleme için mevcut hasta verilir.
/// Doğrulama kuralları bu formda değil, Hasta sınıfının içindedir. Form sadece hatayı gösterir.
/// </summary>
public class HastaFormu : XtraForm
{
    private static readonly string[] KanGrubuListesi =
        { "0 Rh+", "0 Rh-", "A Rh+", "A Rh-", "B Rh+", "B Rh-", "AB Rh+", "AB Rh-" };

    private readonly HastaServisi _hastaServisi;
    private readonly Hasta _hasta;
    private readonly bool _yeniMi;

    private readonly TextEdit _adKutusu = new();
    private readonly TextEdit _soyadKutusu = new();
    private readonly TextEdit _tcKutusu = new();
    private readonly DateEdit _dogumTarihiKutusu = new();
    private readonly ComboBoxEdit _cinsiyetKutusu = new();
    private readonly ComboBoxEdit _kanGrubuKutusu = new();
    private readonly TextEdit _telefonKutusu = new();
    private readonly TextEdit _epostaKutusu = new();
    private readonly MemoEdit _adresKutusu = new();
    private readonly MemoEdit _alerjiKutusu = new();
    private readonly LabelControl _hataEtiketi = new();
    private readonly SimpleButton _kaydetDugmesi = new();
    private readonly SimpleButton _vazgecDugmesi = new();

    public HastaFormu(HastaServisi hastaServisi, Hasta? duzenlenecekHasta = null)
    {
        _hastaServisi = hastaServisi;
        _yeniMi = duzenlenecekHasta is null;
        _hasta = duzenlenecekHasta ?? new Hasta();

        ArayuzuOlustur();

        if (!_yeniMi)
            BilgileriDoldur();
    }

    private void ArayuzuOlustur()
    {
        SuspendLayout();

        Text = _yeniMi ? "Yeni Hasta" : "Hasta Düzenle";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(LogicalToDeviceUnits(500), LogicalToDeviceUnits(580));
        AcceptButton = _kaydetDugmesi;
        CancelButton = _vazgecDugmesi;

        // Sol sütun etiketler, sağ sütun kutular. Son satırlar boşluk, hata mesajı ve düğmelerdir.
        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(LogicalToDeviceUnits(20)),
            BackColor = Color.Transparent,
            ColumnCount = 2,
            RowCount = 13
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(120)));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 10; i++)
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // boşluk satırı
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // hata mesajı
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // düğmeler

        _tcKutusu.Properties.MaxLength = 11;
        _dogumTarihiKutusu.Properties.MinValue = new DateTime(1900, 1, 1);
        _dogumTarihiKutusu.Properties.MaxValue = DateTime.Today;
        _dogumTarihiKutusu.Properties.Mask.EditMask = "dd.MM.yyyy";
        _dogumTarihiKutusu.Properties.Mask.UseMaskAsDisplayFormat = true;
        _cinsiyetKutusu.Properties.Items.AddRange(new object[] { "Kadın", "Erkek" });
        _cinsiyetKutusu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _kanGrubuKutusu.Properties.Items.AddRange(KanGrubuListesi);
        _telefonKutusu.Properties.NullValuePrompt = "05xx xxx xx xx";
        _telefonKutusu.Properties.NullValuePromptShowForEmptyValue = true;
        _adresKutusu.Size = new Size(10, LogicalToDeviceUnits(60));
        _alerjiKutusu.Size = new Size(10, LogicalToDeviceUnits(60));

        Satir(tablo, 0, "Ad", _adKutusu);
        Satir(tablo, 1, "Soyad", _soyadKutusu);
        Satir(tablo, 2, "TC Kimlik No", _tcKutusu);
        Satir(tablo, 3, "Doğum tarihi", _dogumTarihiKutusu);
        Satir(tablo, 4, "Cinsiyet", _cinsiyetKutusu);
        Satir(tablo, 5, "Kan grubu", _kanGrubuKutusu);
        Satir(tablo, 6, "Telefon", _telefonKutusu);
        Satir(tablo, 7, "E-posta", _epostaKutusu);
        Satir(tablo, 8, "Adres", _adresKutusu, ustteHizala: true);
        Satir(tablo, 9, "Alerjiler", _alerjiKutusu, ustteHizala: true);

        _hataEtiketi.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _hataEtiketi.Dock = DockStyle.Fill;
        _hataEtiketi.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _hataEtiketi.Appearance.Options.UseForeColor = true;
        _hataEtiketi.Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(8));
        _hataEtiketi.Visible = false;
        tablo.Controls.Add(_hataEtiketi, 0, 11);
        tablo.SetColumnSpan(_hataEtiketi, 2);

        _kaydetDugmesi.Text = "Kaydet";
        _kaydetDugmesi.Width = LogicalToDeviceUnits(100);
        _kaydetDugmesi.Height = LogicalToDeviceUnits(34);
        _kaydetDugmesi.Appearance.BackColor = Baslangic.TemaYoneticisi.AnaRenk;
        _kaydetDugmesi.Appearance.ForeColor = Color.White;
        _kaydetDugmesi.Appearance.Options.UseBackColor = true;
        _kaydetDugmesi.Appearance.Options.UseForeColor = true;
        _kaydetDugmesi.Click += (_, _) => Kaydet();

        _vazgecDugmesi.Text = "Vazgeç";
        _vazgecDugmesi.Width = LogicalToDeviceUnits(100);
        _vazgecDugmesi.Height = LogicalToDeviceUnits(34);
        _vazgecDugmesi.DialogResult = DialogResult.Cancel;

        // Sağdan sola dizildiği için önce Vazgeç eklenir, ekranda Kaydet solda görünür.
        var dugmeSatiri = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };
        dugmeSatiri.Controls.Add(_vazgecDugmesi);
        dugmeSatiri.Controls.Add(_kaydetDugmesi);
        tablo.Controls.Add(dugmeSatiri, 0, 12);
        tablo.SetColumnSpan(dugmeSatiri, 2);

        Controls.Add(tablo);
        Shown += (_, _) => _adKutusu.Focus();

        ResumeLayout(false);
        PerformLayout();
    }

    /// <summary>
    /// Tabloya bir satır ekler: solda etiket, sağda kutu.
    /// </summary>
    private void Satir(TableLayoutPanel tablo, int satir, string etiket, Control kutu, bool ustteHizala = false)
    {
        var etiketKontrolu = new LabelControl
        {
            Text = etiket,
            Anchor = ustteHizala ? AnchorStyles.Top | AnchorStyles.Left : AnchorStyles.Left,
            Margin = new Padding(0, ustteHizala ? LogicalToDeviceUnits(6) : 0, 0, LogicalToDeviceUnits(8))
        };

        kutu.Dock = DockStyle.Fill;
        kutu.Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(8));

        tablo.Controls.Add(etiketKontrolu, 0, satir);
        tablo.Controls.Add(kutu, 1, satir);
    }

    private void BilgileriDoldur()
    {
        _adKutusu.Text = _hasta.Ad;
        _soyadKutusu.Text = _hasta.Soyad;
        _tcKutusu.Text = _hasta.TcKimlikNo;
        _dogumTarihiKutusu.EditValue = _hasta.DogumTarihi;
        _cinsiyetKutusu.SelectedIndex = _hasta.Cinsiyet == Cinsiyet.Erkek ? 1 : 0;
        _kanGrubuKutusu.Text = _hasta.KanGrubu;
        _telefonKutusu.Text = _hasta.Telefon;
        _epostaKutusu.Text = _hasta.Eposta;
        _adresKutusu.Text = _hasta.Adres;
        _alerjiKutusu.Text = _hasta.Alerjiler;
    }

    private void Kaydet()
    {
        _hataEtiketi.Visible = false;

        try
        {
            // Hasta sınıfının özellikleri kendi doğrulamasını yapar, hata varsa DogrulamaHatasi fırlatır.
            _hasta.Ad = _adKutusu.Text;
            _hasta.Soyad = _soyadKutusu.Text;
            _hasta.TcKimlikNo = _tcKutusu.Text;

            if (_dogumTarihiKutusu.EditValue is not DateTime dogumTarihi)
                throw new DogrulamaHatasi("Doğum tarihi seçilmelidir.");
            _hasta.DogumTarihi = dogumTarihi;

            if (_cinsiyetKutusu.SelectedIndex < 0)
                throw new DogrulamaHatasi("Cinsiyet seçilmelidir.");
            _hasta.Cinsiyet = _cinsiyetKutusu.SelectedIndex == 0 ? Cinsiyet.Kadin : Cinsiyet.Erkek;

            _hasta.KanGrubu = BosIseNull(_kanGrubuKutusu.Text);
            _hasta.Telefon = BosIseNull(_telefonKutusu.Text);
            _hasta.Eposta = BosIseNull(_epostaKutusu.Text);
            _hasta.Adres = BosIseNull(_adresKutusu.Text);
            _hasta.Alerjiler = BosIseNull(_alerjiKutusu.Text);

            if (_yeniMi)
                _hastaServisi.Ekle(_hasta);
            else
                _hastaServisi.Guncelle(_hasta);

            DialogResult = DialogResult.OK;
        }
        catch (MediPlanHatasi hata)
        {
            HataGoster(hata.Message);
        }
        catch (Exception hata)
        {
            HataGoster("Beklenmeyen bir hata oluştu: " + hata.Message);
        }
    }

    private void HataGoster(string mesaj)
    {
        _hataEtiketi.Text = mesaj;
        _hataEtiketi.Visible = true;
    }

    private static string? BosIseNull(string? metin)
        => string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
}