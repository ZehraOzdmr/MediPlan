using MediPlan.Services.YapayZeka;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace MediPlan.WinForms.Baslangic;

/// <summary>
/// Programın kullandığı yapay zekâ servisi. Ayarlarda Gemini anahtarı varsa önce Gemini'yi dener
/// (olmazsa yerel analize düşer); anahtar yoksa doğrudan yerel analizi kullanır.
/// </summary>
public sealed class VarsayilanYapayZekaServisi : YedekliYapayZekaServisi
{
    /// <summary>Anahtar bu dosyada tutulur. Dosya projenin klasöründe değil kullanıcının bilgisayarında durur, GitHub'a gitmez.</summary>
    public static string AyarDosyasi => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MediPlan",
        "yapayzeka.ayarlar.json");

    public VarsayilanYapayZekaServisi()
        : this(new YerelYapayZekaServisi(), AyarlariOku())
    {
    }

    private VarsayilanYapayZekaServisi(IYapayZekaServisi yerel, GeminiAyarlari? ayarlar)
        : base(BirincilServis(yerel, ayarlar), yerel)
    {
    }

    private static IYapayZekaServisi BirincilServis(IYapayZekaServisi yerel, GeminiAyarlari? ayarlar)
    {
        if (ayarlar is null)
            return yerel;

        var http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(Math.Clamp(ayarlar.ZamanAsimiSaniye, 5, 120))
        };

        return new GeminiYapayZekaServisi(http, ayarlar);
    }

    /// <summary>
    /// Önce GEMINI_API_KEY ortam değişkenine, sonra ayar dosyasına bakar. Anahtar yoksa null döner.
    /// </summary>
    private static GeminiAyarlari? AyarlariOku()
    {
        var varsayilan = new GeminiAyarlari();
        GeminiAyarlari? dosya = null;

        try
        {
            if (File.Exists(AyarDosyasi))
            {
                dosya = JsonSerializer.Deserialize<GeminiAyarlari>(
                    File.ReadAllText(AyarDosyasi),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException or JsonException)
        {
            // Bozuk ya da okunamayan ayar dosyası programı durdurmaz; yerel analizle devam edilir.
        }

        string anahtar = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? dosya?.ApiAnahtari ?? string.Empty;
        anahtar = anahtar.Trim();

        // Örnek dosyadaki yer tutucu metin gerçek anahtar sayılmaz.
        if (anahtar.Length == 0 || anahtar.Contains("BURAYA", StringComparison.OrdinalIgnoreCase))
            return null;

        return new GeminiAyarlari
        {
            ApiAnahtari = anahtar,
            Model = string.IsNullOrWhiteSpace(dosya?.Model) ? varsayilan.Model : dosya.Model.Trim(),
            ZamanAsimiSaniye = dosya is { ZamanAsimiSaniye: > 0 } ? dosya.ZamanAsimiSaniye : varsayilan.ZamanAsimiSaniye
        };
    }
}