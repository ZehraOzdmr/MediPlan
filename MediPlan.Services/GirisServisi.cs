using MediPlan.Domain.Arayuzler;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;
using MediPlan.Domain.Yardimcilar;

namespace MediPlan.Services;

/// <summary>
/// Kullanıcı girişi ve çıkışı ile ilgili iş kurallarını yürütür.
/// </summary>
public class GirisServisi
{
    private readonly IDeposu<Kullanici> _kullaniciDeposu;
    private readonly OturumBilgisi _oturum;

    public GirisServisi(IDeposu<Kullanici> kullaniciDeposu, OturumBilgisi oturum)
    {
        _kullaniciDeposu = kullaniciDeposu;
        _oturum = oturum;
    }

    public Kullanici GirisYap(string kullaniciAdi, string parola)
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrEmpty(parola))
            throw new DogrulamaHatasi("Kullanıcı adı ve parola boş bırakılamaz.");

        string ad = kullaniciAdi.Trim().ToLowerInvariant();

        Kullanici? kullanici = _kullaniciDeposu.Sorgu()
            .FirstOrDefault(k => k.KullaniciAdi == ad && k.AktifMi);

        // Güvenlik için hangisinin yanlış olduğunu söylemiyoruz
        if (kullanici is null || !ParolaYoneticisi.Dogrula(parola, kullanici.ParolaOzeti))
            throw new DogrulamaHatasi("Kullanıcı adı veya parola hatalı.");

        _oturum.OturumuAc(kullanici);
        return kullanici;
    }

    public void CikisYap() => _oturum.OturumuKapat();
}