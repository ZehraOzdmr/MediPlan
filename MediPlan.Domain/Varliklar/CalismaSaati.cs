using MediPlan.Domain.Temel;

namespace MediPlan.Domain.Varliklar;

/// <summary>
/// Doktorun hangi gün, hangi saatler arasında hasta kabul ettiği.
/// </summary>
public class CalismaSaati : TemelVarlik
{
    public int DoktorId { get; set; }
    public Doktor? Doktor { get; set; }

    public DayOfWeek Gun { get; set; }

    public TimeSpan BaslangicSaati { get; set; }

    public TimeSpan BitisSaati { get; set; }

    // Her randevunun kaç dakika sürdüğü
    public int RandevuSuresiDakika { get; set; } = 20;
}