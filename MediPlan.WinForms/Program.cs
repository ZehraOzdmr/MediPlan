using DevExpress.XtraEditors;
using MediPlan.WinForms.Baslangic;

namespace MediPlan.WinForms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // 1. Görünümü hazırla: turkuaz ana renk ve kayıtlı açık/koyu tema.
        TemaYoneticisi.Baslat();

        // 2. Hizmetleri kur, veritabanını hazırla ve demo verisini yükle.
        try
        {
            UygulamaHizmetleri.Kur();
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(
                "Program başlatılamadı:\n\n" + hata.Message + "\n\n" + hata.GetBaseException().Message,
                "MediPlan",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        // 3. Pencereyi aç. (Form1 geçici, yakında giriş formu gelecek.)
        Application.Run(new Form1());
    }
}