namespace MediPlan.Domain.Yardimcilar;

/// <summary>
/// TC kimlik numarasının matematiksel olarak geçerli olup olmadığını kontrol eder.
/// </summary>
public static class TcKimlikDogrulayici
{
    public static bool GecerliMi(string? tcKimlikNo)
    {
        if (string.IsNullOrWhiteSpace(tcKimlikNo))
            return false;

        // 11 haneli ve sadece rakamlardan oluşmalı
        if (tcKimlikNo.Length != 11 || !tcKimlikNo.All(c => c is >= '0' and <= '9'))
            return false;

        // İlk hane 0 olamaz
        if (tcKimlikNo[0] == '0')
            return false;

        int[] hane = tcKimlikNo.Select(c => c - '0').ToArray();

        int tekHanelerToplami = hane[0] + hane[2] + hane[4] + hane[6] + hane[8];
        int ciftHanelerToplami = hane[1] + hane[3] + hane[5] + hane[7];

        // 10. hane kuralı
        int onuncuHane = ((tekHanelerToplami * 7 - ciftHanelerToplami) % 10 + 10) % 10;
        if (hane[9] != onuncuHane)
            return false;

        // 11. hane kuralı
        int onbirinciHane = hane.Take(10).Sum() % 10;
        return hane[10] == onbirinciHane;
    }
}