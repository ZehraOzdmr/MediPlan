using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using System.IO;

namespace MediPlan.WinForms.Baslangic;

/// <summary>
/// Programın görünümünü yönetir: turkuaz ana renk ve açık/koyu tema.
/// Kullanıcının seçimi bilgisayarında saklanır, program sonraki açılışta aynı temayla başlar.
/// </summary>
public static class TemaYoneticisi
{
    // Turkuaz ana renk (#0D9488). DevExpress kontrolleri bunu vurgu rengi olarak kullanır.
    private static readonly Color AnaRenk = Color.FromArgb(13, 148, 136);

    // Tema seçimi veritabanıyla aynı klasörde, küçük bir metin dosyasında saklanır.
    private static readonly string AyarDosyasi = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MediPlan",
        "tema.txt");

    /// <summary>
    /// Şu an koyu tema açık mı? Dışarıdan okunur ama sadece bu sınıf değiştirebilir.
    /// </summary>
    public static bool KoyuMu { get; private set; }

    /// <summary>
    /// Program açılırken bir kez çağrılır: kayıtlı temayı okur, ana rengi ve temayı uygular.
    /// </summary>
    public static void Baslat()
    {
        KoyuMu = KayitliTemayiOku();
        WindowsFormsSettings.SetAccentColor(AnaRenk);
        Uygula();
    }

    /// <summary>
    /// Açık temadan koyuya ya da koyudan açığa geçer ve seçimi kaydeder.
    /// </summary>
    public static void Degistir()
    {
        KoyuMu = !KoyuMu;
        Uygula();
        Kaydet();
    }

    private static void Uygula()
    {
        if (KoyuMu)
            UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Darkness);
        else
            UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Default);
    }

    private static bool KayitliTemayiOku()
    {
        try
        {
            return File.Exists(AyarDosyasi) && File.ReadAllText(AyarDosyasi).Trim() == "koyu";
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void Kaydet()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AyarDosyasi)!);
            File.WriteAllText(AyarDosyasi, KoyuMu ? "koyu" : "acik");
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            // Ayar kaydedilemezse program çalışmaya devam eder, sadece seçim hatırlanmaz.
        }
    }
}