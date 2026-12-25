using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using MediPlan.Domain.Yardimcilar;
using MediPlan.Services;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Günlük randevu listesi. Tarihe, doktora, duruma ve hasta adına göre süzülür.
/// Yönetici ve sekreter buradan yeni randevu verir ve randevunun durumunu (geldi, gelmedi, iptal) değiştirir.
/// </summary>
public class RandevuListesiFormu : TemelSayfaFormu
{
    private static readonly CultureInfo TurkceKultur = CultureInfo.GetCultureInfo("tr-TR");

    private readonly RandevuServisi _randevuServisi;
    private readonly DoktorServisi _doktorServisi;
    private readonly Func<YeniRandevuFormu> _yeniRandevuFormuUret;
    private readonly bool _duzenlemeYetkisiVar;

    // Filtre satırı
    private readonly DateEdit _tarihSecici = new();
    private readonly SimpleButton _oncekiGunDugmesi = new() { Text = "‹ Önceki" };
    private readonly SimpleButton _bugunDugmesi = new() { Text = "Bugün" };
    private readonly SimpleButton _sonrakiGunDugmesi = new() { Text = "Sonraki ›" };
    private readonly ComboBoxEdit _doktorSecici = new();
    private readonly ComboBoxEdit _durumSecici = new();
    private readonly TextEdit _aramaKutusu = new();

    // İşlem satırı
    private readonly SimpleButton _yeniRandevuDugmesi = new() { Text = "Yeni Randevu" };
    private readonly SimpleButton _geldiDugmesi = new() { Text = "Geldi" };
    private readonly SimpleButton _gelmediDugmesi = new() { Text = "Gelmedi" };
    private readonly SimpleButton _iptalDugmesi = new() { Text = "İptal Et" };
    private readonly SimpleButton _yenileDugmesi = new() { Text = "Yenile" };

    private readonly GridControl _liste = new();
    private GridView _gorunum = null!;
    private readonly LabelControl _ozetEtiketi = new();

    // Ekran kurulurken filtre olaylarının boşuna veritabanına gitmesini engeller
    private bool _yukleniyor;

    public RandevuListesiFormu(
        RandevuServisi randevuServisi,
        DoktorServisi doktorServisi,
        OturumBilgisi oturum,
        Func<YeniRandevuFormu> yeniRandevuFormuUret)
        : base("Randevular")
    {
        _randevuServisi = randevuServisi;
        _doktorServisi = doktorServisi;
        _yeniRandevuFormuUret = yeniRandevuFormuUret;
        _duzenlemeYetkisiVar = oturum.YetkiVarMi(KullaniciRolu.Yonetici, KullaniciRolu.Sekreter);

        _yukleniyor = true;
        ArayuzuKur(oturum.DoktorMu);
        SecicileriDoldur();
        _yukleniyor = false;

        ListeyiYukle();
    }

    public override void Yenile() => ListeyiYukle(SeciliSatir()?.Id);

    // ---------- Arayüz ----------

