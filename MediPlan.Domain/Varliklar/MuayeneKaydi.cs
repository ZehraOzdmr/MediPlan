using MediPlan.Domain.Temel;

namespace MediPlan.Domain.Varliklar;

/// <summary>
/// Doktorun muayene sonunda girdiği tanı, tedavi ve reçete bilgileri.
/// </summary>
public class MuayeneKaydi : TemelVarlik
{
    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }

    public string Tani { get; set; } = string.Empty;

    public string? Tedavi { get; set; }

    public string? ReceteNotu { get; set; }

    public string? DoktorNotu { get; set; }
}