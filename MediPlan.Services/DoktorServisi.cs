using MediPlan.Domain.Arayuzler;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace MediPlan.Services;

/// <summary>
/// Doktor kayıtlarıyla ilgili iş kurallarını yürütür.
/// </summary>
public class DoktorServisi
{
    private readonly IDeposu<Doktor> _doktorDeposu;
    private readonly IDeposu<Poliklinik> _poliklinikDeposu;
    private readonly IDeposu<Randevu> _randevuDeposu;
    private readonly OturumBilgisi _oturum;

    public DoktorServisi(
        IDeposu<Doktor> doktorDeposu,
        IDeposu<Poliklinik> poliklinikDeposu,
        IDeposu<Randevu> randevuDeposu,
        OturumBilgisi oturum)
    {
        _doktorDeposu = doktorDeposu;
        _poliklinikDeposu = poliklinikDeposu;
        _randevuDeposu = randevuDeposu;
        _oturum = oturum;
    }

    public List<Doktor> Listele()
        => _doktorDeposu.Sorgu()
            .Include(d => d.Poliklinik)
            .OrderBy(d => d.Ad)
            .ThenBy(d => d.Soyad)
            .ToList();

    /// <summary>
    /// Sadece çalışmaya devam eden (aktif) doktorları getirir. İstenirse bir poliklinikle sınırlar.
    /// </summary>
    public List<Doktor> AktifDoktorlar(int? poliklinikId = null)
    {
        IQueryable<Doktor> sorgu = _doktorDeposu.Sorgu()
            .Include(d => d.Poliklinik)
            .Where(d => d.AktifMi);

        if (poliklinikId.HasValue)
            sorgu = sorgu.Where(d => d.PoliklinikId == poliklinikId.Value);

        return sorgu.OrderBy(d => d.Ad).ThenBy(d => d.Soyad).ToList();
    }

    public Doktor Getir(int id)
        => _doktorDeposu.Sorgu()
               .Include(d => d.Poliklinik)
               .Include(d => d.CalismaSaatleri)
               .FirstOrDefault(d => d.Id == id)
           ?? throw new MediPlanHatasi("Doktor bulunamadı.");

    public void Ekle(Doktor doktor)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici);
        PoliklinikGecerliMi(doktor);

        // Poliklinik bilgisi sadece PoliklinikId üzerinden bağlanır
        doktor.Poliklinik = null;

        // Çalışma saati verilmediyse hafta içi standart saatler atanır
        if (doktor.CalismaSaatleri.Count == 0)
            VarsayilanCalismaSaatleriniEkle(doktor);

        _doktorDeposu.Ekle(doktor);
    }

    public void Guncelle(Doktor doktor)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici);
        PoliklinikGecerliMi(doktor);

        // Poliklinik bilgisi sadece PoliklinikId üzerinden bağlanır (Ekle'deki gibi).
        doktor.Poliklinik = null;

        _doktorDeposu.Guncelle(doktor);
    }

    public void Sil(int doktorId)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici);

        Doktor doktor = Getir(doktorId);

        if (_randevuDeposu.Sorgu().Any(r => r.DoktorId == doktorId))
            throw new MediPlanHatasi(
                "Randevusu bulunan doktor silinemez. Bunun yerine doktoru pasif yapabilirsiniz.");

        _doktorDeposu.Sil(doktor);
    }

    private void PoliklinikGecerliMi(Doktor doktor)
    {
        if (!_poliklinikDeposu.Sorgu().Any(p => p.Id == doktor.PoliklinikId))
            throw new DogrulamaHatasi("Geçerli bir poliklinik seçilmelidir.");
    }

    private static void VarsayilanCalismaSaatleriniEkle(Doktor doktor)
    {
        DayOfWeek[] haftaIci =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday
        };

        foreach (DayOfWeek gun in haftaIci)
        {
            doktor.CalismaSaatleri.Add(new CalismaSaati
            {
                Gun = gun,
                BaslangicSaati = new TimeSpan(9, 0, 0),
                BitisSaati = new TimeSpan(12, 0, 0),
                RandevuSuresiDakika = 20
            });
            doktor.CalismaSaatleri.Add(new CalismaSaati
            {
                Gun = gun,
                BaslangicSaati = new TimeSpan(13, 30, 0),
                BitisSaati = new TimeSpan(17, 0, 0),
                RandevuSuresiDakika = 20
            });
        }
    }
}