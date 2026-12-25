using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using MediPlan.Domain.Yardimcilar;
using MediPlan.Services;
using MediPlan.WinForms.Baslangic;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Hasta listesi ekranı: arama kutusu, hastaların tablosu ve Yeni / Düzenle / Sil düğmeleri.
/// Doktor rolündeki kullanıcı listeyi görür ama değiştiremez.
/// </summary>
public class HastaListesiFormu : TemelSayfaFormu
{
    private readonly HastaServisi _hastaServisi;
    private readonly bool _duzenlemeYetkisiVar;

    private readonly TextEdit _aramaKutusu = new();
    private readonly GridControl _tablo = new();
    private readonly GridView _gorunum;
    private readonly LabelControl _sayacEtiketi = new();
    private readonly SimpleButton _yeniDugmesi = new();
    private readonly SimpleButton _duzenleDugmesi = new();
    private readonly SimpleButton _silDugmesi = new();
    private readonly SimpleButton _yenileDugmesi = new();

    public HastaListesiFormu(HastaServisi hastaServisi, OturumBilgisi oturum) : base("Hastalar")
    {
        _hastaServisi = hastaServisi;
        _duzenlemeYetkisiVar = oturum.YetkiVarMi(KullaniciRolu.Yonetici, KullaniciRolu.Sekreter);
        _gorunum = new GridView(_tablo);

        ArayuzuOlustur();
        Load += (_, _) => ListeyiYukle();
    }

    /// <summary>
    /// Ana penceredeki "Yenile" komutu çağrılınca bu ekran kendi verisini yeniden yükler.
    /// </summary>
    public override void Yenile() => ListeyiYukle();

    private void ArayuzuOlustur()
    {
        SuspendLayout();

        // Üç satır: üstte arama ve düğmeler, ortada tablo, altta hasta sayısı.
        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(LogicalToDeviceUnits(12)),
            BackColor = Color.Transparent,
            ColumnCount = 1,
            RowCount = 3
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _sayacEtiketi.Margin = new Padding(0, LogicalToDeviceUnits(8), 0, 0);
        _sayacEtiketi.Appearance.ForeColor = Color.Gray;
        _sayacEtiketi.Appearance.Options.UseForeColor = true;

        kok.Controls.Add(UstCubuguOlustur(), 0, 0);
        kok.Controls.Add(TabloyuOlustur(), 0, 1);
        kok.Controls.Add(_sayacEtiketi, 0, 2);

        Controls.Add(kok);

        ResumeLayout(false);
        PerformLayout();
    }

