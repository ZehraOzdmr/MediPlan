using DevExpress.XtraEditors;
using MediPlan.Services;
using MediPlan.Services.YapayZeka;
using MediPlan.WinForms.Baslangic;
using MediPlan.WinForms.Formlar;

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

        // 3. Giriş penceresi, ardından ana pencere.
        //    Kullanıcı "Oturumu Kapat" derse giriş penceresi tekrar açılır.
        bool yenidenGiris;
        do
        {
            using (var girisFormu = new GirisFormu(UygulamaHizmetleri.Al<GirisServisi>()))
            {
                if (girisFormu.ShowDialog() != DialogResult.OK)
                    return; // giriş yapılmadan kapatıldı, program biter
            }

            var anaPencere = new AnaPencere(
                UygulamaHizmetleri.Al<OturumBilgisi>(),
                UygulamaHizmetleri.Al<GirisServisi>(),
                UygulamaHizmetleri.Al<IYapayZekaServisi>());

            Application.Run(anaPencere);
            yenidenGiris = anaPencere.YenidenGirisIstendi;
        }
        while (yenidenGiris);
    }
}