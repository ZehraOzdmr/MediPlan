using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Temel;

namespace MediPlan.Domain.Varliklar;

/// <summary>
/// Bir hastanın bir doktordan aldığı randevu.
/// </summary>
public class Randevu : TemelVarlik
{
    public int HastaId { get; set; }
    public Hasta? Hasta { get; set; }

    public int DoktorId { get; set; }
    public Doktor? Doktor { get; set; }

    public DateTime BaslangicZamani { get; set; }

    public DateTime BitisZamani { get; set; }

    // private set: durum sadece DurumDegistir metoduyla, kurallara uyarak değişir
    public RandevuDurumu Durum { get; private set; } = RandevuDurumu.Planlandi;

    public string? Sikayet { get; set; }

    public string? Notlar { get; set; }

    public MuayeneKaydi? MuayeneKaydi { get; set; }

    public int SureDakika => (int)(BitisZamani - BaslangicZamani).TotalMinutes;

    /// <summary>
    /// İş kuralı: Tamamlanan, iptal edilen veya hastanın gelmediği randevu bir daha değiştirilemez.
    /// </summary>
    public void DurumDegistir(RandevuDurumu yeniDurum)
    {
        if (Durum is RandevuDurumu.Tamamlandi or RandevuDurumu.IptalEdildi or RandevuDurumu.Gelmedi)
            throw new DogrulamaHatasi($"'{Durum}' durumundaki bir randevunun durumu değiştirilemez.");

        Durum = yeniDurum;
    }
}