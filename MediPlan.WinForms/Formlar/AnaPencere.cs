using DevExpress.XtraBars;
using DevExpress.XtraBars.Docking2010;
using DevExpress.XtraBars.Docking2010.Views.Tabbed;
using DevExpress.XtraEditors;
using MediPlan.Domain.Yardimcilar;
using MediPlan.Services;
using MediPlan.Services.YapayZeka;
using MediPlan.WinForms.Baslangic;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Giriş yapıldıktan sonra açılan ana pencere.
/// Üstte menü, ortada sekmeli çalışma alanı, altta durum çubuğu bulunur.
/// </summary>
public class AnaPencere : XtraForm
{
    private readonly OturumBilgisi _oturum;
    private readonly GirisServisi _girisServisi;
    private readonly IYapayZekaServisi _yapayZeka;

    private readonly BarManager _barYoneticisi = new();
    private readonly DocumentManager _belgeYoneticisi = new();
    private readonly BarStaticItem _kullaniciBilgisi = new();
    private readonly BarStaticItem _yapayZekaBilgisi = new();
    private readonly BarStaticItem _saatBilgisi = new();
    private readonly System.Windows.Forms.Timer _saatZamanlayicisi = new();

    private BarButtonItem? _temaDugmesi;

    /// <summary>
    /// Kullanıcı "Oturumu Kapat" dediyse true olur. Program bunu görünce giriş ekranını tekrar açar.
    /// </summary>
    public bool YenidenGirisIstendi { get; private set; }

    public AnaPencere(OturumBilgisi oturum, GirisServisi girisServisi, IYapayZekaServisi yapayZeka)
    {
        _oturum = oturum;
        _girisServisi = girisServisi;
        _yapayZeka = yapayZeka;

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        Text = "MediPlan – Klinik Randevu Yönetim Sistemi";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(LogicalToDeviceUnits(960), LogicalToDeviceUnits(600));

        MenuVeDurumCubuguOlustur();

        SekmeliAlaniOlustur();

        // Saat bilgisi yarım dakikada bir güncellenir.
        _saatZamanlayicisi.Interval = 30_000;
        _saatZamanlayicisi.Tick += (_, _) => SaatiGuncelle();
        _saatZamanlayicisi.Start();
        FormClosed += (_, _) => _saatZamanlayicisi.Dispose();

        // Pencere açılınca ilk sekme olarak panel gelir. Doktorun ikinci sekmesi muayene listesidir.
        Load += (_, _) =>
        {
            SayfaAc(() => new PanoFormu());

            if (_oturum.DoktorMu)
                MuayeneListesiAc();
        };
    }

    private void MenuVeDurumCubuguOlustur()
    {
        _barYoneticisi.Form = this;
        _barYoneticisi.BeginUpdate();

        // ---- Üst menü ----
        var menu = new Bar(_barYoneticisi, "Ana menü");
        menu.DockStyle = BarDockStyle.Top;
        menu.OptionsBar.AllowQuickCustomization = false;
        _barYoneticisi.MainMenu = menu;

        var disaAktarMenusu = new BarSubItem(_barYoneticisi, "&Dışa Aktar");
        disaAktarMenusu.AddItem(Dugme("&Excel (.xlsx)", () => DisaAktarici.Aktar(ActiveMdiChild, DisaAktarici.Bicim.Excel)));
        disaAktarMenusu.AddItem(Dugme("&PDF", () => DisaAktarici.Aktar(ActiveMdiChild, DisaAktarici.Bicim.Pdf)));

        var dosyaMenusu = new BarSubItem(_barYoneticisi, "&Dosya");
        dosyaMenusu.AddItem(disaAktarMenusu);
        dosyaMenusu.AddItem(Dugme("Oturumu &Kapat", OturumuKapat)).BeginGroup = true;
        dosyaMenusu.AddItem(Dugme("&Çıkış", Close)).BeginGroup = true;

        var gorunumMenusu = new BarSubItem(_barYoneticisi, "&Görünüm");
        gorunumMenusu.AddItem(Dugme("&Panel", () => SayfaAc(() => new PanoFormu())));
        var yenile = Dugme("&Yenile", AktifSayfayiYenile);
        yenile.ItemShortcut = new BarShortcut(Keys.F5);
        gorunumMenusu.AddItem(yenile);
        _temaDugmesi = Dugme(TemaMetni(), TemaDegistir);
        gorunumMenusu.AddItem(_temaDugmesi).BeginGroup = true;

        var hastaMenusu = new BarSubItem(_barYoneticisi, "&Hasta");
        hastaMenusu.AddItem(Dugme("Hasta &Listesi", HastaListesiAc));

        var randevuMenusu = new BarSubItem(_barYoneticisi, "&Randevu");
        randevuMenusu.AddItem(Dugme("Randevu &Listesi", RandevuListesiAc));

        var muayeneMenusu = new BarSubItem(_barYoneticisi, "&Muayene");
        muayeneMenusu.AddItem(Dugme("&Bugünkü Hastalarım", MuayeneListesiAc));

        var yonetimMenusu = new BarSubItem(_barYoneticisi, "Yö&netim");
        yonetimMenusu.AddItem(Dugme("&Poliklinikler", PoliklinikListesiAc));
        yonetimMenusu.AddItem(Dugme("&Doktorlar", DoktorListesiAc));


        var yardimMenusu = new BarSubItem(_barYoneticisi, "&Yardım");
        yardimMenusu.AddItem(Dugme("&Hakkında", HakkindaGoster));

        // Muayene menüsü sadece doktor, Yönetim menüsü sadece yönetici girişinde görünür.
        var menuOgeleri = new List<BarItem> { dosyaMenusu, hastaMenusu, randevuMenusu };
        if (_oturum.DoktorMu)
            menuOgeleri.Add(muayeneMenusu);
        if (_oturum.YoneticiMi)
            menuOgeleri.Add(yonetimMenusu);
        menuOgeleri.Add(gorunumMenusu);
        menuOgeleri.Add(yardimMenusu);

        menu.AddItems(menuOgeleri.ToArray());

        // ---- Alt durum çubuğu ----
        var durum = new Bar(_barYoneticisi, "Durum çubuğu");
        durum.DockStyle = BarDockStyle.Bottom;
        durum.OptionsBar.AllowQuickCustomization = false;
        durum.OptionsBar.DrawDragBorder = false;
        durum.OptionsBar.UseWholeRow = true;
        _barYoneticisi.StatusBar = durum;

        var kullanici = _oturum.AktifKullanici;
        _kullaniciBilgisi.Caption = kullanici is null
            ? "Giriş yapılmadı"
            : $"Giriş: {kullanici.KullaniciAdi} ({kullanici.Rol.TurkceMetin()})";
        _kullaniciBilgisi.Alignment = BarItemLinkAlignment.Left;

        _yapayZekaBilgisi.Caption = "Yapay zekâ: " + _yapayZeka.Ad;
        _yapayZekaBilgisi.Alignment = BarItemLinkAlignment.Left;

        _saatBilgisi.Alignment = BarItemLinkAlignment.Right;
        SaatiGuncelle();

        durum.AddItems(new BarItem[] { _kullaniciBilgisi, _yapayZekaBilgisi, _saatBilgisi });

        _barYoneticisi.EndUpdate();
    }

