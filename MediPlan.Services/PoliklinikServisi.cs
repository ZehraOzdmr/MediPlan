using System.Globalization;
using MediPlan.Domain.Arayuzler;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;

namespace MediPlan.Services;

/// <summary>
/// Poliklinik (bölüm) kayıtlarıyla ilgili iş kurallarını yürütür.
/// </summary>
public class PoliklinikServisi
{
    private readonly IDeposu<Poliklinik> _poliklinikDeposu;
    private readonly IDeposu<Doktor> _doktorDeposu;
    private readonly OturumBilgisi _oturum;

    public PoliklinikServisi(IDeposu<Poliklinik> poliklinikDeposu, IDeposu<Doktor> doktorDeposu, OturumBilgisi oturum)
    {
        _poliklinikDeposu = poliklinikDeposu;
        _doktorDeposu = doktorDeposu;
        _oturum = oturum;
    }

    public List<Poliklinik> Listele()
        => _poliklinikDeposu.Sorgu()
            .OrderBy(p => p.Ad)
            .ToList();

    public Poliklinik Getir(int id)
        => _poliklinikDeposu.IdIleGetir(id)
           ?? throw new MediPlanHatasi("Poliklinik bulunamadı.");

    public void Ekle(Poliklinik poliklinik)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici);
        AdBenzersizMi(poliklinik);
        _poliklinikDeposu.Ekle(poliklinik);
    }

    public void Guncelle(Poliklinik poliklinik)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici);
        AdBenzersizMi(poliklinik);
        _poliklinikDeposu.Guncelle(poliklinik);
    }

    public void Sil(int poliklinikId)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici);

        Poliklinik poliklinik = Getir(poliklinikId);

        if (_doktorDeposu.Sorgu().Any(d => d.PoliklinikId == poliklinikId))
            throw new MediPlanHatasi("Doktoru bulunan poliklinik silinemez. Önce doktorları başka bir polikliniğe taşıyın.");

        _poliklinikDeposu.Sil(poliklinik);
    }

    // Aynı adda ikinci bir poliklinik olamaz (büyük/küçük harf farkı önemsiz)
    private void AdBenzersizMi(Poliklinik poliklinik)
    {
        CultureInfo turkce = CultureInfo.GetCultureInfo("tr-TR");

        bool varMi = _poliklinikDeposu.TumunuGetir().Any(p =>
            p.Id != poliklinik.Id &&
            string.Compare(p.Ad, poliklinik.Ad, turkce, CompareOptions.IgnoreCase) == 0);

        if (varMi)
            throw new DogrulamaHatasi("Bu adda bir poliklinik zaten var.");
    }
}