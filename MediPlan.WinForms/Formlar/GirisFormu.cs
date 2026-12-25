using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MediPlan.Domain.Hatalar;
using MediPlan.Services;
using MediPlan.WinForms.Baslangic;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Programın açılış penceresi. Bilgiler doğruysa DialogResult.OK ile kapanır.
/// Form iş kuralını kendisi bilmez: girişi GirisServisi'ne yaptırır, sadece sonucu gösterir.
/// </summary>
public class GirisFormu : XtraForm
{
    private readonly GirisServisi _girisServisi;

    private readonly PanelControl _sagPanel = new();
    private readonly TableLayoutPanel _kart = new();
    private readonly TextEdit _kullaniciAdiKutusu = new();
    private readonly TextEdit _parolaKutusu = new();
    private readonly LabelControl _hataEtiketi = new();
    private readonly SimpleButton _girisDugmesi = new();
    private readonly SimpleButton _temaDugmesi = new();

    // Servis dışarıdan verilir (bağımlılık enjeksiyonu).
    public GirisFormu(GirisServisi girisServisi)
    {
        _girisServisi = girisServisi;
        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        SuspendLayout();

        Text = "MediPlan – Giriş";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(LogicalToDeviceUnits(780), LogicalToDeviceUnits(460));
        AcceptButton = _girisDugmesi; // Enter tuşu giriş yapar

        // Pencere iki bölmeye ayrılır: solda turkuaz tanıtım, sağda giriş alanı.
        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            ColumnCount = 2,
            RowCount = 1
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(300)));
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.Controls.Add(SolPaneliOlustur(), 0, 0);
        kok.Controls.Add(SagPaneliOlustur(), 1, 0);
        Controls.Add(kok);

        // Kart her zaman sağ bölmenin ortasında kalsın.
        _sagPanel.Resize += (_, _) => KartiOrtala();
        _kart.SizeChanged += (_, _) => KartiOrtala();
        Shown += (_, _) =>
        {
            KartiOrtala();
            _kullaniciAdiKutusu.Focus();
        };

        ResumeLayout(false);
        PerformLayout();
    }

    private Control SolPaneliOlustur()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(LogicalToDeviceUnits(28)),
            BackColor = TemaYoneticisi.AnaRenk,
            ColumnCount = 1,
            RowCount = 5
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        panel.Controls.Add(BeyazEtiket("MediPlan", 28f, FontStyle.Bold), 0, 1);
        panel.Controls.Add(BeyazEtiket("Klinik Randevu Yönetim Sistemi", 12f, FontStyle.Regular), 0, 2);
        panel.Controls.Add(BeyazEtiket("Fırat Üniversitesi – NTP Dönem Projesi", 9f, FontStyle.Regular), 0, 4);
        return panel;
    }

    private Label BeyazEtiket(string metin, float punto, FontStyle stil) => new()
    {
        Text = metin,
        AutoSize = true,
        ForeColor = Color.White,
        BackColor = Color.Transparent,
        Font = new Font("Segoe UI", punto, stil),
        MaximumSize = new Size(LogicalToDeviceUnits(240), 0),
        Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(6))
    };

    private Control SagPaneliOlustur()
    {
        _sagPanel.Dock = DockStyle.Fill;
        _sagPanel.Margin = Padding.Empty;
        _sagPanel.BorderStyle = BorderStyles.NoBorder;

        // Kart tek sütundur, satırları içeriğe göre otomatik boyutlanır.
        _kart.AutoSize = true;
        _kart.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _kart.BackColor = Color.Transparent;
        _kart.ColumnCount = 1;
        _kart.RowCount = 9;
        _kart.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(300)));

        int bosluk = LogicalToDeviceUnits(10);

        var baslik = new LabelControl
        {
            Text = "Giriş Yap",
            Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(2))
        };
        baslik.Appearance.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
        baslik.Appearance.Options.UseFont = true;

        var altBaslik = new LabelControl
        {
            Text = "Devam etmek için hesabınızla oturum açın",
            Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(18))
        };
        altBaslik.Appearance.ForeColor = Color.Gray;
        altBaslik.Appearance.Options.UseForeColor = true;

        _kullaniciAdiKutusu.Dock = DockStyle.Fill;
        _kullaniciAdiKutusu.Margin = new Padding(0, 0, 0, bosluk);
        _kullaniciAdiKutusu.Properties.NullValuePrompt = "Kullanıcı adı";
        _kullaniciAdiKutusu.Properties.NullValuePromptShowForEmptyValue = true;

        _parolaKutusu.Dock = DockStyle.Fill;
        _parolaKutusu.Margin = new Padding(0, 0, 0, bosluk);
        _parolaKutusu.Properties.NullValuePrompt = "Parola";
        _parolaKutusu.Properties.NullValuePromptShowForEmptyValue = true;
        _parolaKutusu.Properties.UseSystemPasswordChar = true;

        _hataEtiketi.Dock = DockStyle.Fill;
        _hataEtiketi.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _hataEtiketi.Margin = new Padding(0, 0, 0, bosluk);
        _hataEtiketi.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _hataEtiketi.Appearance.Options.UseForeColor = true;
        _hataEtiketi.Visible = false;

        _girisDugmesi.Text = "Giriş Yap";
        _girisDugmesi.Dock = DockStyle.Fill;
        _girisDugmesi.Size = new Size(LogicalToDeviceUnits(300), LogicalToDeviceUnits(38));
        _girisDugmesi.Appearance.BackColor = TemaYoneticisi.AnaRenk;
        _girisDugmesi.Appearance.ForeColor = Color.White;
        _girisDugmesi.Appearance.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        _girisDugmesi.Appearance.Options.UseBackColor = true;
        _girisDugmesi.Appearance.Options.UseForeColor = true;
        _girisDugmesi.Appearance.Options.UseFont = true;
        _girisDugmesi.Click += (_, _) => GirisYap();

        var demoEtiketi = new LabelControl
        {
            Text = "Hızlı giriş (demo hesapları)",
            Margin = new Padding(0, LogicalToDeviceUnits(20), 0, LogicalToDeviceUnits(6))
        };
        demoEtiketi.Appearance.ForeColor = Color.Gray;
        demoEtiketi.Appearance.Options.UseForeColor = true;

        // Demo hesapları: README'de "demo hesapları" olarak belirtilecek.
        var demoSatiri = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };
        demoSatiri.Controls.Add(DemoDugmesi("Yönetici", "yonetici", "Yonetici123!"));
        demoSatiri.Controls.Add(DemoDugmesi("Sekreter", "sekreter", "Sekreter123!"));
        demoSatiri.Controls.Add(DemoDugmesi("Doktor", "dr.yilmaz", "Doktor123!"));

        _temaDugmesi.Text = TemaDugmesiMetni();
        _temaDugmesi.Anchor = AnchorStyles.Right;
        _temaDugmesi.Width = LogicalToDeviceUnits(130);
        _temaDugmesi.Margin = new Padding(0, LogicalToDeviceUnits(16), 0, 0);
        _temaDugmesi.Click += (_, _) => TemaDegistir();

        _kart.Controls.Add(baslik, 0, 0);
        _kart.Controls.Add(altBaslik, 0, 1);
        _kart.Controls.Add(_kullaniciAdiKutusu, 0, 2);
        _kart.Controls.Add(_parolaKutusu, 0, 3);
        _kart.Controls.Add(_hataEtiketi, 0, 4);
        _kart.Controls.Add(_girisDugmesi, 0, 5);
        _kart.Controls.Add(demoEtiketi, 0, 6);
        _kart.Controls.Add(demoSatiri, 0, 7);
        _kart.Controls.Add(_temaDugmesi, 0, 8);

        _sagPanel.Controls.Add(_kart);
        return _sagPanel;
    }

    private SimpleButton DemoDugmesi(string metin, string kullaniciAdi, string parola)
    {
        var dugme = new SimpleButton { Text = metin, Width = LogicalToDeviceUnits(92) };
        dugme.Click += (_, _) =>
        {
            _kullaniciAdiKutusu.Text = kullaniciAdi;
            _parolaKutusu.Text = parola;
            _girisDugmesi.Focus();
        };
        return dugme;
    }

    private void GirisYap()
    {
        _hataEtiketi.Visible = false;

        try
        {
            _girisServisi.GirisYap(_kullaniciAdiKutusu.Text, _parolaKutusu.Text);
            DialogResult = DialogResult.OK; // pencere kapanır, program devam eder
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
        _parolaKutusu.SelectAll();
        _parolaKutusu.Focus();
    }

    private void TemaDegistir()
    {
        TemaYoneticisi.Degistir();
        _temaDugmesi.Text = TemaDugmesiMetni();
    }

    private static string TemaDugmesiMetni()
        => TemaYoneticisi.KoyuMu ? "Açık temaya geç" : "Koyu temaya geç";

    private void KartiOrtala()
    {
        _kart.Left = Math.Max(0, (_sagPanel.ClientSize.Width - _kart.Width) / 2);
        _kart.Top = Math.Max(0, (_sagPanel.ClientSize.Height - _kart.Height) / 2);
    }
}