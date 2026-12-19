using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Temel;

namespace MediPlan.Domain.Varliklar;

/// <summary>
/// Programa giriş yapan kullanıcı (yönetici, sekreter veya doktor).
/// </summary>
public class Kullanici : TemelVarlik
{
    public string KullaniciAdi { get; set; } = string.Empty;

    // Parolanın kendisi değil, özeti (hash) saklanır
    public string ParolaOzeti { get; set; } = string.Empty;

    public KullaniciRolu Rol { get; set; }

    public bool AktifMi { get; set; } = true;

    // Sadece rolü Doktor olanlarda dolu olur
    public int? DoktorId { get; set; }
    public Doktor? Doktor { get; set; }
}