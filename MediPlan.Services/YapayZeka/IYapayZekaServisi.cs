using MediPlan.Domain.Varliklar;

namespace MediPlan.Services.YapayZeka;

/// <summary>
/// Yapay zekâ özelliklerinin sözleşmesi. Arkada internetteki bir model de olabilir,
/// bilgisayardaki basit bir kural sistemi de olabilir. Program hangisi olduğunu bilmek zorunda değil.
/// </summary>
public interface IYapayZekaServisi
{
    string Ad { get; }

    /// <summary>
    /// Hastanın şikâyetini okuyup en uygun poliklinik önerir.
    /// </summary>
    Task<PoliklinikOnerisi> PoliklinikOnerAsync(
        string sikayet,
        IReadOnlyList<Poliklinik> poliklinikler,
        int? hastaYasi = null);

    /// <summary>
    /// Doktor için hastanın geçmiş muayenelerini kısa bir metinde özetler.
    /// </summary>
    Task<string> HastaGecmisiOzetleAsync(Hasta hasta, IReadOnlyList<Randevu> gecmis);
}