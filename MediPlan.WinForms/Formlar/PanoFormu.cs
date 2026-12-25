using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using MediPlan.Services;
using ChartControl = DevExpress.XtraCharts.ChartControl;
using ChartTitle = DevExpress.XtraCharts.ChartTitle;
using Series = DevExpress.XtraCharts.Series;
using SeriesPoint = DevExpress.XtraCharts.SeriesPoint;
using ViewType = DevExpress.XtraCharts.ViewType;
using XYDiagram = DevExpress.XtraCharts.XYDiagram;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Açılış paneli: özet kartları ve grafikler. Rakamları IstatistikServisi hesaplar.
/// </summary>
public class PanoFormu : TemelSayfaFormu
{
    private readonly IstatistikServisi _istatistikServisi;

    private readonly LabelControl _guncellemeEtiketi = new();
    private readonly LabelControl _bugunDegeri = new();
    private readonly LabelControl _bekleyenDegeri = new();
    private readonly LabelControl _hastaDegeri = new();
    private readonly LabelControl _doktorDegeri = new();
    private readonly LabelControl _gelmemeDegeri = new();
    private readonly TableLayoutPanel _grafikAlani = new();

    // AnaPencere ekranı parametresiz açabilsin diye servis burada hazır alınır.
    public PanoFormu() : this(Baslangic.UygulamaHizmetleri.Al<IstatistikServisi>())
    {
    }

    public PanoFormu(IstatistikServisi istatistikServisi) : base("Panel")
    {
        _istatistikServisi = istatistikServisi;

        ArayuzuKur();
        Yenile();
    }

