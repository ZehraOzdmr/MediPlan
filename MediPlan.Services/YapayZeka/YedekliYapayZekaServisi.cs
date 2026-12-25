using System.Diagnostics;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Varliklar;

namespace MediPlan.Services.YapayZeka;

/// <summary>
/// Önce birincil servisi (örneğin internetteki Gemini) dener; hata olursa, internet yoksa
/// ya da süre dolarsa yedek servise (yerel analiz) geçer. Program bu yüzden hiçbir zaman "yapay zekâ çalışmıyor" demez.
/// </summary>
public class YedekliYapayZekaServisi : IYapayZekaServisi
{
    private readonly IYapayZekaServisi _birincil;
    private readonly IYapayZekaServisi _yedek;
    private IYapayZekaServisi? _sonKullanilan;

    /// <summary>Birincil servis çalışmayıp yedeğe geçildiyse nedeni (hata ayıklamak için).</summary>
    public string? SonHata { get; private set; }

    public YedekliYapayZekaServisi(IYapayZekaServisi birincil, IYapayZekaServisi yedek)
    {
        _birincil = birincil;
        _yedek = yedek;
    }

    /// <summary>
    /// Henüz bir çağrı yapılmadıysa "birincil + yedek" yazar; sonrasında son cevabı veren servisin adını gösterir.
    /// </summary>
    public string Ad
    {
        get
        {
            if (_sonKullanilan is not null)
                return _sonKullanilan.Ad;

            return ReferenceEquals(_birincil, _yedek)
                ? _birincil.Ad
                : $"{_birincil.Ad} (yedek: yerel analiz)";
        }
    }

    public async Task<PoliklinikOnerisi> PoliklinikOnerAsync(
        string sikayet,
        IReadOnlyList<Poliklinik> poliklinikler,
        int? hastaYasi = null)
    {
        try
        {
            PoliklinikOnerisi sonuc = await _birincil.PoliklinikOnerAsync(sikayet, poliklinikler, hastaYasi);
            _sonKullanilan = _birincil;
            return sonuc;
        }
        catch (DogrulamaHatasi)
        {
            // Kullanıcının hatası (örneğin boş şikâyet): yedeğe geçmenin anlamı yok.
            throw;
        }
        catch (Exception hata)
        {
            YedegeGec(hata);
            return await _yedek.PoliklinikOnerAsync(sikayet, poliklinikler, hastaYasi);
        }
    }

    public async Task<string> HastaGecmisiOzetleAsync(Hasta hasta, IReadOnlyList<Randevu> gecmis)
    {
        try
        {
            string sonuc = await _birincil.HastaGecmisiOzetleAsync(hasta, gecmis);
            _sonKullanilan = _birincil;
            return sonuc;
        }
        catch (Exception hata)
        {
            YedegeGec(hata);
            return await _yedek.HastaGecmisiOzetleAsync(hasta, gecmis);
        }
    }

    private void YedegeGec(Exception hata)
    {
        _sonKullanilan = _yedek;
        SonHata = hata.Message;

        // Visual Studio'da Çıktı penceresinde görünür; kullanıcıya gösterilmez.
        Debug.WriteLine("Yapay zekâ yedeğe düştü: " + hata.Message);
    }
}