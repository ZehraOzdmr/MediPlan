using MediPlan.Domain.Hatalar;

namespace MediPlan.Domain.Temel;

/// <summary>
/// Hasta ve Doktor gibi insan nesnelerinin ortak atası.
/// </summary>
public abstract class Kisi : TemelVarlik
{
    // KAPSÜLLEME: alanlar private, dışarıdan sadece kontrollü özellikler üzerinden erişilir.
    private string _ad = string.Empty;
    private string _soyad = string.Empty;

    public string Ad
    {
        get => _ad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi("Ad boş bırakılamaz.");
            _ad = value.Trim();
        }
    }

    public string Soyad
    {
        get => _soyad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi("Soyad boş bırakılamaz.");
            _soyad = value.Trim();
        }
    }

    public string? Telefon { get; set; }

    public string? Eposta { get; set; }

    public string TamAd => $"{Ad} {Soyad}";

    // ÇOK BİÇİMLİLİK: her alt sınıf bu metodu kendine göre yazmak zorunda.
    public abstract string OzetBilgi();
}