using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using MediPlan.Domain.Yardimcilar;
using MediPlan.Services;
using MediPlan.Services.YapayZeka;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Doktorun muayene penceresi: hasta bilgisi, yapay zekâ geçmiş özeti, geçmiş muayeneler
/// ve tanı/tedavi girişi. Kaydedilince randevu "Tamamlandı" olur.
/// </summary>
public class MuayeneFormu : XtraForm
{
    private readonly RandevuServisi _randevuServisi;
    private readonly IYapayZekaServisi _yapayZeka;
    private readonly Randevu _randevu;
    private readonly Hasta _hasta;
    private readonly List<Randevu> _gecmis;

    // Sol taraf: bilgi
    private readonly LabelControl _hastaKarti = new();
    private readonly LabelControl _alerjiEtiketi = new();
    private readonly LabelControl _ozetEtiketi = new();
    private readonly GridControl _gecmisListesi = new();
    private GridView _gecmisGorunumu = null!;

    // Sağ taraf: muayene girişi
    private readonly MemoEdit _taniKutusu = new();
    private readonly MemoEdit _tedaviKutusu = new();
    private readonly MemoEdit _receteKutusu = new();
    private readonly MemoEdit _doktorNotuKutusu = new();
    private readonly LabelControl _hataEtiketi = new();
    private readonly SimpleButton _kaydetDugmesi = new() { Text = "Muayeneyi Kaydet" };
    private readonly SimpleButton _vazgecDugmesi = new() { Text = "Vazgeç" };

    public MuayeneFormu(RandevuServisi randevuServisi, IYapayZekaServisi yapayZeka, int randevuId)
    {
        _randevuServisi = randevuServisi;
        _yapayZeka = yapayZeka;

        _randevu = randevuServisi.Getir(randevuId);
        _hasta = _randevu.Hasta ?? throw new MediPlanHatasi("Randevunun hasta bilgisi bulunamadı.");
        _gecmis = randevuServisi.HastaGecmisi(_hasta.Id);

        ArayuzuKur();

        Shown += async (s, e) =>
        {
            _taniKutusu.Focus();
            await OzetiHazirlaAsync();
        };
    }

    // ---------- Arayüz ----------

