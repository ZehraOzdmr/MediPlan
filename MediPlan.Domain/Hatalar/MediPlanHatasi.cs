namespace MediPlan.Domain.Hatalar;

/// <summary>
/// Projemizdeki tüm özel hata türlerinin ortak atası.
/// </summary>
public class MediPlanHatasi : Exception
{
    public MediPlanHatasi(string mesaj) : base(mesaj)
    {
    }

    public MediPlanHatasi(string mesaj, Exception icHata) : base(mesaj, icHata)
    {
    }
}