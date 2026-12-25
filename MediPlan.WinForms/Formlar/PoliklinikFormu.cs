using DevExpress.XtraEditors;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using MediPlan.Services;
using MediPlan.WinForms.Baslangic;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Poliklinik ekleme ve düzenleme penceresi.
/// </summary>
public class PoliklinikFormu : XtraForm
{
    private readonly PoliklinikServisi _servis;
    private readonly Poliklinik _poliklinik;
    private readonly bool _yeniKayit;

    private readonly TextEdit _ad = new();
    private readonly MemoEdit _aciklama = new();
    private readonly LabelControl _hata = new();
    private readonly SimpleButton _kaydet = new();
    private readonly SimpleButton _vazgec = new();

    /// <summary>Kaydedilen polikliniğin numarası; liste bu satırı seçili gösterir.</summary>
    public int KaydedilenId => _poliklinik.Id;

    public PoliklinikFormu(PoliklinikServisi servis, Poliklinik? duzenlenecek = null)
    {
        _servis = servis;
        _yeniKayit = duzenlenecek is null;
        _poliklinik = duzenlenecek ?? new Poliklinik();

        Text = _yeniKayit ? "Yeni poliklinik" : "Poliklinik düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(LogicalToDeviceUnits(440), LogicalToDeviceUnits(340));

        ArayuzuKur();

        if (!_yeniKayit)
        {
            _ad.Text = _poliklinik.Ad;
            _aciklama.Text = _poliklinik.Aciklama ?? string.Empty;
        }

        Shown += (_, _) => _ad.Focus();
    }

    private void ArayuzuKur()
    {
        int bosluk = LogicalToDeviceUnits(20);

        _ad.Properties.MaxLength = 80;
        _ad.Dock = DockStyle.Fill;
        _ad.Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(12));

        _aciklama.Properties.MaxLength = 300;
        _aciklama.Dock = DockStyle.Fill;
        _aciklama.Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(4));

        _hata.AutoSizeMode = LabelAutoSizeMode.None;
        _hata.Dock = DockStyle.Fill;
        _hata.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _hata.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _hata.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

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
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(bosluk),
            BackColor = Color.Transparent
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(40)));
        kok.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        kok.Controls.Add(Etiket("Poliklinik adı *"), 0, 0);
        kok.Controls.Add(_ad, 0, 1);
        kok.Controls.Add(Etiket("Açıklama"), 0, 2);
        kok.Controls.Add(_aciklama, 0, 3);
        kok.Controls.Add(_hata, 0, 4);
        kok.Controls.Add(dugmeler, 0, 5);

        Controls.Add(kok);
    }

    private LabelControl Etiket(string metin)
        => new() { Text = metin, Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(4)) };

    private void Kaydet()
    {
        _hata.Text = string.Empty;

        try
        {
            // Ad boşsa Poliklinik sınıfının kendi kontrolü hata fırlatır.
            _poliklinik.Ad = _ad.Text;
            _poliklinik.Aciklama = string.IsNullOrWhiteSpace(_aciklama.Text) ? null : _aciklama.Text.Trim();

            if (_yeniKayit)
                _servis.Ekle(_poliklinik);
            else
                _servis.Guncelle(_poliklinik);

            DialogResult = DialogResult.OK;
        }
        catch (MediPlanHatasi hata)
        {
            _hata.Text = hata.Message;
        }
    }
}