    private void ArayuzuKur()
    {
        Text = "Muayene";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(LogicalToDeviceUnits(1120), LogicalToDeviceUnits(700));
        CancelButton = _vazgecDugmesi;

        // Hasta kartı
        _hastaKarti.AutoSizeMode = LabelAutoSizeMode.None;
        _hastaKarti.Dock = DockStyle.Fill;
        _hastaKarti.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _hastaKarti.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        _hastaKarti.Text = KartMetni();

        _alerjiEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        _alerjiEtiketi.Dock = DockStyle.Fill;
        _alerjiEtiketi.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _alerjiEtiketi.Appearance.FontStyleDelta = FontStyle.Bold;
        _alerjiEtiketi.Appearance.Options.UseForeColor = true;
        _alerjiEtiketi.Appearance.Options.UseFont = true;
        _alerjiEtiketi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _alerjiEtiketi.Text = string.IsNullOrWhiteSpace(_hasta.Alerjiler)
            ? string.Empty
            : "Kayıtlı alerji: " + _hasta.Alerjiler;

        // Yapay zekâ özeti
        _ozetEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        _ozetEtiketi.Dock = DockStyle.Fill;
        _ozetEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _ozetEtiketi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        _ozetEtiketi.Text = "Özet hazırlanıyor...";

        // Geçmiş muayeneler tablosu
        _gecmisGorunumu = new GridView(_gecmisListesi);
        _gecmisListesi.MainView = _gecmisGorunumu;
        _gecmisListesi.ViewCollection.AddRange(new BaseView[] { _gecmisGorunumu });
        _gecmisListesi.Dock = DockStyle.Fill;

        KolonEkle(nameof(GecmisSatiri.Tarih), "Tarih", 90);
        KolonEkle(nameof(GecmisSatiri.Poliklinik), "Poliklinik", 130);
        KolonEkle(nameof(GecmisSatiri.Tani), "Tanı", 170);
        KolonEkle(nameof(GecmisSatiri.Tedavi), "Tedavi", 170);

        _gecmisGorunumu.OptionsBehavior.Editable = false;
        _gecmisGorunumu.OptionsView.ShowGroupPanel = false;
        _gecmisGorunumu.OptionsView.EnableAppearanceEvenRow = true;
        _gecmisGorunumu.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gecmisListesi.DataSource = GecmisSatirlari();

        // Sol panel
        var sol = PanelOlustur();
        SatirEkle(sol, _hastaKarti, 84);
        SatirEkle(sol, _alerjiEtiketi, 28);
        SatirEkle(sol, Baslik("Yapay zekâ özeti"), 30);
        SatirEkle(sol, _ozetEtiketi, 120);
        SatirEkle(sol, Baslik("Geçmiş muayeneler"), 30);
        YuzdeSatirEkle(sol, _gecmisListesi, 100);

        // Sağ panel
        MemoKur(_taniKutusu, 300);
        MemoKur(_tedaviKutusu, 500);
        MemoKur(_receteKutusu, 500);
        MemoKur(_doktorNotuKutusu, 500);

        _hataEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        _hataEtiketi.Dock = DockStyle.Fill;
        _hataEtiketi.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _hataEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _hataEtiketi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _kaydetDugmesi.Size = new Size(LogicalToDeviceUnits(170), LogicalToDeviceUnits(36));
        _kaydetDugmesi.Appearance.BackColor = Baslangic.TemaYoneticisi.AnaRenk;
        _kaydetDugmesi.Appearance.ForeColor = Color.White;
        _kaydetDugmesi.Appearance.Options.UseBackColor = true;
        _kaydetDugmesi.Appearance.Options.UseForeColor = true;
        _kaydetDugmesi.Click += (s, e) => Kaydet();

        _vazgecDugmesi.Size = new Size(LogicalToDeviceUnits(120), LogicalToDeviceUnits(36));
        _vazgecDugmesi.DialogResult = DialogResult.Cancel;

        var dugmeler = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Color.Transparent
        };
        dugmeler.Controls.Add(_vazgecDugmesi);
        dugmeler.Controls.Add(_kaydetDugmesi);

        var sag = PanelOlustur();
        SatirEkle(sag, Baslik("Tanı *"), 28);
        SatirEkle(sag, _taniKutusu, 84);
        SatirEkle(sag, Baslik("Tedavi"), 28);
        YuzdeSatirEkle(sag, _tedaviKutusu, 33);
        SatirEkle(sag, Baslik("Reçete notu"), 28);
        YuzdeSatirEkle(sag, _receteKutusu, 33);
        SatirEkle(sag, Baslik("Doktor notu"), 28);
        YuzdeSatirEkle(sag, _doktorNotuKutusu, 34);
        SatirEkle(sag, _hataEtiketi, 36);
        SatirEkle(sag, dugmeler, 50);

        // İki sütunlu ana yerleşim
        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(LogicalToDeviceUnits(16))
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.Controls.Add(sol, 0, 0);
        kok.Controls.Add(sag, 1, 0);