    private void ArayuzuKur(bool doktorMu)
    {
        // Filtre satırı
        _tarihSecici.DateTime = DateTime.Today;
        _tarihSecici.Properties.ShowClear = false;
        _tarihSecici.EditValueChanged += (s, e) => ListeyiYukle();
        EditorBoyutlandir(_tarihSecici, 140);

        DugmeBoyutlandir(_oncekiGunDugmesi, 90);
        DugmeBoyutlandir(_bugunDugmesi, 80);
        DugmeBoyutlandir(_sonrakiGunDugmesi, 90);
        _oncekiGunDugmesi.Click += (s, e) => GunuKaydir(-1);
        _bugunDugmesi.Click += (s, e) => _tarihSecici.DateTime = DateTime.Today;
        _sonrakiGunDugmesi.Click += (s, e) => GunuKaydir(1);

        _doktorSecici.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _doktorSecici.SelectedIndexChanged += (s, e) => ListeyiYukle();
        EditorBoyutlandir(_doktorSecici, 280);
        _doktorSecici.Visible = !doktorMu;   // doktor zaten sadece kendi randevularını görür

        _durumSecici.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _durumSecici.SelectedIndexChanged += (s, e) => ListeyiYukle();
        EditorBoyutlandir(_durumSecici, 170);

        _aramaKutusu.Properties.NullValuePrompt = "Hasta adı ara...";
        _aramaKutusu.Properties.NullValuePromptShowForEmptyValue = true;
        _aramaKutusu.TextChanged += (s, e) => ListeyiYukle();
        EditorBoyutlandir(_aramaKutusu, 240);

        FlowLayoutPanel filtreler = AkisPaneliOlustur();
        filtreler.Controls.AddRange(new Control[]
        {
            _tarihSecici, _oncekiGunDugmesi, _bugunDugmesi, _sonrakiGunDugmesi,
            _doktorSecici, _durumSecici, _aramaKutusu
        });

        // İşlem satırı
        DugmeBoyutlandir(_yeniRandevuDugmesi, 130);
        _yeniRandevuDugmesi.Appearance.BackColor = Baslangic.TemaYoneticisi.AnaRenk;
        _yeniRandevuDugmesi.Appearance.ForeColor = Color.White;
        _yeniRandevuDugmesi.Appearance.Options.UseBackColor = true;
        _yeniRandevuDugmesi.Appearance.Options.UseForeColor = true;
        _yeniRandevuDugmesi.Enabled = _duzenlemeYetkisiVar;
        _yeniRandevuDugmesi.Click += (s, e) => YeniRandevuAc();

        DugmeBoyutlandir(_geldiDugmesi, 110);
        _geldiDugmesi.Click += (s, e) => DurumuDegistir(RandevuDurumu.Geldi, null);

        DugmeBoyutlandir(_gelmediDugmesi, 110);
        _gelmediDugmesi.Click += (s, e) => DurumuDegistir(
            RandevuDurumu.Gelmedi, "Hasta randevuya gelmedi olarak işaretlensin mi?");

        DugmeBoyutlandir(_iptalDugmesi, 110);
        _iptalDugmesi.Click += (s, e) => DurumuDegistir(
            RandevuDurumu.IptalEdildi, "Seçili randevu iptal edilsin mi?");

        DugmeBoyutlandir(_yenileDugmesi, 110);
        _yenileDugmesi.Click += (s, e) => Yenile();

        FlowLayoutPanel islemler = AkisPaneliOlustur();
        islemler.Controls.AddRange(new Control[]
        {
            _yeniRandevuDugmesi, _geldiDugmesi, _gelmediDugmesi, _iptalDugmesi, _yenileDugmesi
        });

        // Tablo
        _gorunum = new GridView(_liste);
        _liste.MainView = _gorunum;
        _liste.ViewCollection.AddRange(new BaseView[] { _gorunum });
        _liste.Dock = DockStyle.Fill;

        KolonEkle(nameof(RandevuSatiri.Saat), "Saat", 110);
        KolonEkle(nameof(RandevuSatiri.Hasta), "Hasta", 220);
        KolonEkle(nameof(RandevuSatiri.Doktor), "Doktor", 220);
        KolonEkle(nameof(RandevuSatiri.Poliklinik), "Poliklinik", 170);
        GridColumn durumKolonu = KolonEkle(nameof(RandevuSatiri.DurumMetni), "Durum", 120);
        KolonEkle(nameof(RandevuSatiri.Sikayet), "Şikayet", 320);

        _gorunum.OptionsBehavior.Editable = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.EnableAppearanceEvenRow = true;
        _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gorunum.FocusedRowChanged += (s, e) => DugmeleriGuncelle();

        // Durum sütununu duruma göre renklendir
        _gorunum.RowCellStyle += (s, e) =>
        {
            if (e.Column != durumKolonu || _gorunum.GetRow(e.RowHandle) is not RandevuSatiri satir)
                return;

            Color renk = DurumRengi(satir.Durum);
            if (renk.IsEmpty)
                return;

            e.Appearance.ForeColor = renk;
            e.Appearance.FontStyleDelta = FontStyle.Bold;
        };

        _ozetEtiketi.Margin = new Padding(0, LogicalToDeviceUnits(8), 0, 0);

        // Yerleşim
        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent,
            Padding = new Padding(LogicalToDeviceUnits(10))
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.Controls.Add(filtreler, 0, 0);
        kok.Controls.Add(islemler, 0, 1);
        kok.Controls.Add(_liste, 0, 2);
        kok.Controls.Add(_ozetEtiketi, 0, 3);

        Controls.Add(kok);
    }

