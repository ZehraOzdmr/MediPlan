# MediPlan – Klinik Randevu Yönetim Sistemi

Fırat Üniversitesi, Yazılım Mühendisliği – YMH219 Nesne Tabanlı Programlama dönem projesi.

**Hazırlayan:** Zehra ÖZDEMİR – 250541082

MediPlan, bir kliniğin hasta, doktor, poliklinik ve randevu işlerini tek bir masaüstü uygulamasında toplar. Sekreter randevu verir, doktor muayene kaydını girer, yönetici poliklinik ve doktorları yönetir. Poliklinik önerisi ve hasta geçmişi özeti için yapay zekâ (Google Gemini) kullanılır.

## Ekran görüntüleri

<img width="980" height="618" alt="Ekran görüntüsü 2026-12-27 133116" src="https://github.com/user-attachments/assets/935ab2f6-3841-46b6-8d96-17774802aee1" />
<img width="1912" height="1020" alt="Ekran görüntüsü 2026-12-26 220329" src="https://github.com/user-attachments/assets/006817e4-b3d3-44e6-8f17-45e74282805d" />
<img width="1917" height="1018" alt="Ekran görüntüsü 2026-12-26 220341" src="https://github.com/user-attachments/assets/05f09d33-e62e-4b15-80e3-a111b8edeabe" />
<img width="1917" height="1025" alt="Ekran görüntüsü 2026-12-26 220614" src="https://github.com/user-attachments/assets/e529b08b-bb21-4d3f-9e1a-0b828e7738b0" />
<img width="1397" height="912" alt="Ekran görüntüsü 2026-12-26 220140" src="https://github.com/user-attachments/assets/a186032d-1bf2-44fe-a00f-1541b3570be7" />
<img width="1910" height="1005" alt="Ekran görüntüsü 2026-12-26 220402" src="https://github.com/user-attachments/assets/24c32246-4122-4326-870d-8bc9b941f057" />
<img width="1917" height="1015" alt="Ekran görüntüsü 2026-12-26 220454" src="https://github.com/user-attachments/assets/bee8b727-5cf9-4ee0-a0d4-72065a86ae2d" />
<img width="1917" height="1017" alt="Ekran görüntüsü 2026-12-26 220632" src="https://github.com/user-attachments/assets/09e762b1-3fbd-4f59-a450-8981d3db79d5" />
<img width="1917" height="1010" alt="Ekran görüntüsü 2026-12-26 220648" src="https://github.com/user-attachments/assets/cae9cd34-3922-409a-98ed-5b382d4755e0" />
<img width="1917" height="1021" alt="Ekran görüntüsü 2026-12-26 220515" src="https://github.com/user-attachments/assets/d7640dad-35a4-4c10-8941-db929b611ca0" />


## Özellikler

- **Giriş ve roller:** Yönetici, Sekreter ve Doktor rolleri. Her rol yalnızca kendi ekranlarını görür; yetki kontrolü servis katmanında da yapılır.
- **Hasta yönetimi:** Ekleme, düzenleme, silme, arama. TC kimlik numarası ve doğum tarihi doğrulanır.
- **Randevu yönetimi:** Doktorun çalışma saatlerine göre müsait saatler, doktor ve hasta çakışma kontrolü, durum takibi (Planlandı, Geldi, Tamamlandı, İptal, Gelmedi). Tarih, doktor, durum ve hasta adına göre filtreleme.
- **Muayene:** Doktor günlük hasta listesini görür; tanı, tedavi ve reçete notu girer. Hastanın alerjisi uyarı olarak gösterilir.
- **Panel:** Bugünkü randevu, bekleyen randevu, kayıtlı hasta, aktif doktor ve gelmeme oranı kartları; günlük randevu, poliklinik dağılımı ve durum dağılımı grafikleri.
- **Yönetim:** Poliklinik ve doktor ekleme, düzenleme, silme. Doktor pasif yapılabilir.
- **Dışa aktarma:** Açık olan listeyi Excel (.xlsx) veya PDF olarak kaydetme.
- **Tema:** Turkuaz ana renkli açık ve koyu tema; seçim hatırlanır.
- **Yapay zekâ:** Şikâyete göre poliklinik önerisi ve doktor için hasta geçmişi özeti.

## Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil ve çatı | C#, .NET 10, Windows Forms |
| Arayüz | DevExpress WinForms 26.1 |
| Veritabanı | SQLite, Entity Framework Core 10 |
| Bağımlılık enjeksiyonu | Microsoft.Extensions.DependencyInjection |
| Yapay zekâ | Google Gemini (REST), yedek olarak yerel analiz |

## Mimari

Dört katmanlı bir çözüm; bağımlılık yukarıdan aşağıya doğrudur:

```
MediPlan.WinForms   Arayüz (formlar, tema, başlangıç ve bağımlılık kayıtları)
        │
MediPlan.Services   İş kuralları, yetkilendirme, yapay zekâ servisleri
        │
MediPlan.Data       EF Core DbContext, genel depo sınıfı, demo veri
        │
MediPlan.Domain     Varlıklar, enum'lar, arayüzler, özel hata sınıfları
```

## Nesne yönelimli programlama kavramlarının kodda yeri

| Kavram | Nerede |
|---|---|
| Soyut sınıf ve kalıtım | `TemelVarlik` → `Kisi` → `Hasta`, `Doktor` |
| Kapsülleme | `Kisi.Ad`, `Hasta.TcKimlikNo` gibi doğrulayan özellikler; `Randevu.Durum` yalnızca `DurumDegistir` ile değişir |
| Çok biçimlilik | `Kisi.OzetBilgi()` ezilir; `IYapayZekaServisi` iki ayrı sınıfla gerçeklenir; `TemelSayfaFormu.Yenile()` her ekranda farklı çalışır |
| Arayüz | `IDeposu<T>`, `IYapayZekaServisi` |
| Jenerik sınıf ve metot | `Depo<T>`, `SayfaAc<T>` |
| Koleksiyonlar ve LINQ | `List<T>`, `Dictionary<TKey, TValue>`, sorgular |
| Özel istisna sınıfları | `MediPlanHatasi` → `DogrulamaHatasi`, `RandevuCakismasiHatasi` |
| Bağımlılık enjeksiyonu | Servisler yapıcı metottan alınır; kayıtlar `UygulamaHizmetleri` içinde |
| Tasarım desenleri | Repository (`Depo<T>`), Decorator (`YedekliYapayZekaServisi`), fabrika temsilcileri |
| Asenkron programlama | Yapay zekâ çağrılarında `async/await` |

## Kurulum ve çalıştırma

**Gereksinimler:** Windows, Visual Studio (.NET 10 destekli), .NET 10 SDK ve **DevExpress WinForms 26.1**. DevExpress lisansı bu depoda yoktur; çalıştırmak için kendi DevExpress hesabınızla kurulmuş bir deneme veya akademik lisans gerekir.

1. Depoyu indirin ve çözümü Visual Studio ile açın.
2. NuGet paketlerinin geri yüklenmesini bekleyin.
3. Başlangıç projesi olarak `MediPlan.WinForms` seçili olsun ve **F5** ile çalıştırın.

İlk çalıştırmada veritabanı `%LocalAppData%\MediPlan\mediplan.db` konumunda otomatik oluşturulur ve demo verisi yüklenir (7 poliklinik, 8 doktor, 12 hasta, yaklaşık 300 randevu). Veritabanını sıfırlamak için uygulamayı kapatıp bu dosyayı silmek yeterlidir.

## Demo hesapları

Aşağıdakiler yalnızca deneme amaçlı **demo hesaplarıdır**; gerçek bir parola değildir.

