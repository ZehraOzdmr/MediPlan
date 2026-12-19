using MediPlan.Domain.Temel;

namespace MediPlan.Domain.Varliklar;

/// <summary>
/// Klinikte çalışan doktor. Kisi sınıfından türer (Ad, Soyad, Telefon hazır gelir).
/// </summary>
public class Doktor : Kisi
{
    public string Unvan { get; set; } = "Dr.";

    public string? OdaNo { get; set; }

    public bool AktifMi { get; set; } = true;

    // Doktorun hangi polikliniğe bağlı olduğu
    public int PoliklinikId { get; set; }
    public Poliklinik? Poliklinik { get; set; }

    // Doktorun haftalık çalışma saatleri
    public ICollection<CalismaSaati> CalismaSaatleri { get; set; } = new List<CalismaSaati>();

    // Kisi sınıfındaki soyut metodu Doktor'a göre dolduruyoruz
    public override string OzetBilgi()
        => $"{Unvan} {TamAd} - {Poliklinik?.Ad ?? "Poliklinik belirtilmemiş"}";

    /// <summary>
    /// Verilen gün için doktorun tüm randevu saatlerini (slotlarını) üretir.
    /// </summary>
    public List<DateTime> GunlukSlotlar(DateTime gun)
    {
        var slotlar = new List<DateTime>();

        foreach (CalismaSaati blok in CalismaSaatleri
                     .Where(c => c.Gun == gun.DayOfWeek)
                     .OrderBy(c => c.BaslangicSaati))
        {
            if (blok.RandevuSuresiDakika <= 0)
                continue;

            DateTime zaman = gun.Date + blok.BaslangicSaati;
            DateTime bitis = gun.Date + blok.BitisSaati;

            while (zaman.AddMinutes(blok.RandevuSuresiDakika) <= bitis)
            {
                slotlar.Add(zaman);
                zaman = zaman.AddMinutes(blok.RandevuSuresiDakika);
            }
        }

        return slotlar;
    }
}