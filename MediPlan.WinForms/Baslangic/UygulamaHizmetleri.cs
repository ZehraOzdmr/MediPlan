using MediPlan.Data.Baslangic;
using MediPlan.Data.Depolar;
using MediPlan.Data.VeriTabani;
using MediPlan.Domain.Arayuzler;
using MediPlan.Services;
using MediPlan.Services.YapayZeka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.IO;

namespace MediPlan.WinForms.Baslangic;

/// <summary>
/// Programın bütün parçalarının birbirine bağlandığı yer.
/// "Hangi sınıfa ihtiyaç olursa onu kim hazırlayıp verecek?" sorusunun cevabı burada.
/// </summary>
public static class UygulamaHizmetleri
{
    private static ServiceProvider? _saglayici;

    /// <summary>
    /// Veritabanı dosyası kullanıcının AppData klasöründe durur.
    /// Proje klasörüne ve GitHub'a girmez.
    /// </summary>
    public static string VeriTabaniYolu { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MediPlan",
        "mediplan.db");

    /// <summary>
    /// İstenen sınıfın hazır örneğini verir. Örnek: UygulamaHizmetleri.Al&lt;HastaServisi&gt;()
    /// </summary>
    public static T Al<T>() where T : notnull
    {
        if (_saglayici is null)
            throw new InvalidOperationException("Hizmetler henüz kurulmadı. Önce Kur() çağrılmalı.");

        return _saglayici.GetRequiredService<T>();
    }

    /// <summary>
    /// Program açılırken bir kez çağrılır: sınıfları kaydeder, veritabanını hazırlar.
    /// </summary>
    public static void Kur()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(VeriTabaniYolu)!);

        var hizmetler = new ServiceCollection();

        // Veritabanı bağlantısı: uygulama boyunca tek bir tane kullanılır.
        hizmetler.AddSingleton(_ =>
        {
            var secenekler = new DbContextOptionsBuilder<MediPlanVeriTabani>()
                .UseSqlite($"Data Source={VeriTabaniYolu}")
                .Options;
            return new MediPlanVeriTabani(secenekler);
        });

        // Depolar: IDeposu<Hasta> istenirse Depo<Hasta> verilir. Doktor, Randevu... için de aynı kural.
        hizmetler.AddSingleton(typeof(IDeposu<>), typeof(Depo<>));

        // Şu an kimin giriş yaptığını tutan nesne.
        hizmetler.AddSingleton<OturumBilgisi>();

        // İş kuralları (servisler).
        hizmetler.AddSingleton<GirisServisi>();
        hizmetler.AddSingleton<HastaServisi>();
        hizmetler.AddSingleton<PoliklinikServisi>();
        hizmetler.AddSingleton<DoktorServisi>();
        hizmetler.AddSingleton<RandevuServisi>();
        hizmetler.AddSingleton<IstatistikServisi>();
  hizmetler.AddSingleton<IYapayZekaServisi, VarsayilanYapayZekaServisi>();
        // Yapay zeka: şimdilik yerel servis. Bulut servisine geçmek için sadece bu satır değişecek.
      

        _saglayici = hizmetler.BuildServiceProvider();

        // İlk açılışta tabloları oluşturur ve demo verisini yükler. Veri varsa dokunmaz.
        VeriTohumlayici.Tohumla(_saglayici.GetRequiredService<MediPlanVeriTabani>());
    }
}