    private void SekmeliAlaniOlustur()
    {
        // Açılan her çocuk pencere (ekran) sekme olarak görünür.
        _belgeYoneticisi.MdiParent = this;
        _belgeYoneticisi.View = new TabbedView();
    }

    /// <summary>
    /// Menü düğmesi oluşturur: tıklanınca verilen işi yapar.
    /// </summary>
    private BarButtonItem Dugme(string baslik, Action tiklaninca)
    {
        var dugme = new BarButtonItem(_barYoneticisi, baslik);
        dugme.ItemClick += (_, _) => tiklaninca();
        return dugme;
    }

    /// <summary>
    /// Bir ekranı sekmede açar. O ekran zaten açıksa yenisini açmaz, mevcut sekmeye geçer.
    /// T herhangi bir TemelSayfaFormu türü olabilir (PanoFormu, HastaListesiFormu...).
    /// </summary>
    public void SayfaAc<T>(Func<T> olustur) where T : TemelSayfaFormu
    {
        var acikOlan = MdiChildren.OfType<T>().FirstOrDefault();
        if (acikOlan is not null)
        {
            acikOlan.Activate();
            return;
        }

        var sayfa = olustur();
        sayfa.MdiParent = this;
        sayfa.Show();
    }

    private void HastaListesiAc()
        => SayfaAc(() => new HastaListesiFormu(UygulamaHizmetleri.Al<HastaServisi>(), _oturum));

    private void RandevuListesiAc()
        => SayfaAc(() => new RandevuListesiFormu(
            UygulamaHizmetleri.Al<RandevuServisi>(),
            UygulamaHizmetleri.Al<DoktorServisi>(),
            _oturum,
            () => new YeniRandevuFormu(
                UygulamaHizmetleri.Al<RandevuServisi>(),
                UygulamaHizmetleri.Al<HastaServisi>(),
                UygulamaHizmetleri.Al<DoktorServisi>(),
                UygulamaHizmetleri.Al<PoliklinikServisi>(),
                _yapayZeka)));

    private void MuayeneListesiAc()
        => SayfaAc(() => new MuayeneListesiFormu(
            UygulamaHizmetleri.Al<RandevuServisi>(),
            _oturum,
            randevuId => new MuayeneFormu(
                UygulamaHizmetleri.Al<RandevuServisi>(),
                _yapayZeka,
                randevuId)));

    private void PoliklinikListesiAc()
        => SayfaAc(() => new PoliklinikListesiFormu(
            UygulamaHizmetleri.Al<PoliklinikServisi>(),
            UygulamaHizmetleri.Al<DoktorServisi>()));
    private void DoktorListesiAc()
    => SayfaAc(() => new DoktorListesiFormu(
        UygulamaHizmetleri.Al<DoktorServisi>(),
        UygulamaHizmetleri.Al<PoliklinikServisi>()));

    private void AktifSayfayiYenile()
    {
        // Hangi ekran açıksa o kendi verisini yeniler (çok biçimlilik).
        (ActiveMdiChild as TemelSayfaFormu)?.Yenile();
    }

    private void OturumuKapat()
    {
        var cevap = XtraMessageBox.Show(
            this,
            "Oturumu kapatmak istiyor musunuz?",
            "MediPlan",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (cevap != DialogResult.Yes)
            return;

        _girisServisi.CikisYap();
        YenidenGirisIstendi = true;
        Close();
    }

    private void TemaDegistir()
    {
        TemaYoneticisi.Degistir();
        if (_temaDugmesi is not null)
            _temaDugmesi.Caption = TemaMetni();
    }

    private static string TemaMetni()
        => TemaYoneticisi.KoyuMu ? "&Açık Temaya Geç" : "&Koyu Temaya Geç";

    private void SaatiGuncelle()
        => _saatBilgisi.Caption = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

    private void HakkindaGoster()
    {
        XtraMessageBox.Show(
            this,
            "MediPlan – Klinik Randevu Yönetim Sistemi\n\nNesne Tabanlı Programlama dönem projesi.",
            "Hakkında",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }
}