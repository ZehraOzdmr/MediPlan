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
/// Doktor listesi (sadece Yönetici). Ekleme, düzenleme, pasif yapma ve silme buradan yapılır.
/// </summary>
public class DoktorListesiFormu : TemelSayfaFormu
{
    private readonly DoktorServisi _doktorServisi;
    private readonly PoliklinikServisi _poliklinikServisi;

    private readonly GridControl _liste = new();
    private readonly GridView _gorunum;
    private readonly LabelControl _ozet = new();
    private GridColumn _idSutunu = null!;
    private SimpleButton _duzenleDugmesi = null!;
    private SimpleButton _silDugmesi = null!;

    public DoktorListesiFormu()
        : this(UygulamaHizmetleri.Al<DoktorServisi>(), UygulamaHizmetleri.Al<PoliklinikServisi>())
    {
    }

    public DoktorListesiFormu(DoktorServisi doktorServisi, PoliklinikServisi poliklinikServisi)
        : base("Doktorlar")
    {
        _doktorServisi = doktorServisi;
        _poliklinikServisi = poliklinikServisi;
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
        _idSutunu = _gorunum.Columns.AddField(nameof(DoktorSatiri.Id));
        Sutun(nameof(DoktorSatiri.TamAd), "Doktor", 0, 240);
        Sutun(nameof(DoktorSatiri.Poliklinik), "Poliklinik", 1, 200);
        Sutun(nameof(DoktorSatiri.OdaNo), "Oda", 2, 70);
        Sutun(nameof(DoktorSatiri.Telefon), "Telefon", 3, 140);
        GridColumn durumSutunu = Sutun(nameof(DoktorSatiri.Durum), "Durum", 4, 90);
        durumSutunu.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        durumSutunu.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;

        // Aktif yeşil, pasif turuncu görünür.
        _gorunum.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName != nameof(DoktorSatiri.Durum))
                return;

            if (_gorunum.GetRow(e.RowHandle) is DoktorSatiri satir)
            {
                e.Appearance.ForeColor = satir.Durum == "Aktif"
                    ? Color.FromArgb(22, 163, 74)
                    : Color.FromArgb(217, 119, 6);
            }
        };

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
        arac.Controls.Add(Dugme("Yeni doktor", Ekle, ana: true));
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
        // Türkçe harf sırası (İ, Ç, Ş...) bellekte yapılır; SQLite bunu doğru sıralamaz.
        StringComparer turkce = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

        List<DoktorSatiri> satirlar = _doktorServisi.Listele()
            .OrderBy(d => d.Ad, turkce)
            .ThenBy(d => d.Soyad, turkce)
            .Select(d => new DoktorSatiri
            {
                Id = d.Id,
                TamAd = $"{d.Unvan} {d.TamAd}",
                Poliklinik = d.Poliklinik?.Ad ?? string.Empty,
                OdaNo = d.OdaNo ?? string.Empty,
                Telefon = d.Telefon ?? string.Empty,
                Durum = d.AktifMi ? "Aktif" : "Pasif"
            })
            .ToList();

        _liste.DataSource = satirlar;

        if (seciliId.HasValue)
        {
            int satirNo = _gorunum.LocateByValue(0, _idSutunu, seciliId.Value);
            if (satirNo != GridControl.InvalidRowHandle)
                _gorunum.FocusedRowHandle = satirNo;
        }

        _ozet.Text = $"{satirlar.Count} doktor, {satirlar.Count(s => s.Durum == "Aktif")} aktif";
        DugmeleriGuncelle();
    }

    private DoktorSatiri? SecilenSatir() => _gorunum.GetFocusedRow() as DoktorSatiri;

    private void DugmeleriGuncelle()
    {
        bool secili = SecilenSatir() is not null;
        _duzenleDugmesi.Enabled = secili;
        _silDugmesi.Enabled = secili;
    }

    private void Ekle()
    {
        using var form = new DoktorFormu(_doktorServisi, _poliklinikServisi);

        if (form.ShowDialog(this) == DialogResult.OK)
            Yukle(form.KaydedilenId);
    }

    private void Duzenle()
    {
        DoktorSatiri? satir = SecilenSatir();
        if (satir is null)
        {
            Uyar("Önce listeden bir doktor seçin.");
            return;
        }

        try
        {
            Doktor doktor = _doktorServisi.Getir(satir.Id);
            using var form = new DoktorFormu(_doktorServisi, _poliklinikServisi, doktor);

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
        DoktorSatiri? satir = SecilenSatir();
        if (satir is null)
        {
            Uyar("Önce listeden bir doktor seçin.");
            return;
        }

        DialogResult cevap = XtraMessageBox.Show(
            this,
            $"{satir.TamAd} silinsin mi? Bu işlem geri alınamaz.\n\nRandevu geçmişini korumak için silmek yerine doktoru pasif yapabilirsiniz.",
            "Doktor sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (cevap != DialogResult.Yes)
            return;

        try
        {
            _doktorServisi.Sil(satir.Id);
            Yukle(null);
        }
        catch (MediPlanHatasi hata)
        {
            // Örneğin randevusu olan doktor silinemez.
            Uyar(hata.Message);
        }
    }

    private void Uyar(string mesaj)
        => XtraMessageBox.Show(this, mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

    /// <summary>Gridde gösterilen satır (veritabanı nesnesi değil, sadece görüntü verisi).</summary>
    public sealed class DoktorSatiri
    {
        public int Id { get; set; }
        public string TamAd { get; set; } = string.Empty;
        public string Poliklinik { get; set; } = string.Empty;
        public string OdaNo { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string Durum { get; set; } = string.Empty;
    }
}