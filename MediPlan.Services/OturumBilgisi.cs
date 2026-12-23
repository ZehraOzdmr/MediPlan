using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;

namespace MediPlan.Services;

/// <summary>
/// Şu anda programa kimin giriş yaptığını tutar. Uygulama boyunca tek bir tane olur.
/// </summary>
public class OturumBilgisi
{
    public Kullanici? AktifKullanici { get; private set; }

    public bool GirisYapildiMi => AktifKullanici is not null;

    public KullaniciRolu? Rol => AktifKullanici?.Rol;

    public bool YoneticiMi => Rol == KullaniciRolu.Yonetici;

    public bool DoktorMu => Rol == KullaniciRolu.Doktor;

    /// <summary>
    /// Giriş yapan kullanıcının rolü verilen rollerden biri mi?
    /// </summary>
    public bool YetkiVarMi(params KullaniciRolu[] izinliRoller)
        => AktifKullanici is not null && izinliRoller.Contains(AktifKullanici.Rol);

    /// <summary>
    /// Yetkisi olmayan biri işlem yapmaya çalışırsa hata fırlatır.
    /// </summary>
    public void YetkiGerektir(params KullaniciRolu[] izinliRoller)
    {
        if (!YetkiVarMi(izinliRoller))
            throw new MediPlanHatasi("Bu işlem için yetkiniz bulunmuyor.");
    }

    public void OturumuAc(Kullanici kullanici) => AktifKullanici = kullanici;

    public void OturumuKapat() => AktifKullanici = null;
}