        Controls.Add(kok);
    }

    private TableLayoutPanel PanelOlustur()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            BackColor = Color.Transparent,
            Margin = new Padding(LogicalToDeviceUnits(8), 0, LogicalToDeviceUnits(8), 0)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return panel;
    }

    private void SatirEkle(TableLayoutPanel panel, Control kontrol, int yukseklik)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(yukseklik)));
        panel.Controls.Add(kontrol, 0, panel.RowStyles.Count - 1);
    }

    private static void YuzdeSatirEkle(TableLayoutPanel panel, Control kontrol, float yuzde)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, yuzde));
        panel.Controls.Add(kontrol, 0, panel.RowStyles.Count - 1);
    }

    private static LabelControl Baslik(string metin)
    {
        var etiket = new LabelControl
        {
            Text = metin,
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Fill
        };
        etiket.Appearance.FontStyleDelta = FontStyle.Bold;
        etiket.Appearance.Options.UseFont = true;
        etiket.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        return etiket;
    }

    private void MemoKur(MemoEdit memo, int enFazlaUzunluk)
    {
        memo.Properties.MaxLength = enFazlaUzunluk;
        memo.Dock = DockStyle.Fill;
        memo.Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(6));
    }

    private void KolonEkle(string alanAdi, string baslik, int genislik)
    {
        GridColumn kolon = _gecmisGorunumu.Columns.AddField(alanAdi);
        kolon.Caption = baslik;
        kolon.Width = LogicalToDeviceUnits(genislik);
        kolon.Visible = true;
    }

    // ---------- İçerik ----------

    private string KartMetni()
    {
        string kanGrubu = string.IsNullOrWhiteSpace(_hasta.KanGrubu) ? "-" : _hasta.KanGrubu;
        string poliklinik = _randevu.Doktor?.Poliklinik?.Ad ?? "-";
        string sikayet = string.IsNullOrWhiteSpace(_randevu.Sikayet) ? "-" : _randevu.Sikayet;

        return $"{_hasta.TamAd}  •  {_hasta.Yas} yaş  •  {_hasta.Cinsiyet.TurkceMetin()}  •  Kan grubu: {kanGrubu}\n"
             + $"Randevu: {_randevu.BaslangicZamani:dd.MM.yyyy HH:mm}  •  {poliklinik}\n"
             + $"Şikâyet: {sikayet}";
    }

    private List<GecmisSatiri> GecmisSatirlari()
        => _gecmis
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
            .Select(r => new GecmisSatiri
            {
                Tarih = r.BaslangicZamani.ToString("dd.MM.yyyy"),
                Poliklinik = r.Doktor?.Poliklinik?.Ad ?? "-",
                Tani = r.MuayeneKaydi?.Tani ?? "-",
                Tedavi = r.MuayeneKaydi?.Tedavi ?? string.Empty
            })
            .ToList();

    private async Task OzetiHazirlaAsync()
    {
        try
        {
            string ozet = await _yapayZeka.HastaGecmisiOzetleAsync(_hasta, _gecmis);

            if (!IsDisposed)
                _ozetEtiketi.Text = ozet + "\n\nKaynak: " + _yapayZeka.Ad;
        }
        catch (Exception hata)
        {
            if (!IsDisposed)
                _ozetEtiketi.Text = "Özet hazırlanamadı: " + hata.Message;
        }
    }

    // ---------- Kaydetme ----------

    private void Kaydet()
    {
        _hataEtiketi.Text = string.Empty;

        if (string.IsNullOrWhiteSpace(_taniKutusu.Text))
        {
            _hataEtiketi.Text = "Tanı boş bırakılamaz.";
            _taniKutusu.Focus();
            return;
        }

        DialogResult cevap = XtraMessageBox.Show(
            this,
            "Muayene kaydedilsin ve randevu tamamlansın mı? Bu işlem geri alınamaz.",
            "Onay",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (cevap != DialogResult.Yes)
            return;

        try
        {
            _randevuServisi.MuayeneKaydet(
                _randevu.Id,
                _taniKutusu.Text,
                BosIseNull(_tedaviKutusu),
                BosIseNull(_receteKutusu),
                BosIseNull(_doktorNotuKutusu));

            DialogResult = DialogResult.OK;
        }
        catch (MediPlanHatasi hata)
        {
            _hataEtiketi.Text = hata.Message;
        }
        catch (Exception hata)
        {
            _hataEtiketi.Text = "Muayene kaydedilemedi: " + hata.Message;
        }
    }

    private static string? BosIseNull(MemoEdit kutu)
        => string.IsNullOrWhiteSpace(kutu.Text) ? null : kutu.Text.Trim();

    // ---------- Tablo satırı ----------

    /// <summary>Geçmiş muayeneler tablosunun satırı.</summary>
    public sealed class GecmisSatiri
    {
        public string Tarih { get; init; } = string.Empty;
        public string Poliklinik { get; init; } = string.Empty;
        public string Tani { get; init; } = string.Empty;
        public string Tedavi { get; init; } = string.Empty;
    }
}