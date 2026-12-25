using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Geçici panel ekranı. Özet kartları ve grafikler ileride buraya eklenecek.
/// </summary>
public class PanoFormu : TemelSayfaFormu
{
    public PanoFormu() : base("Panel")
    {
        var etiket = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Panel ekranı yakında burada olacak."
        };
        etiket.Appearance.Font = new Font("Segoe UI", 14f);
        etiket.Appearance.Options.UseFont = true;
        etiket.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        etiket.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        Controls.Add(etiket);
    }
}