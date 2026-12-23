using System.Globalization;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;

namespace MediPlan.Services.YapayZeka;

/// <summary>
/// İnternet gerektirmeyen yedek sürüm: şikâyetteki anahtar kelimelere bakarak poliklinik önerir.
/// Bulut tabanlı servis çalışmazsa devreye girer.
/// </summary>
public class YerelYapayZekaServisi : IYapayZekaServisi
{
    public string Ad => "Yerel analiz (anahtar kelime)";

    private const string AcilMetni =
        "Bu belirtiler acil bir durumun işareti olabilir. Randevu beklemeden 112'yi arayın veya en yakın acil servise başvurun.";

    // Kural sırası önemlidir: eşit puanda üstteki kural kazanır. Genel poliklinik (Dahiliye) en sonda.
    // Anahtar kelimeler Türkçe harfsiz yazılır, çünkü şikâyet metni de aynı şekilde sadeleştirilir.
    private static readonly (string PoliklinikParcasi, string[] Anahtarlar)[] Kurallar =
    {
        ("noroloji", new[] { "bas agri", "basim agri", "migren", "uyusma", "uyusuyor", "karincalan", "unutkan", "titreme", "titriyor", "nobet", "denge" }),
        ("kardiyoloji", new[] { "carpinti", "gogus", "gogs", "kalp", "tansiyon", "nefes darl" }),
        ("kulak", new[] { "kulak", "kulag", "burun", "bogaz", "cinla", "cinli", "bas don", "basim don", "donuyor", "bademcik", "sinuz", "sinus", "geniz", "ses kisil", "horlama", "isitme" }),
        ("goz", new[] { "goz", "gorme", "goruyor", "bulanik", "sulanma", "gozluk" }),
        ("ortopedi", new[] { "diz", "belim", "bel agri", "sirt", "omuz", "kemik", "eklem", "kirik", "burkul", "bilek", "topuk", "boyun agri", "boynum", "kalca" }),
        ("dahiliye", new[] { "halsiz", "yorgun", "ates", "mide", "bulanti", "kusma", "karin", "ishal", "kabiz", "seker", "diyabet", "kontrol", "kilo" })
    };

    // Acil durum işareti olabilecek ifadeler
    private static readonly string[] AcilIfadeler =
    {
        "nefes alamiyorum", "nefes darl", "bilinc kayb", "bayildi", "bayilma", "felc",
        "konusamiyor", "yuzu kay", "kanama durmuyor", "siddetli kanama", "kalp krizi", "zehirlen"
    };

    public Task<PoliklinikOnerisi> PoliklinikOnerAsync(
        string sikayet,
        IReadOnlyList<Poliklinik> poliklinikler,
        int? hastaYasi = null)
    {
        if (string.IsNullOrWhiteSpace(sikayet))
            throw new DogrulamaHatasi("Lütfen hastanın şikâyetini yazın.");

        string metin = Sadelestir(sikayet);
        string? acilUyari = AcilMi(metin) ? AcilMetni : null;

        // 18 yaş altı hastalar için çocuk polikliniği önceliklidir
        if (hastaYasi is < 18)
        {
            Poliklinik? cocuk = Bul(poliklinikler, "cocuk");
            if (cocuk is not null)
                return Task.FromResult(new PoliklinikOnerisi(
                    cocuk.Id, cocuk.Ad, "Hasta 18 yaşın altında olduğu için çocuk polikliniği öneriliyor.", acilUyari, Ad));
        }

        Poliklinik? enUygun = null;
        int enYuksekPuan = 0;
        string gerekce = string.Empty;

        foreach (var (parca, anahtarlar) in Kurallar)
        {
            Poliklinik? aday = Bul(poliklinikler, parca);
            if (aday is null)
                continue;

            string[] eslesenler = anahtarlar.Where(a => metin.Contains(a)).ToArray();
            if (eslesenler.Length > enYuksekPuan)
            {
                enYuksekPuan = eslesenler.Length;
                enUygun = aday;
                gerekce = $"Şikâyette {aday.Ad} ile ilişkili ifadeler bulundu.";
            }
        }

        if (enUygun is not null)
            return Task.FromResult(new PoliklinikOnerisi(enUygun.Id, enUygun.Ad, gerekce, acilUyari, Ad));

        // Hiçbir kelime eşleşmediyse genel değerlendirme için Dahiliye
        Poliklinik? genel = Bul(poliklinikler, "dahiliye");
        if (genel is not null)
            return Task.FromResult(new PoliklinikOnerisi(
                genel.Id, genel.Ad, "Belirgin bir ifade bulunamadı, genel değerlendirme için öneriliyor.", acilUyari, Ad));

        return Task.FromResult(new PoliklinikOnerisi(
            null, string.Empty, "Uygun bir poliklinik bulunamadı.", acilUyari, Ad));
    }

    public Task<string> HastaGecmisiOzetleAsync(Hasta hasta, IReadOnlyList<Randevu> gecmis)
    {
        List<Randevu> muayeneler = gecmis
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToList();

        var satirlar = new List<string>
        {
            $"{hasta.TamAd}, {hasta.Yas} yaşında."
        };

        if (!string.IsNullOrWhiteSpace(hasta.Alerjiler))
            satirlar.Add($"Dikkat, kayıtlı alerji: {hasta.Alerjiler}.");

        if (muayeneler.Count == 0)
        {
            satirlar.Add("Tamamlanmış muayene kaydı bulunmuyor.");
            return Task.FromResult(string.Join(" ", satirlar));
        }

        satirlar.Add($"Toplam {muayeneler.Count} muayene kaydı var.");

        Randevu son = muayeneler[0];
        string sonTani = son.MuayeneKaydi?.Tani ?? "tanı girilmemiş";
        satirlar.Add($"Son muayene {son.BaslangicZamani:dd.MM.yyyy} tarihinde {son.Doktor?.Poliklinik?.Ad ?? "bilinmeyen poliklinik"} bölümünde yapıldı, tanı: {sonTani}.");

        var enSik = muayeneler
            .GroupBy(r => r.Doktor?.Poliklinik?.Ad ?? "Bilinmiyor")
            .OrderByDescending(g => g.Count())
            .First();
        satirlar.Add($"En sık başvurulan poliklinik: {enSik.Key} ({enSik.Count()} kez).");

        return Task.FromResult(string.Join(" ", satirlar));
    }

    private static bool AcilMi(string metin)
    {
        if (AcilIfadeler.Any(metin.Contains))
            return true;

        // "göğsümde ağrı", "göğüs ağrısı" gibi ifadeler
        bool gogus = metin.Contains("gogus") || metin.Contains("gogs");
        return gogus && metin.Contains("agri");
    }

    private static Poliklinik? Bul(IReadOnlyList<Poliklinik> poliklinikler, string adParcasi)
        => poliklinikler.FirstOrDefault(p => Sadelestir(p.Ad).Contains(adParcasi));

    // Küçük harfe çevirir ve Türkçe harfleri sadeleştirir: "Çınlama" → "cinlama"
    private static string Sadelestir(string metin)
        => metin.ToLower(CultureInfo.GetCultureInfo("tr-TR"))
            .Replace('ç', 'c').Replace('ş', 's').Replace('ğ', 'g')
            .Replace('ı', 'i').Replace('ö', 'o').Replace('ü', 'u');
}