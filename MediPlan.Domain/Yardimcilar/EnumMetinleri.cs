using MediPlan.Domain.Enumlar;

namespace MediPlan.Domain.Yardimcilar;

/// <summary>
/// Enum değerlerini ekranda göstermek için Türkçe metne çevirir (Tamamlandi → Tamamlandı gibi).
/// </summary>
public static class EnumMetinleri
{
    public static string TurkceMetin(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Planlandi => "Planlandı",
        RandevuDurumu.Geldi => "Geldi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        RandevuDurumu.Gelmedi => "Gelmedi",
        _ => durum.ToString()
    };

    public static string TurkceMetin(this KullaniciRolu rol) => rol switch
    {
        KullaniciRolu.Yonetici => "Yönetici",
        KullaniciRolu.Sekreter => "Sekreter",
        KullaniciRolu.Doktor => "Doktor",
        _ => rol.ToString()
    };

    public static string TurkceMetin(this Cinsiyet cinsiyet) => cinsiyet switch
    {
        Cinsiyet.Kadin => "Kadın",
        Cinsiyet.Erkek => "Erkek",
        _ => cinsiyet.ToString()
    };
}