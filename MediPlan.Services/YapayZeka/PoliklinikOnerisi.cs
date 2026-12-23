namespace MediPlan.Services.YapayZeka;

/// <summary>
/// Yapay zekânın hasta şikâyetine göre verdiği poliklinik önerisi.
/// </summary>
/// <param name="PoliklinikId">Önerilen polikliniğin numarası (uygun poliklinik bulunamazsa boş).</param>
/// <param name="PoliklinikAdi">Önerilen polikliniğin adı.</param>
/// <param name="Gerekce">Neden bu polikliniğin önerildiğinin kısa açıklaması.</param>
/// <param name="AcilUyari">Şikâyet acil bir duruma işaret ediyorsa doludur.</param>
/// <param name="KaynakAd">Öneriyi hangi yapay zekâ servisinin ürettiği.</param>
public record PoliklinikOnerisi(
    int? PoliklinikId,
    string PoliklinikAdi,
    string Gerekce,
    string? AcilUyari,
    string KaynakAd);