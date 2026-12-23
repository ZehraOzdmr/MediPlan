using MediPlan.Domain.Arayuzler;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace MediPlan.Services;

/// <summary>
/// Randevu işlemlerinin tüm kurallarını yürüten ana servis:
/// müsait saat hesabı, çakışma kontrolü, durum değişimi ve muayene kaydı.
/// </summary>
public class RandevuServisi
{
    private readonly IDeposu<Randevu> _randevuDeposu;
    private readonly IDeposu<Doktor> _doktorDeposu;
    private readonly IDeposu<Hasta> _hastaDeposu;
    private readonly IDeposu<MuayeneKaydi> _muayeneDeposu;
    private readonly OturumBilgisi _oturum;

    public RandevuServisi(
        IDeposu<Randevu> randevuDeposu,
        IDeposu<Doktor> doktorDeposu,
        IDeposu<Hasta> hastaDeposu,
        IDeposu<MuayeneKaydi> muayeneDeposu,
        OturumBilgisi oturum)
    {
        _randevuDeposu = randevuDeposu;
        _doktorDeposu = doktorDeposu;
        _hastaDeposu = hastaDeposu;
        _muayeneDeposu = muayeneDeposu;
        _oturum = oturum;
    }

    // ---------- Listeleme ----------

    /// <summary>
    /// Verilen tarih aralığındaki randevuları getirir. Doktor giriş yaptıysa sadece kendi randevularını görür.
    /// </summary>
    public List<Randevu> Listele(DateTime baslangic, DateTime bitis, int? doktorId = null)
    {
        IQueryable<Randevu> sorgu = KapsamliSorgu()
            .Where(r => r.BaslangicZamani >= baslangic && r.BaslangicZamani < bitis);

        if (doktorId.HasValue)
            sorgu = sorgu.Where(r => r.DoktorId == doktorId.Value);

        return sorgu.OrderBy(r => r.BaslangicZamani).ToList();
    }

    public List<Randevu> BugunkuRandevular()
        => Listele(DateTime.Today, DateTime.Today.AddDays(1));

    public Randevu Getir(int id)
        => KapsamliSorgu().FirstOrDefault(r => r.Id == id)
           ?? throw new MediPlanHatasi("Randevu bulunamadı.");

    /// <summary>
    /// Bir hastanın bütün geçmiş ve gelecek randevuları (muayene kayıtlarıyla birlikte), yeniden eskiye doğru.
    /// </summary>
    public List<Randevu> HastaGecmisi(int hastaId)
        => BaglantiliSorgu()
            .Where(r => r.HastaId == hastaId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToList();

    // ---------- Müsait saatler ----------

    /// <summary>
    /// Doktorun verilen gündeki boş (alınabilir) randevu saatlerini hesaplar.
    /// </summary>
    public List<DateTime> MusaitSaatler(int doktorId, DateTime gun)
    {
        Doktor doktor = DoktoruGetir(doktorId);

        if (!doktor.AktifMi)
            return new List<DateTime>();

        DateTime gunBasi = gun.Date;
        DateTime gunSonu = gunBasi.AddDays(1);

        List<DateTime> doluSaatler = _randevuDeposu.Sorgu()
            .Where(r => r.DoktorId == doktorId
                        && r.BaslangicZamani >= gunBasi
                        && r.BaslangicZamani < gunSonu
                        && r.Durum != RandevuDurumu.IptalEdildi)
            .Select(r => r.BaslangicZamani)
            .ToList();

        DateTime simdi = DateTime.Now;

        return doktor.GunlukSlotlar(gunBasi)
            .Where(saat => saat > simdi && !doluSaatler.Contains(saat))
            .ToList();
    }

    // ---------- Randevu oluşturma ----------

    public Randevu Olustur(int hastaId, int doktorId, DateTime baslangic, string? sikayet = null)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici, KullaniciRolu.Sekreter);

        if (!_hastaDeposu.Sorgu().Any(h => h.Id == hastaId))
            throw new DogrulamaHatasi("Lütfen bir hasta seçin.");

        Doktor doktor = DoktoruGetir(doktorId);

        if (!doktor.AktifMi)
            throw new DogrulamaHatasi("Bu doktor şu anda randevu almıyor (pasif).");

        if (baslangic <= DateTime.Now)
            throw new DogrulamaHatasi("Geçmiş bir zamana randevu verilemez.");

        if (!doktor.GunlukSlotlar(baslangic.Date).Contains(baslangic))
            throw new DogrulamaHatasi("Seçilen saat doktorun çalışma saatleri dışında.");

        DateTime bitis = baslangic.AddMinutes(SureyiBul(doktor, baslangic));