    private void SecicileriDoldur()
    {
        _doktorSecici.Properties.Items.Add(new DoktorSecenegi(null, "Tüm doktorlar"));
        foreach (Doktor doktor in _doktorServisi.Listele())
        {
            string poliklinik = doktor.Poliklinik?.Ad ?? "-";
            _doktorSecici.Properties.Items.Add(
                new DoktorSecenegi(doktor.Id, $"{doktor.Unvan} {doktor.TamAd} – {poliklinik}"));
        }
        _doktorSecici.SelectedIndex = 0;

        _durumSecici.Properties.Items.Add(new DurumSecenegi(null, "Tüm durumlar"));
        foreach (RandevuDurumu durum in Enum.GetValues<RandevuDurumu>())
            _durumSecici.Properties.Items.Add(new DurumSecenegi(durum, durum.TurkceMetin()));
        _durumSecici.SelectedIndex = 0;
    }

    private FlowLayoutPanel AkisPaneliOlustur() => new()
    {
        Dock = DockStyle.Fill,
        AutoSize = true,
        WrapContents = true,
        BackColor = Color.Transparent,
        Margin = new Padding(0)
    };

    private void EditorBoyutlandir(BaseEdit editor, int genislik)
    {
        editor.Properties.AutoHeight = false;
        editor.Size = new Size(LogicalToDeviceUnits(genislik), LogicalToDeviceUnits(34));
        editor.Margin = new Padding(0, 0, LogicalToDeviceUnits(8), LogicalToDeviceUnits(8));
    }

    private void DugmeBoyutlandir(SimpleButton dugme, int genislik)
    {
        dugme.Size = new Size(LogicalToDeviceUnits(genislik), LogicalToDeviceUnits(34));
        dugme.Margin = new Padding(0, 0, LogicalToDeviceUnits(8), LogicalToDeviceUnits(8));
    }

    private GridColumn KolonEkle(string alanAdi, string baslik, int genislik)
    {
        GridColumn kolon = _gorunum.Columns.AddField(alanAdi);
        kolon.Caption = baslik;
        kolon.Width = LogicalToDeviceUnits(genislik);
        kolon.Visible = true;
        return kolon;
    }

    // ---------- Veri ----------

    private void ListeyiYukle(int? seciliRandevuId = null)
    {
        if (_yukleniyor)
            return;

        DateTime gun = SeciliGun();
        int? doktorId = (_doktorSecici.SelectedItem as DoktorSecenegi)?.Id;
        RandevuDurumu? durum = (_durumSecici.SelectedItem as DurumSecenegi)?.Durum;
        string arama = _aramaKutusu.Text.Trim();

        List<RandevuSatiri> satirlar;
        try
        {
            IEnumerable<Randevu> randevular = _randevuServisi.Listele(gun, gun.AddDays(1), doktorId);

            if (durum.HasValue)
                randevular = randevular.Where(r => r.Durum == durum.Value);

            if (arama.Length > 0)
                randevular = randevular.Where(r => r.Hasta is not null && TurkceIcerir(r.Hasta.TamAd, arama));

            satirlar = randevular.Select(SatiraDonustur).ToList();
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(this, "Randevular yüklenemedi: " + hata.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        _liste.DataSource = satirlar;

        if (seciliRandevuId.HasValue)
        {
            int sira = satirlar.FindIndex(s => s.Id == seciliRandevuId.Value);
            if (sira >= 0)
                _gorunum.FocusedRowHandle = _gorunum.GetRowHandle(sira);
        }

        _ozetEtiketi.Text = OzetMetni(satirlar);
        DugmeleriGuncelle();
    }

    private static RandevuSatiri SatiraDonustur(Randevu r) => new()
    {
        Id = r.Id,
        Saat = $"{r.BaslangicZamani:HH:mm} - {r.BitisZamani:HH:mm}",
        Hasta = r.Hasta?.TamAd ?? "-",
        Doktor = r.Doktor is null ? "-" : $"{r.Doktor.Unvan} {r.Doktor.TamAd}",
        Poliklinik = r.Doktor?.Poliklinik?.Ad ?? "-",
        Durum = r.Durum,
        DurumMetni = r.Durum.TurkceMetin(),
        Sikayet = r.Sikayet ?? string.Empty
    };

    private static bool TurkceIcerir(string metin, string aranan)
        => TurkceKultur.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase) >= 0;

    private static string OzetMetni(List<RandevuSatiri> satirlar)
    {
        if (satirlar.Count == 0)
            return "Seçilen filtrelere uygun randevu bulunamadı.";

        int Say(params RandevuDurumu[] durumlar) => satirlar.Count(s => durumlar.Contains(s.Durum));

        return $"{satirlar.Count} randevu   •   Planlandı: {Say(RandevuDurumu.Planlandi)}"
             + $"   •   Geldi: {Say(RandevuDurumu.Geldi)}"
             + $"   •   Tamamlandı: {Say(RandevuDurumu.Tamamlandi)}"
             + $"   •   İptal / Gelmedi: {Say(RandevuDurumu.IptalEdildi, RandevuDurumu.Gelmedi)}";
    }

    private static Color DurumRengi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Geldi => Baslangic.TemaYoneticisi.AnaRenk,
        RandevuDurumu.Tamamlandi => Color.FromArgb(22, 163, 74),
        RandevuDurumu.IptalEdildi => Color.FromArgb(220, 38, 38),
        RandevuDurumu.Gelmedi => Color.FromArgb(217, 119, 6),
        _ => Color.Empty
    };