    public override void Yenile()
    {
        PanoOzeti ozet;
        try
        {
            ozet = _istatistikServisi.PanoOzetiGetir();
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(this, "Panel verileri yüklenemedi: " + hata.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        _bugunDegeri.Text = ozet.BugunkuRandevuSayisi.ToString();
        _bekleyenDegeri.Text = ozet.BekleyenRandevuSayisi.ToString();
        _hastaDegeri.Text = ozet.ToplamHastaSayisi.ToString();
        _doktorDegeri.Text = ozet.AktifDoktorSayisi.ToString();
        _gelmemeDegeri.Text = $"%{ozet.GelmemeOrani:0.#}";
        _guncellemeEtiketi.Text = $"Son güncelleme: {DateTime.Now:HH:mm:ss}   •   F5 ile yenilenir";

        GrafikleriYenile(ozet);
    }

    // ---------- Arayüz ----------

    private void ArayuzuKur()
    {
        var baslik = new LabelControl
        {
            Text = "Genel Bakış",
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Fill
        };
        baslik.Appearance.Font = new Font(Font.FontFamily, 16F, FontStyle.Bold);
        baslik.Appearance.Options.UseFont = true;
        baslik.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _guncellemeEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        _guncellemeEtiketi.Dock = DockStyle.Fill;
        _guncellemeEtiketi.Appearance.ForeColor = Color.Gray;
        _guncellemeEtiketi.Appearance.Options.UseForeColor = true;
        _guncellemeEtiketi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;

        // Özet kartları
        var kartlar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(10))
        };
        for (int i = 0; i < 5; i++)
            kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        kartlar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        kartlar.Controls.Add(KartOlustur("Bugünkü randevu", _bugunDegeri), 0, 0);
        kartlar.Controls.Add(KartOlustur("Bekleyen (bugün)", _bekleyenDegeri), 1, 0);
        kartlar.Controls.Add(KartOlustur("Kayıtlı hasta", _hastaDegeri), 2, 0);
        kartlar.Controls.Add(KartOlustur("Aktif doktor", _doktorDegeri), 3, 0);
        kartlar.Controls.Add(KartOlustur("Gelmeme oranı (30 gün)", _gelmemeDegeri), 4, 0);

        // Grafik alanı: üç sütun
        _grafikAlani.Dock = DockStyle.Fill;
        _grafikAlani.ColumnCount = 3;
        _grafikAlani.RowCount = 1;
        _grafikAlani.BackColor = Color.Transparent;
        _grafikAlani.Margin = new Padding(0);
        _grafikAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        _grafikAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        _grafikAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        _grafikAlani.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Ana yerleşim
        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent,
            Padding = new Padding(LogicalToDeviceUnits(16))
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(40)));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(26)));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(130)));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.Controls.Add(baslik, 0, 0);
        kok.Controls.Add(_guncellemeEtiketi, 0, 1);
        kok.Controls.Add(kartlar, 0, 2);
        kok.Controls.Add(_grafikAlani, 0, 3);

        Controls.Add(kok);
    }

    private PanelControl KartOlustur(string aciklamaMetni, LabelControl degerEtiketi)
    {
        degerEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        degerEtiketi.Dock = DockStyle.Fill;
        degerEtiketi.Text = "-";
        degerEtiketi.Appearance.Font = new Font(Font.FontFamily, 26F, FontStyle.Bold);
        degerEtiketi.Appearance.ForeColor = Baslangic.TemaYoneticisi.AnaRenk;
        degerEtiketi.Appearance.Options.UseFont = true;
        degerEtiketi.Appearance.Options.UseForeColor = true;
        degerEtiketi.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        degerEtiketi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        var aciklama = new LabelControl
        {
            Text = aciklamaMetni,
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Fill
        };
        aciklama.Appearance.ForeColor = Color.Gray;
        aciklama.Appearance.Options.UseForeColor = true;
        aciklama.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        aciklama.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;

        var icerik = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
        icerik.Controls.Add(degerEtiketi, 0, 0);
        icerik.Controls.Add(aciklama, 0, 1);

        var kart = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, LogicalToDeviceUnits(10), 0)
        };
        kart.Controls.Add(icerik);
        return kart;
    }

    // ---------- Grafikler ----------

    private void GrafikleriYenile(PanoOzeti ozet)
    {
        // Eski grafikleri temizleyip güncel veriyle yenilerini kuruyoruz.
        List<Control> eskiler = _grafikAlani.Controls.Cast<Control>().ToList();
        _grafikAlani.Controls.Clear();
        foreach (Control eski in eskiler)
            eski.Dispose();

        _grafikAlani.Controls.Add(
            GrafikOlustur("Günlük randevular", ViewType.Bar, ozet.GunlukRandevular, legendGoster: false, yatay: false), 0, 0);
        _grafikAlani.Controls.Add(
            GrafikOlustur("Poliklinik dağılımı (30 gün)", ViewType.Bar, ozet.PoliklinikDagilimi, legendGoster: false, yatay: true), 1, 0);
        _grafikAlani.Controls.Add(
            GrafikOlustur("Randevu durumları (30 gün)", ViewType.Doughnut, ozet.DurumDagilimi, legendGoster: true, yatay: false), 2, 0);
    }

    private ChartControl GrafikOlustur(
        string baslik, ViewType tur, IEnumerable<GrafikNoktasi> noktalar, bool legendGoster, bool yatay)
    {
        var grafik = new ChartControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, LogicalToDeviceUnits(10), 0)
        };

        var seri = new Series(baslik, tur);
        foreach (GrafikNoktasi nokta in noktalar)
            seri.Points.Add(new SeriesPoint(nokta.Etiket, nokta.Deger));

        grafik.Series.Add(seri);
        grafik.Titles.Add(new ChartTitle { Text = baslik });
        grafik.Legend.Visibility = legendGoster
            ? DevExpress.Utils.DefaultBoolean.True
            : DevExpress.Utils.DefaultBoolean.False;

        if (tur == ViewType.Bar)
        {
            seri.View.Color = Baslangic.TemaYoneticisi.AnaRenk;
            seri.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;

            if (yatay && grafik.Diagram is XYDiagram diyagram)
            {
                diyagram.Rotated = true;
                diyagram.AxisX.Reverse = true;
            }
        }
        else
        {
            seri.Label.TextPattern = "{A}: {V}";
        }

        return grafik;
    }
}