        // KURAL 1: Doktorun aynı saatte başka randevusu olamaz
        bool doktorDolu = _randevuDeposu.Sorgu().Any(r =>
            r.DoktorId == doktorId
            && r.Durum != RandevuDurumu.IptalEdildi
            && r.BaslangicZamani < bitis
            && r.BitisZamani > baslangic);

        if (doktorDolu)
            throw new RandevuCakismasiHatasi("Doktorun bu saatte başka bir randevusu var.");

        // KURAL 2: Hasta aynı saatte iki farklı yerde olamaz
        bool hastaDolu = _randevuDeposu.Sorgu().Any(r =>
            r.HastaId == hastaId
            && r.Durum != RandevuDurumu.IptalEdildi
            && r.BaslangicZamani < bitis
            && r.BitisZamani > baslangic);

        if (hastaDolu)
            throw new RandevuCakismasiHatasi("Hastanın bu saatte başka bir randevusu var.");

        var randevu = new Randevu
        {
            HastaId = hastaId,
            DoktorId = doktorId,
            BaslangicZamani = baslangic,
            BitisZamani = bitis,
            Sikayet = string.IsNullOrWhiteSpace(sikayet) ? null : sikayet.Trim()
        };

        _randevuDeposu.Ekle(randevu);
        return randevu;
    }

    // ---------- Durum değişimi ----------

    /// <summary>
    /// Randevuyu "Geldi", "Gelmedi" veya "İptal" yapar. "Tamamlandı" sadece muayene kaydıyla olur.
    /// </summary>
    public void DurumDegistir(int randevuId, RandevuDurumu yeniDurum)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici, KullaniciRolu.Sekreter);

        if (yeniDurum == RandevuDurumu.Tamamlandi)
            throw new MediPlanHatasi("Randevu, doktor muayene kaydını girdiğinde tamamlanır.");

        Randevu randevu = Getir(randevuId);
        randevu.DurumDegistir(yeniDurum);   // geçersiz geçişleri Randevu sınıfı engeller
        _randevuDeposu.Guncelle(randevu);
    }

    // ---------- Muayene ----------

    /// <summary>
    /// Doktor muayene sonucunu kaydeder ve randevuyu "Tamamlandı" yapar.
    /// </summary>
    public void MuayeneKaydet(int randevuId, string tani, string? tedavi, string? receteNotu, string? doktorNotu)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Doktor);

        if (string.IsNullOrWhiteSpace(tani))
            throw new DogrulamaHatasi("Tanı boş bırakılamaz.");

        // Doktor sadece kendi randevularını görebildiği için başkasının randevusu burada bulunamaz
        Randevu randevu = Getir(randevuId);

        if (randevu.MuayeneKaydi is not null)
            throw new MediPlanHatasi("Bu randevu için muayene kaydı zaten girilmiş.");

        randevu.DurumDegistir(RandevuDurumu.Tamamlandi);   // geçersizse hata fırlatır

        _muayeneDeposu.Ekle(new MuayeneKaydi
        {
            RandevuId = randevuId,
            Tani = tani.Trim(),
            Tedavi = tedavi?.Trim(),
            ReceteNotu = receteNotu?.Trim(),
            DoktorNotu = doktorNotu?.Trim()
        });

        _randevuDeposu.Guncelle(randevu);
    }

    // ---------- Yardımcı metotlar ----------

    private Doktor DoktoruGetir(int doktorId)
        => _doktorDeposu.Sorgu()
               .Include(d => d.CalismaSaatleri)
               .FirstOrDefault(d => d.Id == doktorId)
           ?? throw new DogrulamaHatasi("Lütfen bir doktor seçin.");

    private static int SureyiBul(Doktor doktor, DateTime baslangic)
    {
        CalismaSaati blok = doktor.CalismaSaatleri.First(c =>
            c.Gun == baslangic.DayOfWeek
            && baslangic.TimeOfDay >= c.BaslangicSaati
            && baslangic.TimeOfDay < c.BitisSaati);

        return blok.RandevuSuresiDakika;
    }

    // Randevuyla birlikte hasta, doktor, poliklinik ve muayene bilgisini de getirir
    private IQueryable<Randevu> BaglantiliSorgu()
        => _randevuDeposu.Sorgu()
            .Include(r => r.Hasta)
            .Include("Doktor.Poliklinik")
            .Include(r => r.MuayeneKaydi);

    // Doktor giriş yaptıysa sadece kendi randevularını görür
    private IQueryable<Randevu> KapsamliSorgu()
    {
        IQueryable<Randevu> sorgu = BaglantiliSorgu();

        if (_oturum.DoktorMu)
        {
            if (_oturum.AktifKullanici?.DoktorId is int doktorId)
                return sorgu.Where(r => r.DoktorId == doktorId);

            return sorgu.Where(r => false);   // doktor kaydı bağlı değilse hiçbir şey görmesin
        }

        return sorgu;
    }
}