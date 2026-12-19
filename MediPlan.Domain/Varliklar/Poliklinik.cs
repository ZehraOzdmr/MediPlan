using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Temel;

namespace MediPlan.Domain.Varliklar;

/// <summary>
/// Klinikteki bölümler (Dahiliye, KBB, Göz gibi).
/// </summary>
public class Poliklinik : TemelVarlik
{
    private string _ad = string.Empty;

    public string Ad
    {
        get => _ad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi("Poliklinik adı boş bırakılamaz.");
            _ad = value.Trim();
        }
    }

    public string? Aciklama { get; set; }

    // Bir poliklinikte birden çok doktor çalışır
    public ICollection<Doktor> Doktorlar { get; set; } = new List<Doktor>();
}