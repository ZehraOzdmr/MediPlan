using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Temel;
using MediPlan.Domain.Yardimcilar;

namespace MediPlan.Domain.Varliklar;

/// <summary>
/// Klinikte randevu alan hasta. Kisi sınıfından türer.
/// </summary>
public class Hasta : Kisi
{
    private string _tcKimlikNo = string.Empty;
    private DateTime _dogumTarihi;

    public string TcKimlikNo
    {
        get => _tcKimlikNo;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            if (!TcKimlikDogrulayici.GecerliMi(temiz))
                throw new DogrulamaHatasi("Geçersiz TC kimlik numarası.");
            _tcKimlikNo = temiz;
        }
    }

    public DateTime DogumTarihi
    {
        get => _dogumTarihi;
        set
        {
            if (value.Date > DateTime.Today)
                throw new DogrulamaHatasi("Doğum tarihi gelecekte olamaz.");
            _dogumTarihi = value.Date;
        }
    }

    public Cinsiyet Cinsiyet { get; set; }

    public string? KanGrubu { get; set; }

    public string? Adres { get; set; }

    public string? Alerjiler { get; set; }

    // Doğum tarihinden hesaplanır, veritabanında saklanmaz
    public int Yas
    {
        get
        {
            DateTime bugun = DateTime.Today;
            int yas = bugun.Year - DogumTarihi.Year;
            if (DogumTarihi.Date > bugun.AddYears(-yas))
                yas--;
            return yas;
        }
    }

    // Hastanın tüm randevuları
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    public override string OzetBilgi()
        => $"{TamAd} ({Yas} yaş) - TC: {TcKimlikNo}";
}