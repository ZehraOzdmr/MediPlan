using System.Globalization;
using MediPlan.Domain.Arayuzler;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;

namespace MediPlan.Services;

/// <summary>
/// Hasta kayıtlarıyla ilgili iş kurallarını yürütür.
/// </summary>
public class HastaServisi
{
    private readonly IDeposu<Hasta> _hastaDeposu;
    private readonly IDeposu<Randevu> _randevuDeposu;
    private readonly OturumBilgisi _oturum;

    public HastaServisi(IDeposu<Hasta> hastaDeposu, IDeposu<Randevu> randevuDeposu, OturumBilgisi oturum)
    {
        _hastaDeposu = hastaDeposu;
        _randevuDeposu = randevuDeposu;
        _oturum = oturum;
    }

    public List<Hasta> Listele()
    {
        // Veritabanı Türkçe harfleri doğru sıralayamaz (İ en sona düşer),
        // bu yüzden kayıtları çekip sıralamayı Türkçe kurallarla bellekte yapıyoruz.
        var turkce = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

        return _hastaDeposu.Sorgu()
            .ToList()
            .OrderBy(h => h.Ad, turkce)
            .ThenBy(h => h.Soyad, turkce)
            .ToList();
    }
    /// <summary>
    /// Ad, soyad, TC kimlik no veya telefona göre arar. Büyük/küçük harf ve Türkçe karakterlere duyarsızdır.
    /// </summary>
    public List<Hasta> Ara(string? aranan)
    {
        if (string.IsNullOrWhiteSpace(aranan))
            return Listele();

        CompareInfo karsilastirici = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        string kelime = aranan.Trim();

        bool Icerir(string? metin)
            => metin is not null && karsilastirici.IndexOf(metin, kelime, CompareOptions.IgnoreCase) >= 0;

        return Listele()
            .Where(h => Icerir(h.TamAd) || Icerir(h.TcKimlikNo) || Icerir(h.Telefon))
            .ToList();
    }

    public Hasta Getir(int id)
        => _hastaDeposu.IdIleGetir(id)
           ?? throw new MediPlanHatasi("Hasta bulunamadı.");

    public void Ekle(Hasta hasta)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici, KullaniciRolu.Sekreter);
        TcKimlikBenzersizMi(hasta);
        _hastaDeposu.Ekle(hasta);
    }

    public void Guncelle(Hasta hasta)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici, KullaniciRolu.Sekreter);
        TcKimlikBenzersizMi(hasta);
        _hastaDeposu.Guncelle(hasta);
    }

    public void Sil(int hastaId)
    {
        _oturum.YetkiGerektir(KullaniciRolu.Yonetici, KullaniciRolu.Sekreter);

        Hasta hasta = Getir(hastaId);

        if (_randevuDeposu.Sorgu().Any(r => r.HastaId == hastaId))
            throw new MediPlanHatasi(
                "Randevu geçmişi bulunan hasta silinemez. Kayıtların korunması için hasta silinmez.");

        _hastaDeposu.Sil(hasta);
    }

    // Aynı TC kimlik numarasıyla ikinci bir hasta kaydedilemez
    private void TcKimlikBenzersizMi(Hasta hasta)
    {
        bool varMi = _hastaDeposu.Sorgu()
            .Any(h => h.TcKimlikNo == hasta.TcKimlikNo && h.Id != hasta.Id);

        if (varMi)
            throw new DogrulamaHatasi("Bu TC kimlik numarasıyla kayıtlı bir hasta zaten var.");
    }
}