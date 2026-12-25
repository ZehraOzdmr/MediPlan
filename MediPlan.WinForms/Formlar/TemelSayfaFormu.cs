using System;
using DevExpress.XtraEditors;

namespace MediPlan.WinForms.Formlar;

/// <summary>
/// Sekmelerde açılan bütün ekranların (hasta listesi, randevular, panel...) ortak atası.
/// Her ekran bu sınıftan türer, böylece ana pencere hepsini aynı şekilde yönetebilir.
/// </summary>
public abstract class TemelSayfaFormu : XtraForm
{
    protected TemelSayfaFormu(string baslik)
    {
        Text = baslik;
        ShowIcon = false;
    }

    /// <summary>
    /// Ekrandaki verileri yeniden yükler. Her ekran kendi verisini kendi yöntemiyle yenilemek
    /// için bu metodu ezer (override eder). Varsayılan hali hiçbir şey yapmaz.
    /// </summary>
    public virtual void Yenile()
    {
    }
}