namespace MediPlan.Services;

/// <summary>
/// Grafiklerde gösterilecek tek bir değer (örneğin "Dahiliye" → 24).
/// </summary>
public record GrafikNoktasi(string Etiket, int Deger);

/// <summary>
/// Ana ekrandaki (dashboard) rakam ve grafiklerin tamamı.
/// </summary>
public class PanoOzeti
{
    public int BugunkuRandevuSayisi { get; init; }

    public int BekleyenRandevuSayisi { get; init; }

    public int ToplamHastaSayisi { get; init; }

    public int AktifDoktorSayisi { get; init; }

    // Son 30 günde randevusuna gelmeyen hastaların yüzdesi
    public double GelmemeOrani { get; init; }

    public List<GrafikNoktasi> GunlukRandevular { get; init; } = new();

    public List<GrafikNoktasi> PoliklinikDagilimi { get; init; } = new();

    public List<GrafikNoktasi> DurumDagilimi { get; init; } = new();
}