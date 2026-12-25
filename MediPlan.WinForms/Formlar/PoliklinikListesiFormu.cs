using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using MediPlan.Services;
using MediPlan.WinForms.Baslangic;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Poliklinik listesi (sadece Yönetici). Ekleme, düzenleme ve silme buradan yapılır.
/// </summary>
public class PoliklinikListesiFormu : TemelSayfaFormu
{
    private readonly PoliklinikServisi _poliklinikServisi;
    private readonly DoktorServisi _doktorServisi;

    private readonly GridControl _liste = new();
    private readonly GridView _gorunum;
    private readonly LabelControl _ozet = new();
    private GridColumn _idSutunu = null!;
    private SimpleButton _duzenleDugmesi = null!;
    private SimpleButton _silDugmesi = null!;

    public PoliklinikListesiFormu()
        : this(UygulamaHizmetleri.Al<PoliklinikServisi>(), UygulamaHizmetleri.Al<DoktorServisi>())
    {
    }

    public PoliklinikListesiFormu(PoliklinikServisi poliklinikServisi, DoktorServisi doktorServisi)
        : base("Poliklinikler")
    {
        _poliklinikServisi = poliklinikServisi;
        _doktorServisi = doktorServisi;
        _gorunum = new GridView(_liste);

        ArayuzuKur();
        Load += (_, _) => Yenile();
    }

