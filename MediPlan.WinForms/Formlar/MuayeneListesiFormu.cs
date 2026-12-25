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

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Doktorun günlük hasta listesi. Doktor buradan bir randevu seçip muayene penceresini açar.
/// Servis, giriş yapan doktora sadece kendi randevularını verir.
/// </summary>
public class MuayeneListesiFormu : TemelSayfaFormu
{
    private readonly RandevuServisi _randevuServisi;
    private readonly Func<int, MuayeneFormu> _muayeneFormuUret;
    private readonly bool _muayeneYetkisiVar;

    private readonly DateEdit _tarihSecici = new();
    private readonly SimpleButton _oncekiGunDugmesi = new() { Text = "‹ Önceki" };
    private readonly SimpleButton _bugunDugmesi = new() { Text = "Bugün" };
    private readonly SimpleButton _sonrakiGunDugmesi = new() { Text = "Sonraki ›" };
    private readonly CheckEdit _sadeceBekleyenler = new();

    private readonly SimpleButton _muayeneDugmesi = new() { Text = "Muayene Et" };
    private readonly SimpleButton _yenileDugmesi = new() { Text = "Yenile" };

    private readonly GridControl _liste = new();
    private GridView _gorunum = null!;
    private readonly LabelControl _ozetEtiketi = new();

    private bool _yukleniyor;

    public MuayeneListesiFormu(
        RandevuServisi randevuServisi,
        OturumBilgisi oturum,
        Func<int, MuayeneFormu> muayeneFormuUret)
        : base("Muayene")
    {
        _randevuServisi = randevuServisi;
        _muayeneFormuUret = muayeneFormuUret;
        _muayeneYetkisiVar = oturum.YetkiVarMi(KullaniciRolu.Doktor);

        _yukleniyor = true;
        ArayuzuKur();
        _yukleniyor = false;

        ListeyiYukle();
    }

    public override void Yenile() => ListeyiYukle(SeciliSatir()?.Id);

    // ---------- Arayüz ----------

    private void ArayuzuKur()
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

        _sadeceBekleyenler.Properties.Caption = "Sadece bekleyen hastalar";
        _sadeceBekleyenler.Checked = true;
        _sadeceBekleyenler.CheckedChanged += (s, e) => ListeyiYukle();
        EditorBoyutlandir(_sadeceBekleyenler, 230);

        FlowLayoutPanel filtreler = AkisPaneliOlustur();
        filtreler.Controls.AddRange(new Control[]
        {
            _tarihSecici, _oncekiGunDugmesi, _bugunDugmesi, _sonrakiGunDugmesi, _sadeceBekleyenler
        });

        // İşlem satırı
        DugmeBoyutlandir(_muayeneDugmesi, 130);
        _muayeneDugmesi.Appearance.BackColor = Baslangic.TemaYoneticisi.AnaRenk;
        _muayeneDugmesi.Appearance.ForeColor = Color.White;
        _muayeneDugmesi.Appearance.Options.UseBackColor = true;
        _muayeneDugmesi.Appearance.Options.UseForeColor = true;
        _muayeneDugmesi.Click += (s, e) => MuayeneEt();

        DugmeBoyutlandir(_yenileDugmesi, 110);
        _yenileDugmesi.Click += (s, e) => Yenile();

        FlowLayoutPanel islemler = AkisPaneliOlustur();
        islemler.Controls.AddRange(new Control[] { _muayeneDugmesi, _yenileDugmesi });

        // Tablo
        _gorunum = new GridView(_liste);
        _liste.MainView = _gorunum;
        _liste.ViewCollection.AddRange(new BaseView[] { _gorunum });
        _liste.Dock = DockStyle.Fill;

        KolonEkle(nameof(MuayeneSatiri.Saat), "Saat", 110);
        KolonEkle(nameof(MuayeneSatiri.Hasta), "Hasta", 240);
        KolonEkle(nameof(MuayeneSatiri.Yas), "Yaş", 70);
        GridColumn durumKolonu = KolonEkle(nameof(MuayeneSatiri.DurumMetni), "Durum", 120);
        KolonEkle(nameof(MuayeneSatiri.Sikayet), "Şikayet", 400);

        _gorunum.OptionsBehavior.Editable = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.EnableAppearanceEvenRow = true;
        _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gorunum.FocusedRowChanged += (s, e) => DugmeleriGuncelle();

        // Satıra çift tıklayınca muayene açılır
        _gorunum.DoubleClick += (s, e) =>
        {
            var vurus = _gorunum.CalcHitInfo(_liste.PointToClient(MousePosition));
            if (vurus.InDataRow)
                MuayeneEt();
        };

        // Durum sütununu duruma göre renklendir
        _gorunum.RowCellStyle += (s, e) =>
        {
            if (e.Column != durumKolonu || _gorunum.GetRow(e.RowHandle) is not MuayeneSatiri satir)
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

        List<MuayeneSatiri> satirlar;
        try
        {
            IEnumerable<Randevu> randevular = _randevuServisi.Listele(gun, gun.AddDays(1));

            if (_sadeceBekleyenler.Checked)
                randevular = randevular.Where(r => Bekliyor(r.Durum));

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

    private static MuayeneSatiri SatiraDonustur(Randevu r) => new()
    {
        Id = r.Id,
        Saat = $"{r.BaslangicZamani:HH:mm} - {r.BitisZamani:HH:mm}",
        Hasta = r.Hasta?.TamAd ?? "-",
        Yas = r.Hasta?.Yas ?? 0,
        Durum = r.Durum,
        DurumMetni = r.Durum.TurkceMetin(),
        Sikayet = r.Sikayet ?? string.Empty
    };

    private static bool Bekliyor(RandevuDurumu durum)
        => durum is RandevuDurumu.Planlandi or RandevuDurumu.Geldi;

    private static string OzetMetni(List<MuayeneSatiri> satirlar)
    {
        if (satirlar.Count == 0)
            return "Bu gün için listelenecek randevu yok.";

        int bekleyen = satirlar.Count(s => Bekliyor(s.Durum));
        int tamamlanan = satirlar.Count(s => s.Durum == RandevuDurumu.Tamamlandi);

        return $"{satirlar.Count} randevu   •   Bekleyen: {bekleyen}   •   Tamamlanan: {tamamlanan}";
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

    private MuayeneSatiri? SeciliSatir() => _gorunum.GetFocusedRow() as MuayeneSatiri;

    private void DugmeleriGuncelle()
    {
        MuayeneSatiri? satir = SeciliSatir();
        _muayeneDugmesi.Enabled = _muayeneYetkisiVar && satir is not null && Bekliyor(satir.Durum);
    }

    private void MuayeneEt()
    {
        if (SeciliSatir() is not { } satir || !_muayeneYetkisiVar || !Bekliyor(satir.Durum))
            return;

        try
        {
            using MuayeneFormu pencere = _muayeneFormuUret(satir.Id);

            if (pencere.ShowDialog(this) == DialogResult.OK)
                ListeyiYukle();
        }
        catch (MediPlanHatasi hata)
        {
            XtraMessageBox.Show(this, hata.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(this, "Muayene açılamadı: " + hata.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---------- Tablo satırı ----------

    /// <summary>Tabloda gösterilecek düzleştirilmiş satır.</summary>
    public sealed class MuayeneSatiri
    {
        public int Id { get; init; }
        public string Saat { get; init; } = string.Empty;
        public string Hasta { get; init; } = string.Empty;
        public int Yas { get; init; }
        public RandevuDurumu Durum { get; init; }
        public string DurumMetni { get; init; } = string.Empty;
        public string Sikayet { get; init; } = string.Empty;
    }
}