    private Control UstCubuguOlustur()
    {
        var cubuk = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            BackColor = Color.Transparent,
            ColumnCount = 5,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(10))
        };
        cubuk.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++)
            cubuk.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _aramaKutusu.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _aramaKutusu.Margin = new Padding(0, 0, LogicalToDeviceUnits(12), 0);
        _aramaKutusu.Properties.NullValuePrompt = "Ad, TC kimlik no veya telefon ile ara...";
        _aramaKutusu.Properties.NullValuePromptShowForEmptyValue = true;
        _aramaKutusu.TextChanged += (_, _) => ListeyiYukle(); // yazdıkça liste süzülür

        DugmeHazirla(_yeniDugmesi, "Yeni Hasta", Yeni, anaRenk: true);
        DugmeHazirla(_duzenleDugmesi, "Düzenle", Duzenle);
        DugmeHazirla(_silDugmesi, "Sil", Sil);
        DugmeHazirla(_yenileDugmesi, "Yenile", ListeyiYukle);

        // Doktor rolü sadece görüntüleyebilir. Yetki kontrolü ayrıca serviste de yapılıyor.
        _yeniDugmesi.Enabled = _duzenlemeYetkisiVar;
        _duzenleDugmesi.Enabled = _duzenlemeYetkisiVar;
        _silDugmesi.Enabled = _duzenlemeYetkisiVar;

        cubuk.Controls.Add(_aramaKutusu, 0, 0);
        cubuk.Controls.Add(_yeniDugmesi, 1, 0);
        cubuk.Controls.Add(_duzenleDugmesi, 2, 0);
        cubuk.Controls.Add(_silDugmesi, 3, 0);
        cubuk.Controls.Add(_yenileDugmesi, 4, 0);
        return cubuk;
    }

    private void DugmeHazirla(SimpleButton dugme, string metin, Action tiklaninca, bool anaRenk = false)
    {
        dugme.Text = metin;
        dugme.Size = new Size(LogicalToDeviceUnits(100), LogicalToDeviceUnits(32));
        dugme.Margin = new Padding(0, 0, LogicalToDeviceUnits(8), 0);

        if (anaRenk)
        {
            dugme.Appearance.BackColor = TemaYoneticisi.AnaRenk;
            dugme.Appearance.ForeColor = Color.White;
            dugme.Appearance.Options.UseBackColor = true;
            dugme.Appearance.Options.UseForeColor = true;
        }

        dugme.Click += (_, _) => tiklaninca();
    }

    private Control TabloyuOlustur()
    {
        _tablo.Dock = DockStyle.Fill;
        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);

        _gorunum.OptionsBehavior.AutoPopulateColumns = false;
        _gorunum.OptionsBehavior.Editable = false; // tablo sadece gösterir, düzenleme ayrı pencerede
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.EnableAppearanceEvenRow = true; // satırlar bir koyu bir açık
        _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;

        SutunEkle(nameof(Hasta.TamAd), "Ad Soyad", 200);
        SutunEkle(nameof(Hasta.TcKimlikNo), "TC Kimlik No", 130);
        SutunEkle(nameof(Hasta.Yas), "Yaş", 60);
        SutunEkle(nameof(Hasta.Cinsiyet), "Cinsiyet", 90);
        SutunEkle(nameof(Hasta.Telefon), "Telefon", 130);
        SutunEkle(nameof(Hasta.KanGrubu), "Kan Grubu", 90);

        // Cinsiyet veritabanında Kadin/Erkek diye tutulur, ekranda Türkçe karakterli gösterilir.
        _gorunum.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(Hasta.Cinsiyet) && e.Value is Cinsiyet cinsiyet)
                e.DisplayText = cinsiyet.TurkceMetin();
        };

        // Satıra çift tıklayınca düzenleme penceresi açılır.
        _gorunum.DoubleClick += (_, _) =>
        {
            var tiklanan = _gorunum.CalcHitInfo(_tablo.PointToClient(MousePosition));
            if (tiklanan.InRow && _duzenlemeYetkisiVar)
                Duzenle();
        };

        return _tablo;
    }

    private void SutunEkle(string alanAdi, string baslik, int genislik)
    {
        var sutun = _gorunum.Columns.AddField(alanAdi);
        sutun.Caption = baslik;
        sutun.Visible = true;
        sutun.Width = LogicalToDeviceUnits(genislik);
    }

    private void ListeyiYukle()
    {
        try
        {
            var hastalar = _hastaServisi.Ara(_aramaKutusu.Text);
            _tablo.DataSource = hastalar;
            _sayacEtiketi.Text = $"{hastalar.Count} hasta listeleniyor";
        }
        catch (Exception hata)
        {
            HataGoster("Hastalar yüklenemedi: " + hata.Message);
        }
    }

    private Hasta? SeciliHastayiAl()
    {
        var hasta = _gorunum.GetFocusedRow() as Hasta;
        if (hasta is null)
        {
            XtraMessageBox.Show(
                this, "Önce listeden bir hasta seçin.", "MediPlan",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        return hasta;
    }

    private void Yeni()
    {
        using var pencere = new HastaFormu(_hastaServisi);
        if (pencere.ShowDialog(this) == DialogResult.OK)
            ListeyiYukle();
    }

    private void Duzenle()
    {
        var secili = SeciliHastayiAl();
        if (secili is null)
            return;

        try
        {
            // Tablodaki nesneyi değil, veritabanından taze bir kopyayı düzenleriz.
            var guncel = _hastaServisi.Getir(secili.Id);
            using var pencere = new HastaFormu(_hastaServisi, guncel);
            if (pencere.ShowDialog(this) == DialogResult.OK)
                ListeyiYukle();
        }
        catch (MediPlanHatasi hata)
        {
            HataGoster(hata.Message);
        }
    }

    private void Sil()
    {
        var secili = SeciliHastayiAl();
        if (secili is null)
            return;

        var cevap = XtraMessageBox.Show(
            this, $"{secili.TamAd} adlı hasta silinsin mi?", "Hasta Sil",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (cevap != DialogResult.Yes)
            return;

        try
        {
            _hastaServisi.Sil(secili.Id);
            ListeyiYukle();
        }
        catch (MediPlanHatasi hata)
        {
            HataGoster(hata.Message);
        }
    }

    private void HataGoster(string mesaj)
        => XtraMessageBox.Show(this, mesaj, "MediPlan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}