using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Açık olan liste ekranındaki tabloyu Excel veya PDF dosyasına aktarır.
/// Hangi ekran açıksa onun tablosunu bulur; bu yüzden ekranların kendi kodunda değişiklik gerekmez.
/// </summary>
public static class DisaAktarici
{
    public enum Bicim
    {
        Excel,
        Pdf
    }

    public static void Aktar(Form? ekran, Bicim bicim)
    {
        GridControl? tablo = ekran is null ? null : TabloBul(ekran);

        if (ekran is null || tablo is null)
        {
            XtraMessageBox.Show(
                "Dışa aktarılacak bir liste açık değil. Önce Hasta veya Randevu gibi bir liste ekranını açın.",
                "Dışa Aktar",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        bool excelMi = bicim == Bicim.Excel;
        string uzanti = excelMi ? "xlsx" : "pdf";

        using var kayitPenceresi = new SaveFileDialog
        {
            Title = excelMi ? "Excel dosyası olarak kaydet" : "PDF dosyası olarak kaydet",
            Filter = excelMi ? "Excel dosyası (*.xlsx)|*.xlsx" : "PDF dosyası (*.pdf)|*.pdf",
            DefaultExt = uzanti,
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"{GecerliDosyaAdi(ekran.Text)}_{DateTime.Now:yyyy-MM-dd}.{uzanti}"
        };

        if (kayitPenceresi.ShowDialog(ekran) != DialogResult.OK)
            return;

        string yol = kayitPenceresi.FileName;

        try
        {
            if (excelMi)
                tablo.ExportToXlsx(yol);
            else
                tablo.ExportToPdf(yol);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            // Çoğunlukla aynı adlı dosya Excel'de ya da PDF okuyucuda açıktır.
            XtraMessageBox.Show(
                ekran,
                "Dosya kaydedilemedi. Aynı adlı dosya başka bir programda açık olabilir; kapatıp tekrar deneyin.",
                "Dışa Aktar",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        DialogResult cevap = XtraMessageBox.Show(
            ekran,
            $"Dosya kaydedildi:\n{yol}\n\nŞimdi açılsın mı?",
            "Dışa Aktar",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (cevap == DialogResult.Yes)
            DosyayiAc(yol, ekran);
    }

    // Ekranın içindeki ilk tabloyu (GridControl) bulur; paneller iç içe olabileceği için kendini tekrar çağırır.
    private static GridControl? TabloBul(Control ust)
    {
        foreach (Control alt in ust.Controls)
        {
            if (alt is GridControl tablo)
                return tablo;

            GridControl? bulunan = TabloBul(alt);
            if (bulunan is not null)
                return bulunan;
        }

        return null;
    }

    private static string GecerliDosyaAdi(string ad)
    {
        char[] gecersiz = Path.GetInvalidFileNameChars();
        string temiz = string.Concat(ad.Where(c => !gecersiz.Contains(c))).Trim();
        return temiz.Length == 0 ? "Liste" : temiz.Replace(' ', '_');
    }

    private static void DosyayiAc(string yol, Form ekran)
    {
        try
        {
            Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            XtraMessageBox.Show(
                ekran,
                "Dosya açılamadı. Bu dosya türünü açan bir program yüklü olmayabilir.",
                "Dışa Aktar",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}