namespace MediPlan.Domain.Hatalar;

/// <summary>
/// Girilen bilgi geçersizse fırlatılır (boş ad, hatalı TC kimlik no gibi).
/// </summary>
public class DogrulamaHatasi : MediPlanHatasi
{
    public DogrulamaHatasi(string mesaj) : base(mesaj)
    {
    }
}