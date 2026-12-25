namespace MediPlan.Services.YapayZeka;

/// <summary>
/// Gemini bağlantı ayarları. API anahtarı koda veya GitHub'a yazılmaz;
/// kullanıcının bilgisayarındaki ayar dosyasından ya da ortam değişkeninden okunur.
/// </summary>
public class GeminiAyarlari
{
    /// <summary>Google AI Studio'dan alınan API anahtarı.</summary>
    public string ApiAnahtari { get; init; } = string.Empty;

    /// <summary>Model adı değişebildiği için kodda sabit değil, ayardan gelir.</summary>
    public string Model { get; init; } = "gemini-3.8-flash";

    /// <summary>İstek bu süre içinde cevap alamazsa yerel yedek servise geçilir.</summary>
    public int ZamanAsimiSaniye { get; init; } = 20;
}