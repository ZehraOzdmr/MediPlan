using System.Security.Cryptography;

namespace MediPlan.Domain.Yardimcilar;

/// <summary>
/// Parolaları güvenli biçimde özetler (hash) ve doğrular. Parola asla düz yazı saklanmaz.
/// </summary>
public static class ParolaYoneticisi
{
    private const int TuzBoyutu = 16;
    private const int OzetBoyutu = 32;
    private const int TekrarSayisi = 100_000;

    /// <summary>
    /// Parolayı özetler. Sonuç "tuz.özet" biçiminde tek bir yazıdır.
    /// </summary>
    public static string Ozetle(string parola)
    {
        byte[] tuz = RandomNumberGenerator.GetBytes(TuzBoyutu);
        byte[] ozet = Rfc2898DeriveBytes.Pbkdf2(
            parola, tuz, TekrarSayisi, HashAlgorithmName.SHA256, OzetBoyutu);

        return $"{Convert.ToBase64String(tuz)}.{Convert.ToBase64String(ozet)}";
    }

    /// <summary>
    /// Girilen parola, kayıtlı özetle uyuşuyor mu kontrol eder.
    /// </summary>
    public static bool Dogrula(string parola, string kayitliOzet)
    {
        try
        {
            string[] parcalar = kayitliOzet.Split('.');
            if (parcalar.Length != 2)
                return false;

            byte[] tuz = Convert.FromBase64String(parcalar[0]);
            byte[] beklenen = Convert.FromBase64String(parcalar[1]);

            byte[] hesaplanan = Rfc2898DeriveBytes.Pbkdf2(
                parola, tuz, TekrarSayisi, HashAlgorithmName.SHA256, beklenen.Length);

            return CryptographicOperations.FixedTimeEquals(hesaplanan, beklenen);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}