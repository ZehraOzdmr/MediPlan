namespace MediPlan.Domain.Hatalar;

/// <summary>
/// Doktorun aynı saatte başka randevusu varsa fırlatılır.
/// </summary>
public class RandevuCakismasiHatasi : MediPlanHatasi
{
    public RandevuCakismasiHatasi(string mesaj) : base(mesaj)
    {
    }
}