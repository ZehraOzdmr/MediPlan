using MediPlan.Domain.Arayuzler;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Varliklar;
using MediPlan.Domain.Yardimcilar;

namespace MediPlan.Services;

/// <summary>
/// Ana ekrandaki istatistikleri hesaplar.
/// Randevuları RandevuServisi üzerinden aldığı için doktor giriş yaptıysa sadece kendi rakamlarını görür.
/// </summary>
public class IstatistikServisi
{
    private readonly RandevuServisi _randevuServisi;
    private readonly IDeposu<Hasta> _hastaDeposu;
    private readonly IDeposu<Doktor> _doktorDeposu;

    public IstatistikServisi(RandevuServisi randevuServisi, IDeposu<Hasta> hastaDeposu, IDeposu<Doktor> doktorDeposu)
    {
        _randevuServisi = randevuServisi;
        _hastaDeposu = hastaDeposu;
        _doktorDeposu = doktorDeposu;
    }

    public PanoOzeti PanoOzetiGetir()
    {
        DateTime bugun = DateTime.Today;

        // Son 30 gün ile önümüzdeki 7 günü tek seferde alıp bellekte hesaplıyoruz
        List<Randevu> pencere = _randevuServisi.Listele(bugun.AddDays(-29), bugun.AddDays(8));
        List<Randevu> aktifler = pencere.Where(r => r.Durum != RandevuDurumu.IptalEdildi).ToList();
        List<Randevu> sonOtuzGun = pencere.Where(r => r.BaslangicZamani.Date <= bugun).ToList();

        List<Randevu> bugunku = aktifler.Where(r => r.BaslangicZamani.Date == bugun).ToList();

        int tamamlanan = sonOtuzGun.Count(r => r.Durum == RandevuDurumu.Tamamlandi);
        int gelmeyen = sonOtuzGun.Count(r => r.Durum == RandevuDurumu.Gelmedi);
        int degerlendirilen = tamamlanan + gelmeyen;

        return new PanoOzeti
        {
            BugunkuRandevuSayisi = bugunku.Count,
            BekleyenRandevuSayisi = bugunku.Count(r => r.Durum is RandevuDurumu.Planlandi or RandevuDurumu.Geldi),
            ToplamHastaSayisi = _hastaDeposu.Sorgu().Count(),
            AktifDoktorSayisi = _doktorDeposu.Sorgu().Count(d => d.AktifMi),
            GelmemeOrani = degerlendirilen == 0 ? 0 : Math.Round(gelmeyen * 100.0 / degerlendirilen, 1),
            GunlukRandevular = GunlukDagilim(aktifler, bugun),
            PoliklinikDagilimi = PoliklinikDagilimi(sonOtuzGun),
            DurumDagilimi = DurumDagilimi(sonOtuzGun)
        };
    }

    // Bugünden 6 gün önce ile 7 gün sonra arasındaki günlük randevu sayıları
    private static List<GrafikNoktasi> GunlukDagilim(List<Randevu> aktifler, DateTime bugun)
    {
        var sonuc = new List<GrafikNoktasi>();

        for (int fark = -6; fark <= 7; fark++)
        {
            DateTime gun = bugun.AddDays(fark);
            int adet = aktifler.Count(r => r.BaslangicZamani.Date == gun);
            sonuc.Add(new GrafikNoktasi(gun.ToString("dd.MM"), adet));
        }

        return sonuc;
    }

    private static List<GrafikNoktasi> PoliklinikDagilimi(List<Randevu> sonOtuzGun)
        => sonOtuzGun
            .Where(r => r.Durum != RandevuDurumu.IptalEdildi)
            .GroupBy(r => r.Doktor?.Poliklinik?.Ad ?? "Bilinmiyor")
            .Select(g => new GrafikNoktasi(g.Key, g.Count()))
            .OrderByDescending(n => n.Deger)
            .ToList();

    private static List<GrafikNoktasi> DurumDagilimi(List<Randevu> sonOtuzGun)
        => sonOtuzGun
            .GroupBy(r => r.Durum)
            .Select(g => new GrafikNoktasi(g.Key.TurkceMetin(), g.Count()))
            .OrderByDescending(n => n.Deger)
            .ToList();
}