| Rol | Kullanıcı adı | Parola |
|---|---|---|
| Yönetici | `yonetici` | `Yonetici123!` |
| Sekreter | `sekreter` | `Sekreter123!` |
| Doktor | `dr.yilmaz` | `Doktor123!` |
| Doktor | `dr.demir` | `Doktor123!` |

Parolalar veritabanında PBKDF2 ile özetlenerek saklanır.

## Yapay zekâ entegrasyonu

Uygulama iki yapay zekâ servisiyle çalışır:

- **Yerel analiz (varsayılan):** Anahtar kelime kurallarıyla çalışır, internet gerektirmez. Acil olabilecek belirtilerde (örneğin göğüs ağrısı) 112 uyarısı gösterir.
- **Google Gemini (isteğe bağlı):** API anahtarı tanımlanırsa önce Gemini kullanılır. İnternet yoksa, süre dolarsa veya hata olursa uygulama kesintisiz yerel analize geçer. Hangi servisin cevap verdiği ekranda ve durum çubuğunda yazar.

### Gemini'yi etkinleştirme

1. [Google AI Studio](https://aistudio.google.com) üzerinden ücretsiz bir API anahtarı alın.
2. `yapayzeka.ayarlar.ornek.json` dosyasını kopyalayıp adını `yapayzeka.ayarlar.json` yapın ve `%LocalAppData%\MediPlan` klasörüne koyun.
3. Dosyadaki `ApiAnahtari` alanına anahtarınızı, `Model` alanına AI Studio'da gördüğünüz model adını yazın.
4. Uygulamayı yeniden başlatın. Durum çubuğunda "Google Gemini (...)" yazmalıdır.

Alternatif olarak `GEMINI_API_KEY` ortam değişkeni de kullanılabilir.

```json
{
  "ApiAnahtari": "BURAYA_ANAHTARINIZI_YAZIN",
  "Model": "gemini-3.8-flash",
  "ZamanAsimiSaniye": 20
}
```

### Gizlilik ve güvenlik

- API anahtarı **depoda tutulmaz**. Ayar dosyası kullanıcının bilgisayarında (`%LocalAppData%`) durur ve `.gitignore` ile dışarıda bırakılmıştır.
- Buluta **hastanın adı, TC kimlik numarası ve telefonu gönderilmez** (KVKK). Yalnızca yaş, cinsiyet, kan grubu, alerji ve geçmiş muayene kayıtları (tarih, poliklinik, tanı, tedavi) gönderilir.
- Yapay zekâ çıktıları tıbbi tanı değildir; yalnızca yönlendirme ve özet amaçlıdır. Karar her zaman sekreter ve doktora aittir.

## Proje yapısı

```
MediPlan/
├── MediPlan.Domain/      Varlıklar, enum'lar, arayüzler, hata sınıfları
├── MediPlan.Data/        DbContext, genel depo, demo veri
├── MediPlan.Services/    İş kuralları ve yapay zekâ servisleri
├── MediPlan.WinForms/    DevExpress arayüzü
├── yapayzeka.ayarlar.ornek.json
└── README.md
```

## Bilinen sınırlılıklar

- Doktor çalışma saatlerini düzenleyen bir ekran yoktur; yeni doktora hafta içi 09:00–12:00 ve 13:30–17:00 saatleri otomatik atanır.
- Yeni eklenen doktor için giriş hesabı oluşturma ekranı yoktur; giriş hesapları demo verisiyle gelir.
- Randevular takvim görünümünde değil liste olarak gösterilir.

## Yapay zekâ araçlarının kullanımı

Geliştirme sürecinde Claude (Anthropic) yapay zekâ asistanı, mimari tartışma, kod önerisi ve hata ayıklama için danışman olarak kullanılmıştır. Tasarım kararları, kodun projeye yerleştirilmesi, derlenmesi ve test edilmesi geliştirici tarafından yapılmıştır. Uygulamanın içindeki yapay zekâ özellikleri ise yukarıda anlatılan Gemini ve yerel analiz servisleridir.