    // ---------- İşlemler ----------

    private DateTime SeciliGun()
        => _tarihSecici.DateTime == DateTime.MinValue ? DateTime.Today : _tarihSecici.DateTime.Date;

    private void GunuKaydir(int gun) => _tarihSecici.DateTime = SeciliGun().AddDays(gun);

    private RandevuSatiri? SeciliSatir() => _gorunum.GetFocusedRow() as RandevuSatiri;

    private void DugmeleriGuncelle()
    {
        RandevuSatiri? satir = SeciliSatir();
        bool planlandi = satir?.Durum == RandevuDurumu.Planlandi;
        bool geldi = satir?.Durum == RandevuDurumu.Geldi;

        _geldiDugmesi.Enabled = _duzenlemeYetkisiVar && planlandi;
        _gelmediDugmesi.Enabled = _duzenlemeYetkisiVar && planlandi;
        _iptalDugmesi.Enabled = _duzenlemeYetkisiVar && (planlandi || geldi);
    }

    private void YeniRandevuAc()
    {
        using YeniRandevuFormu pencere = _yeniRandevuFormuUret();

        if (pencere.ShowDialog(this) != DialogResult.OK || pencere.OlusturulanRandevu is not { } randevu)
            return;

        // Yeni randevunun günü açılsın ve hiçbir filtre onu gizlemesin
        _yukleniyor = true;
        _tarihSecici.DateTime = randevu.BaslangicZamani.Date;
        _doktorSecici.SelectedIndex = 0;
        _durumSecici.SelectedIndex = 0;
        _aramaKutusu.Text = string.Empty;
        _yukleniyor = false;

        ListeyiYukle(randevu.Id);
    }

    private void DurumuDegistir(RandevuDurumu yeniDurum, string? onayMetni)
    {
        if (SeciliSatir() is not { } satir)
            return;

        if (onayMetni is not null &&
            XtraMessageBox.Show(this, onayMetni, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                != DialogResult.Yes)
            return;

        try
        {
            _randevuServisi.DurumDegistir(satir.Id, yeniDurum);
            ListeyiYukle(satir.Id);
        }
        catch (MediPlanHatasi hata)
        {
            XtraMessageBox.Show(this, hata.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(this, "Beklenmeyen bir hata oluştu: " + hata.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---------- Yardımcı tipler ----------

    /// <summary>Tabloda gösterilecek düzleştirilmiş satır (iç içe nesneler yerine hazır metinler).</summary>
    public sealed class RandevuSatiri
    {
        public int Id { get; init; }
        public string Saat { get; init; } = string.Empty;
        public string Hasta { get; init; } = string.Empty;
        public string Doktor { get; init; } = string.Empty;
        public string Poliklinik { get; init; } = string.Empty;
        public RandevuDurumu Durum { get; init; }
        public string DurumMetni { get; init; } = string.Empty;
        public string Sikayet { get; init; } = string.Empty;
    }

    private sealed record DoktorSecenegi(int? Id, string Metin)
    {
        public override string ToString() => Metin;
    }

    private sealed record DurumSecenegi(RandevuDurumu? Durum, string Metin)
    {
        public override string ToString() => Metin;
    }
}