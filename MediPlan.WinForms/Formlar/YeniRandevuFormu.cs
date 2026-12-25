using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using MediPlan.Services;
using MediPlan.Services.YapayZeka;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Yeni randevu penceresi: hasta, şikâyet, poliklinik, doktor, tarih ve müsait saat seçilir.
/// Yapay zekâ, şikâyete göre uygun polikliniği önerebilir.
/// </summary>
public class YeniRandevuFormu : XtraForm
{
    private readonly RandevuServisi _randevuServisi;
    private readonly DoktorServisi _doktorServisi;
    private readonly IYapayZekaServisi _yapayZeka;
    private readonly List<Poliklinik> _poliklinikler;
    private readonly List<HastaSecenegi> _hastalar;

    private readonly LookUpEdit _hastaSecici = new();
    private readonly MemoEdit _sikayetKutusu = new();
    private readonly SimpleButton _oneriDugmesi = new() { Text = "Yapay zekâ ile poliklinik öner" };
    private readonly LabelControl _oneriEtiketi = new();
    private readonly ComboBoxEdit _poliklinikSecici = new();
    private readonly ComboBoxEdit _doktorSecici = new();
    private readonly DateEdit _tarihSecici = new();
    private readonly FlowLayoutPanel _saatPaneli = new();
    private readonly LabelControl _saatBilgisi = new();
    private readonly LabelControl _hataEtiketi = new();
    private readonly SimpleButton _kaydetDugmesi = new() { Text = "Kaydet" };
    private readonly SimpleButton _vazgecDugmesi = new() { Text = "Vazgeç" };

    private DateTime? _seciliSaat;
    private bool _yukleniyor;

    /// <summary>Kaydedilen randevu (pencere "Tamam" ile kapandıysa dolu olur).</summary>
    public Randevu? OlusturulanRandevu { get; private set; }

    public YeniRandevuFormu(
        RandevuServisi randevuServisi,
        HastaServisi hastaServisi,
        DoktorServisi doktorServisi,
        PoliklinikServisi poliklinikServisi,
        IYapayZekaServisi yapayZeka,
        int? secilecekHastaId = null)
    {
        _randevuServisi = randevuServisi;
        _doktorServisi = doktorServisi;
        _yapayZeka = yapayZeka;

        _poliklinikler = poliklinikServisi.Listele();
        _hastalar = hastaServisi.Listele()
            .Select(h => new HastaSecenegi(h.Id, $"{h.TamAd}  •  TC: {h.TcKimlikNo}", h.Yas))
            .ToList();

        _yukleniyor = true;
        ArayuzuKur();
        SecicileriDoldur();
        if (secilecekHastaId.HasValue)
            _hastaSecici.EditValue = secilecekHastaId.Value;
        _yukleniyor = false;

        DoktorlariDoldur();
    }

    // ---------- Arayüz ----------

