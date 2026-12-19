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
}