    private void ArayuzuKur()
    {
        _liste.MainView = _gorunum;
        _liste.ViewCollection.AddRange(new BaseView[] { _gorunum });
        _liste.Dock = DockStyle.Fill;

        _gorunum.OptionsBehavior.Editable = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.ColumnAutoWidth = true;
        _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gorunum.FocusRectStyle = DrawFocusRectStyle.RowFullFocus;

        // Numara sütunu görünmez; sadece satırı bulmak için kullanılır.
        _idSutunu = _gorunum.Columns.AddField(nameof(PoliklinikSatiri.Id));
        Sutun(nameof(PoliklinikSatiri.Ad), "Poliklinik", 0, 220);
        Sutun(nameof(PoliklinikSatiri.Aciklama), "Açıklama", 1, 520);
        GridColumn doktorSutunu = Sutun(nameof(PoliklinikSatiri.DoktorSayisi), "Doktor sayısı", 2, 110);
        doktorSutunu.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        doktorSutunu.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;

        var arac = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(10))
        };
        _duzenleDugmesi = Dugme("Düzenle", Duzenle);
        _silDugmesi = Dugme("Sil", Sil);
        arac.Controls.Add(Dugme("Yeni poliklinik", Ekle, ana: true));
        arac.Controls.Add(_duzenleDugmesi);
        arac.Controls.Add(_silDugmesi);
        arac.Controls.Add(Dugme("Yenile", Yenile));

        _ozet.Margin = new Padding(0, LogicalToDeviceUnits(8), 0, 0);

        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(LogicalToDeviceUnits(12)),
            BackColor = Color.Transparent
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.Controls.Add(arac, 0, 0);
        kok.Controls.Add(_liste, 0, 1);
        kok.Controls.Add(_ozet, 0, 2);
        Controls.Add(kok);

        _gorunum.FocusedRowChanged += (_, _) => DugmeleriGuncelle();
        _gorunum.DoubleClick += (_, _) =>
        {
            var tiklanan = _gorunum.CalcHitInfo(_liste.PointToClient(MousePosition));
            if (tiklanan.InRow)
                Duzenle();
        };
    }

    private GridColumn Sutun(string alan, string baslik, int sira, int genislik)
    {
        GridColumn sutun = _gorunum.Columns.AddField(alan);
        sutun.Caption = baslik;
        sutun.Visible = true;
        sutun.VisibleIndex = sira;
        sutun.Width = genislik;
        return sutun;
    }

    private SimpleButton Dugme(string metin, Action tikla, bool ana = false)
    {
        var dugme = new SimpleButton
        {
            Text = metin,
            Size = new Size(LogicalToDeviceUnits(ana ? 140 : 100), LogicalToDeviceUnits(34)),
            Margin = new Padding(0, 0, LogicalToDeviceUnits(8), 0)
        };

        if (ana)
        {
            dugme.Appearance.BackColor = TemaYoneticisi.AnaRenk;
            dugme.Appearance.ForeColor = Color.White;
            dugme.Appearance.Options.UseBackColor = true;
            dugme.Appearance.Options.UseForeColor = true;
        }

        dugme.Click += (_, _) => tikla();
        return dugme;
    }

    public override void Yenile() => Yukle(SecilenSatir()?.Id);

    private void Yukle(int? seciliId)
    {
        CultureInfo turkce = CultureInfo.GetCultureInfo("tr-TR");

        Dictionary<int, int> doktorSayilari = _doktorServisi.Listele()
            .GroupBy(d => d.PoliklinikId)
            .ToDictionary(g => g.Key, g => g.Count());

        // Türkçe harf sırası (İ, Ç, Ş...) bellekte yapılır; SQLite bunu doğru sıralamaz.
        List<PoliklinikSatiri> satirlar = _poliklinikServisi.Listele()
            .OrderBy(p => p.Ad, StringComparer.Create(turkce, ignoreCase: true))
            .Select(p => new PoliklinikSatiri
            {
                Id = p.Id,
                Ad = p.Ad,
                Aciklama = p.Aciklama ?? string.Empty,
                DoktorSayisi = doktorSayilari.GetValueOrDefault(p.Id)
            })
            .ToList();

        _liste.DataSource = satirlar;

        if (seciliId.HasValue)
        {
            int satirNo = _gorunum.LocateByValue(0, _idSutunu, seciliId.Value);
            if (satirNo != GridControl.InvalidRowHandle)
                _gorunum.FocusedRowHandle = satirNo;
        }

        _ozet.Text = $"{satirlar.Count} poliklinik, toplam {satirlar.Sum(s => s.DoktorSayisi)} doktor";
        DugmeleriGuncelle();
    }

    private PoliklinikSatiri? SecilenSatir() => _gorunum.GetFocusedRow() as PoliklinikSatiri;

    private void DugmeleriGuncelle()
    {
        bool secili = SecilenSatir() is not null;
        _duzenleDugmesi.Enabled = secili;
        _silDugmesi.Enabled = secili;
    }

    private void Ekle()
    {
        using var form = new PoliklinikFormu(_poliklinikServisi);

        if (form.ShowDialog(this) == DialogResult.OK)
            Yukle(form.KaydedilenId);
    }

    private void Duzenle()
    {
        PoliklinikSatiri? satir = SecilenSatir();
        if (satir is null)
        {
            Uyar("Önce listeden bir poliklinik seçin.");
            return;
        }

        try
        {
            Poliklinik poliklinik = _poliklinikServisi.Getir(satir.Id);
            using var form = new PoliklinikFormu(_poliklinikServisi, poliklinik);

            if (form.ShowDialog(this) == DialogResult.OK)
                Yukle(form.KaydedilenId);
        }
        catch (MediPlanHatasi hata)
        {
            Uyar(hata.Message);
        }
    }

    private void Sil()
    {
        PoliklinikSatiri? satir = SecilenSatir();
        if (satir is null)
        {
            Uyar("Önce listeden bir poliklinik seçin.");
            return;
        }

        DialogResult cevap = XtraMessageBox.Show(
            this,
            $"“{satir.Ad}” polikliniği silinsin mi? Bu işlem geri alınamaz.",
            "Poliklinik sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (cevap != DialogResult.Yes)
            return;

        try
        {
            _poliklinikServisi.Sil(satir.Id);
            Yukle(null);
        }
        catch (MediPlanHatasi hata)
        {
            // Örneğin doktoru olan poliklinik silinemez.
            Uyar(hata.Message);
        }
    }

    private void Uyar(string mesaj)
        => XtraMessageBox.Show(this, mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

    /// <summary>Gridde gösterilen satır (veritabanı nesnesi değil, sadece görüntü verisi).</summary>
    public sealed class PoliklinikSatiri
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public int DoktorSayisi { get; set; }
    }
}