    private void ArayuzuKur()
    {
        Text = "Yeni Randevu";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(LogicalToDeviceUnits(700), LogicalToDeviceUnits(690));

        // Hasta seçici: yazdıkça süzülen açılır liste
        _hastaSecici.Properties.DataSource = _hastalar;
        _hastaSecici.Properties.DisplayMember = nameof(HastaSecenegi.Metin);
        _hastaSecici.Properties.ValueMember = nameof(HastaSecenegi.Id);
        _hastaSecici.Properties.Columns.Add(new LookUpColumnInfo(nameof(HastaSecenegi.Metin), "Hasta"));
        _hastaSecici.Properties.ShowHeader = false;
        _hastaSecici.Properties.NullText = "Hasta seçin veya yazarak arayın...";
        _hastaSecici.Properties.SearchMode = SearchMode.AutoFilter;
        _hastaSecici.Properties.AutoSearchColumnIndex = 0;
        EditorKur(_hastaSecici);

        _sikayetKutusu.Properties.MaxLength = 500;
        _sikayetKutusu.Dock = DockStyle.Fill;
        _sikayetKutusu.Margin = new Padding(0, LogicalToDeviceUnits(4), 0, LogicalToDeviceUnits(4));

        _oneriDugmesi.Size = new Size(LogicalToDeviceUnits(280), LogicalToDeviceUnits(34));
        _oneriDugmesi.Anchor = AnchorStyles.Left;
        _oneriDugmesi.Click += (s, e) => OneriAl();

        _oneriEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        _oneriEtiketi.Dock = DockStyle.Fill;
        _oneriEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _oneriEtiketi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;

        _poliklinikSecici.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _poliklinikSecici.SelectedIndexChanged += (s, e) =>
        {
            if (!_yukleniyor)
                DoktorlariDoldur();
        };
        EditorKur(_poliklinikSecici);

        _doktorSecici.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _doktorSecici.SelectedIndexChanged += (s, e) => SaatleriYukle();
        EditorKur(_doktorSecici);

        _tarihSecici.Properties.MinValue = DateTime.Today;
        _tarihSecici.Properties.ShowClear = false;
        _tarihSecici.DateTime = SonrakiIsGunu();
        _tarihSecici.EditValueChanged += (s, e) => SaatleriYukle();
        EditorKur(_tarihSecici);

        _saatPaneli.Dock = DockStyle.Fill;
        _saatPaneli.AutoScroll = true;
        _saatPaneli.WrapContents = true;
        _saatPaneli.BackColor = Color.Transparent;
        _saatPaneli.Margin = new Padding(0, LogicalToDeviceUnits(4), 0, 0);

        _saatBilgisi.AutoSizeMode = LabelAutoSizeMode.None;
        _saatBilgisi.Dock = DockStyle.Fill;
        _saatBilgisi.Appearance.ForeColor = Color.Gray;
        _saatBilgisi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _hataEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        _hataEtiketi.Dock = DockStyle.Fill;
        _hataEtiketi.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _hataEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _hataEtiketi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _kaydetDugmesi.Size = new Size(LogicalToDeviceUnits(120), LogicalToDeviceUnits(36));
        _kaydetDugmesi.Appearance.BackColor = Baslangic.TemaYoneticisi.AnaRenk;
        _kaydetDugmesi.Appearance.ForeColor = Color.White;
        _kaydetDugmesi.Appearance.Options.UseBackColor = true;
        _kaydetDugmesi.Appearance.Options.UseForeColor = true;
        _kaydetDugmesi.Click += (s, e) => Kaydet();

        _vazgecDugmesi.Size = new Size(LogicalToDeviceUnits(120), LogicalToDeviceUnits(36));
        _vazgecDugmesi.DialogResult = DialogResult.Cancel;
        CancelButton = _vazgecDugmesi;

        // Yerleşim: solda başlıklar, sağda alanlar
        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            BackColor = Color.Transparent,
            Padding = new Padding(LogicalToDeviceUnits(20), LogicalToDeviceUnits(14), LogicalToDeviceUnits(20), LogicalToDeviceUnits(14))
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(130)));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        int satir = 0;

        void SatirEkle(string baslik, Control icerik, int yukseklik, bool ustHizali = false)
        {
            tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(yukseklik)));
            if (baslik.Length > 0)
                tablo.Controls.Add(BaslikEtiketi(baslik, ustHizali), 0, satir);
            tablo.Controls.Add(icerik, 1, satir);
            satir++;
        }

        SatirEkle("Hasta", _hastaSecici, 44);
        SatirEkle("Şikâyet", _sikayetKutusu, 80, ustHizali: true);
        SatirEkle("", _oneriDugmesi, 42);
        SatirEkle("", _oneriEtiketi, 64);
        SatirEkle("Poliklinik", _poliklinikSecici, 44);
        SatirEkle("Doktor", _doktorSecici, 44);
        SatirEkle("Tarih", _tarihSecici, 44);
        SatirEkle("Müsait saatler", _saatPaneli, 150, ustHizali: true);
        SatirEkle("", _saatBilgisi, 28);

        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(36)));
        tablo.Controls.Add(_hataEtiketi, 0, satir);
        tablo.SetColumnSpan(_hataEtiketi, 2);
        satir++;

        var dugmeler = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Color.Transparent
        };
        dugmeler.Controls.Add(_vazgecDugmesi);
        dugmeler.Controls.Add(_kaydetDugmesi);

        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.Controls.Add(dugmeler, 0, satir);
        tablo.SetColumnSpan(dugmeler, 2);

        Controls.Add(tablo);
    }

    private void EditorKur(BaseEdit editor)
    {
        editor.Properties.AutoHeight = false;
        editor.Height = LogicalToDeviceUnits(34);
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        editor.Margin = new Padding(0);
    }

    private LabelControl BaslikEtiketi(string metin, bool ustHizali)
    {
        var etiket = new LabelControl
        {
            Text = metin,
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Fill
        };

        etiket.Appearance.TextOptions.VAlignment = ustHizali
            ? DevExpress.Utils.VertAlignment.Top
            : DevExpress.Utils.VertAlignment.Center;

        if (ustHizali)
            etiket.Padding = new Padding(0, LogicalToDeviceUnits(10), 0, 0);

        return etiket;
    }

    private void SecicileriDoldur()
    {
        _poliklinikSecici.Properties.Items.Add(new PoliklinikSecenegi(null, "Tüm poliklinikler"));
        foreach (Poliklinik poliklinik in _poliklinikler)
            _poliklinikSecici.Properties.Items.Add(new PoliklinikSecenegi(poliklinik.Id, poliklinik.Ad));
        _poliklinikSecici.SelectedIndex = 0;
    }

    private void DoktorlariDoldur()
    {
        int? poliklinikId = (_poliklinikSecici.SelectedItem as PoliklinikSecenegi)?.Id;

        _doktorSecici.Properties.Items.Clear();
        _doktorSecici.Properties.Items.Add(new DoktorSecenegi(null, "Doktor seçin..."));
        foreach (Doktor doktor in _doktorServisi.AktifDoktorlar(poliklinikId))
            _doktorSecici.Properties.Items.Add(
                new DoktorSecenegi(doktor.Id, $"{doktor.Unvan} {doktor.TamAd} – {doktor.Poliklinik?.Ad}"));
        _doktorSecici.SelectedIndex = 0;

        SaatleriYukle();
    }

    // ---------- Müsait saatler ----------

    private void SaatleriYukle()
    {
        if (_yukleniyor)
            return;

        _seciliSaat = null;

        _saatPaneli.SuspendLayout();
        List<Control> eskiler = _saatPaneli.Controls.Cast<Control>().ToList();
        _saatPaneli.Controls.Clear();
        foreach (Control eski in eskiler)
            eski.Dispose();

        if (SeciliDoktorId() is not int doktorId)
        {
            _saatBilgisi.Text = "Önce bir doktor seçin.";
            _saatPaneli.ResumeLayout();
            return;
        }

        List<DateTime> saatler;
        try
        {
            saatler = _randevuServisi.MusaitSaatler(doktorId, SeciliGun());
        }
        catch (MediPlanHatasi hata)
        {
            HataGoster(hata.Message);
            _saatPaneli.ResumeLayout();
            return;
        }

        foreach (DateTime saat in saatler)
        {
            var dugme = new SimpleButton
            {
                Text = saat.ToString("HH:mm"),
                Tag = saat,
                Size = new Size(LogicalToDeviceUnits(64), LogicalToDeviceUnits(30)),
                Margin = new Padding(0, 0, LogicalToDeviceUnits(6), LogicalToDeviceUnits(6))
            };
            dugme.Click += (s, e) => SaatSec(saat);
            _saatPaneli.Controls.Add(dugme);
        }

        _saatBilgisi.Text = saatler.Count == 0
            ? "Bu doktorun seçilen günde müsait saati yok."
            : $"{saatler.Count} müsait saat var. Birini seçin.";

        _saatPaneli.ResumeLayout();
    }

    private void SaatSec(DateTime saat)
    {
        _seciliSaat = saat;

        foreach (SimpleButton dugme in _saatPaneli.Controls.OfType<SimpleButton>())
        {
            bool secili = dugme.Tag is DateTime t && t == saat;
            dugme.Appearance.BackColor = Baslangic.TemaYoneticisi.AnaRenk;
            dugme.Appearance.ForeColor = Color.White;
            dugme.Appearance.Options.UseBackColor = secili;
            dugme.Appearance.Options.UseForeColor = secili;
        }

        _saatBilgisi.Text = $"Seçilen saat: {saat:dd.MM.yyyy HH:mm}";
        _hataEtiketi.Text = string.Empty;
    }

    // ---------- Yapay zekâ önerisi ----------

    private async void OneriAl()
    {
        _hataEtiketi.Text = string.Empty;
        _oneriDugmesi.Enabled = false;
        _oneriEtiketi.Appearance.Options.UseForeColor = false;
        _oneriEtiketi.Text = "Şikâyet analiz ediliyor...";

        try
        {
            PoliklinikOnerisi oneri = await _yapayZeka.PoliklinikOnerAsync(
                _sikayetKutusu.Text, _poliklinikler, SeciliHastaYasi());

            OneriyiGoster(oneri);
        }
        catch (MediPlanHatasi hata)
        {
            _oneriEtiketi.Text = string.Empty;
            HataGoster(hata.Message);
        }
        catch (Exception hata)
        {
            _oneriEtiketi.Text = string.Empty;
            HataGoster("Yapay zekâ servisine ulaşılamadı: " + hata.Message);
        }
        finally
        {
            if (!IsDisposed)
                _oneriDugmesi.Enabled = true;
        }
    }

    private void OneriyiGoster(PoliklinikOnerisi oneri)
    {
        var satirlar = new List<string>();

        if (oneri.AcilUyari is not null)
            satirlar.Add("DİKKAT: " + oneri.AcilUyari);

        if (oneri.PoliklinikId is int poliklinikId)
        {
            satirlar.Add($"Önerilen poliklinik: {oneri.PoliklinikAdi}");
            PoliklinikSec(poliklinikId);
        }

        satirlar.Add(oneri.Gerekce);
        satirlar.Add($"Kaynak: {oneri.KaynakAd}");

        _oneriEtiketi.Text = string.Join("\n", satirlar);

        if (oneri.AcilUyari is not null)
        {
            _oneriEtiketi.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
            _oneriEtiketi.Appearance.Options.UseForeColor = true;
        }
    }

    private void PoliklinikSec(int poliklinikId)
    {
        for (int i = 0; i < _poliklinikSecici.Properties.Items.Count; i++)
        {
            if (_poliklinikSecici.Properties.Items[i] is PoliklinikSecenegi secenek && secenek.Id == poliklinikId)
            {
                _poliklinikSecici.SelectedIndex = i;   // doktor listesi de buna göre yenilenir
                return;
            }
        }
    }

    // ---------- Kaydetme ----------

    private void Kaydet()
    {
        _hataEtiketi.Text = string.Empty;

        if (_seciliSaat is null)
        {
            HataGoster("Lütfen müsait bir saat seçin.");
            return;
        }

        // Hasta ve doktor eksikse 0 gider; kuralı ve mesajı serviste tek yerden veriyoruz.
        int hastaId = _hastaSecici.EditValue is int h ? h : 0;
        int doktorId = SeciliDoktorId() ?? 0;

        try
        {
            OlusturulanRandevu = _randevuServisi.Olustur(hastaId, doktorId, _seciliSaat.Value, _sikayetKutusu.Text);
            DialogResult = DialogResult.OK;
        }
        catch (RandevuCakismasiHatasi hata)
        {
            HataGoster(hata.Message);
            SaatleriYukle();   // saat arada dolmuş olabilir, listeyi tazele
        }
        catch (MediPlanHatasi hata)
        {
            HataGoster(hata.Message);
        }
        catch (Exception hata)
        {
            HataGoster("Randevu kaydedilemedi: " + hata.Message);
        }
    }

    // ---------- Yardımcılar ----------

    private void HataGoster(string mesaj) => _hataEtiketi.Text = mesaj;

    private int? SeciliDoktorId() => (_doktorSecici.SelectedItem as DoktorSecenegi)?.Id;

    private int? SeciliHastaYasi()
        => _hastaSecici.EditValue is int id ? _hastalar.FirstOrDefault(h => h.Id == id)?.Yas : null;

    private DateTime SeciliGun()
        => _tarihSecici.DateTime == DateTime.MinValue ? DateTime.Today : _tarihSecici.DateTime.Date;

    // Varsayılan tarih: bir sonraki hafta içi gün
    private static DateTime SonrakiIsGunu()
    {
        DateTime gun = DateTime.Today.AddDays(1);
        while (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            gun = gun.AddDays(1);
        return gun;
    }

    // ---------- Seçici öğeleri ----------

    public sealed record HastaSecenegi(int Id, string Metin, int Yas);

    private sealed record PoliklinikSecenegi(int? Id, string Metin)
    {
        public override string ToString() => Metin;
    }

    private sealed record DoktorSecenegi(int? Id, string Metin)
    {
        public override string ToString() => Metin;
    }
}