using MediPlan.Data.VeriTabani;
using MediPlan.Domain.Enumlar;
using MediPlan.Domain.Varliklar;
using MediPlan.Domain.Yardimcilar;

namespace MediPlan.Data.Baslangic;

/// <summary>
/// Program ilk açıldığında veritabanı boşsa örnek (demo) verileri ekler.
/// Böylece sunumda boş ekranla başlamayız.
/// </summary>
public static class VeriTohumlayici
{
    // Poliklinik adına göre örnek hasta şikâyetleri
    private static readonly Dictionary<string, string[]> Sikayetler = new()
    {
        ["Dahiliye"] = new[] { "Halsizlik ve yorgunluk", "Mide yanması", "Sık sık ateşlenme", "Kontrol muayenesi" },
        ["Kulak Burun Boğaz"] = new[] { "Kulak çınlaması", "Boğaz ağrısı ve yutma güçlüğü", "Burun tıkanıklığı", "Baş dönmesi" },
        ["Göz Hastalıkları"] = new[] { "Bulanık görme", "Gözlerde kızarıklık ve yanma", "Göz tansiyonu kontrolü" },
        ["Ortopedi"] = new[] { "Diz ağrısı", "Bel ve sırt ağrısı", "Ayak bileği burkulması", "Omuz ağrısı" },
        ["Çocuk Sağlığı"] = new[] { "Ateş ve öksürük", "İştahsızlık", "Aşı kontrolü", "Karın ağrısı" },
        ["Nöroloji"] = new[] { "Şiddetli baş ağrısı", "Uyuşma ve karıncalanma", "Unutkanlık", "Migren şikâyeti" },
        ["Kardiyoloji"] = new[] { "Çarpıntı", "Göğüs ağrısı", "Tansiyon yüksekliği", "Nefes darlığı" }
    };

    // Poliklinik adına göre örnek tanı, tedavi ve reçete
    private static readonly Dictionary<string, (string Tani, string Tedavi, string Recete)[]> Muayeneler = new()
    {
        ["Dahiliye"] = new[]
        {
            ("Üst solunum yolu enfeksiyonu", "Bol sıvı tüketimi ve istirahat", "Ateş düşürücü, gerekirse 5 gün"),
            ("Gastrit", "Baharatlı ve asitli gıdalardan kaçınma", "Mide koruyucu, günde 1 kez 4 hafta")
        },
        ["Kulak Burun Boğaz"] = new[]
        {
            ("Akut farenjit", "Ağrı kesici ve bol sıvı", "Gargara ve ağrı kesici"),
            ("Alerjik rinit", "Alerjenden uzak durma", "Burun spreyi, günde 2 kez")
        },
        ["Göz Hastalıkları"] = new[]
        {
            ("Kuru göz sendromu", "Ekran süresini azaltma", "Suni gözyaşı damlası"),
            ("Konjonktivit", "El hijyeni ve göz silme kuralları", "Antibiyotikli göz damlası")
        },
        ["Ortopedi"] = new[]
        {
            ("Lomber disk hernisi şüphesi", "Fizik tedavi ve egzersiz programı", "Kas gevşetici ve ağrı kesici"),
            ("Ayak bileği burkulması", "Atel ve istirahat", "Ağrı kesici, buz uygulaması")
        },
        ["Çocuk Sağlığı"] = new[]
        {
            ("Viral enfeksiyon", "İstirahat ve sıvı takviyesi", "Ateş düşürücü şurup"),
            ("Rutin büyüme kontrolü", "Beslenme önerileri verildi", "Vitamin D damlası")
        },
        ["Nöroloji"] = new[]
        {
            ("Gerilim tipi baş ağrısı", "Uyku düzeni ve stres yönetimi", "Ağrı kesici, ihtiyaç halinde"),
            ("Migren", "Tetikleyici faktörlerden kaçınma", "Migren atak tedavisi")
        },
        ["Kardiyoloji"] = new[]
        {
            ("Esansiyel hipertansiyon", "Tuz kısıtlaması ve düzenli yürüyüş", "Tansiyon ilacı, günde 1 kez"),
            ("Çarpıntı, ritim bozukluğu saptanmadı", "Kafein azaltılması", "Kontrol önerildi")
        }
    };

    public static void Tohumla(MediPlanVeriTabani veriTabani)
    {
        // Veritabanı dosyası ve tablolar yoksa oluşturur
        veriTabani.Database.EnsureCreated();

        // Zaten veri varsa tekrar ekleme
        if (veriTabani.Poliklinikler.Any())
            return;

        List<Poliklinik> poliklinikler = PoliklinikleriOlustur();
        List<Doktor> doktorlar = DoktorlariOlustur(poliklinikler);
        List<Hasta> hastalar = HastalariOlustur();
        List<Randevu> randevular = RandevulariOlustur(doktorlar, hastalar);
        List<Kullanici> kullanicilar = KullanicilariOlustur(doktorlar);

        veriTabani.Poliklinikler.AddRange(poliklinikler);
        veriTabani.Doktorlar.AddRange(doktorlar);
        veriTabani.Hastalar.AddRange(hastalar);
        veriTabani.Randevular.AddRange(randevular);
        veriTabani.Kullanicilar.AddRange(kullanicilar);

        veriTabani.SaveChanges();
        veriTabani.ChangeTracker.Clear();
    }

    private static List<Poliklinik> PoliklinikleriOlustur() => new()
    {
        new Poliklinik { Ad = "Dahiliye", Aciklama = "İç hastalıkları: halsizlik, ateş, mide ve genel kontrol" },
        new Poliklinik { Ad = "Kulak Burun Boğaz", Aciklama = "Kulak, burun ve boğaz hastalıkları: kulak çınlaması, baş dönmesi, boğaz ağrısı" },
        new Poliklinik { Ad = "Göz Hastalıkları", Aciklama = "Görme sorunları ve göz hastalıkları" },
        new Poliklinik { Ad = "Ortopedi", Aciklama = "Kemik, eklem ve kas hastalıkları: bel, diz ve omuz ağrıları" },
        new Poliklinik { Ad = "Çocuk Sağlığı", Aciklama = "18 yaş altı çocukların hastalıkları ve kontrolleri" },
        new Poliklinik { Ad = "Nöroloji", Aciklama = "Sinir sistemi hastalıkları: baş ağrısı, migren, uyuşma, unutkanlık" },
        new Poliklinik { Ad = "Kardiyoloji", Aciklama = "Kalp ve damar hastalıkları: çarpıntı, göğüs ağrısı, tansiyon" }
    };

    private static List<Doktor> DoktorlariOlustur(List<Poliklinik> poliklinikler)
    {
        Poliklinik Bul(string ad) => poliklinikler.First(p => p.Ad == ad);

        var doktorlar = new List<Doktor>
        {
            new() { Unvan = "Uzm. Dr.", Ad = "Mehmet", Soyad = "Yılmaz", OdaNo = "101", Telefon = "0532 100 00 01", Poliklinik = Bul("Dahiliye") },
            new() { Unvan = "Dr.", Ad = "Murat", Soyad = "Aydın", OdaNo = "102", Telefon = "0532 100 00 02", Poliklinik = Bul("Dahiliye") },
            new() { Unvan = "Doç. Dr.", Ad = "Zeynep", Soyad = "Demir", OdaNo = "103", Telefon = "0532 100 00 03", Poliklinik = Bul("Kulak Burun Boğaz") },
            new() { Unvan = "Op. Dr.", Ad = "Ali", Soyad = "Çelik", OdaNo = "104", Telefon = "0532 100 00 04", Poliklinik = Bul("Göz Hastalıkları") },
            new() { Unvan = "Prof. Dr.", Ad = "Elif", Soyad = "Şahin", OdaNo = "201", Telefon = "0532 100 00 05", Poliklinik = Bul("Ortopedi") },
            new() { Unvan = "Uzm. Dr.", Ad = "Hasan", Soyad = "Öztürk", OdaNo = "202", Telefon = "0532 100 00 06", Poliklinik = Bul("Çocuk Sağlığı") },
            new() { Unvan = "Doç. Dr.", Ad = "Selin", Soyad = "Aksoy", OdaNo = "203", Telefon = "0532 100 00 07", Poliklinik = Bul("Nöroloji") },
            new() { Unvan = "Uzm. Dr.", Ad = "Kerem", Soyad = "Başaran", OdaNo = "204", Telefon = "0532 100 00 08", Poliklinik = Bul("Kardiyoloji") }
        };

        // Poliklinik türüne göre bir randevunun kaç dakika sürdüğü
        var randevuSureleri = new Dictionary<string, int>
        {
            ["Dahiliye"] = 20,
            ["Kulak Burun Boğaz"] = 20,
            ["Göz Hastalıkları"] = 15,
            ["Ortopedi"] = 20,
            ["Çocuk Sağlığı"] = 15,
            ["Nöroloji"] = 30,
            ["Kardiyoloji"] = 20
        };

        DayOfWeek[] haftaIci =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday
        };

        foreach (Doktor doktor in doktorlar)
        {
            int sure = randevuSureleri[doktor.Poliklinik!.Ad];

            foreach (DayOfWeek gun in haftaIci)
            {
                // Sabah ve öğleden sonra olmak üzere iki çalışma bloğu
                doktor.CalismaSaatleri.Add(new CalismaSaati
                {
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(12, 0, 0),
                    RandevuSuresiDakika = sure
                });
                doktor.CalismaSaatleri.Add(new CalismaSaati
                {
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(13, 30, 0),
                    BitisSaati = new TimeSpan(17, 0, 0),
                    RandevuSuresiDakika = sure
                });
            }
        }

        return doktorlar;
    }

    private static List<Hasta> HastalariOlustur() => new()
    {
        new() { Ad = "Ayşe", Soyad = "Korkmaz", TcKimlikNo = "23451000016", DogumTarihi = new DateTime(1985, 3, 14), Cinsiyet = Cinsiyet.Kadin, KanGrubu = "A Rh+", Telefon = "0541 200 00 01", Adres = "Elazığ" },
        new() { Ad = "Mustafa", Soyad = "Polat", TcKimlikNo = "23451737158", DogumTarihi = new DateTime(1972, 7, 2), Cinsiyet = Cinsiyet.Erkek, KanGrubu = "0 Rh+", Telefon = "0541 200 00 02", Adres = "Elazığ" },
        new() { Ad = "Fatma", Soyad = "Yıldız", TcKimlikNo = "23452474236", DogumTarihi = new DateTime(1990, 11, 23), Cinsiyet = Cinsiyet.Kadin, KanGrubu = "B Rh+", Telefon = "0541 200 00 03", Adres = "Malatya" },
        new() { Ad = "Emre", Soyad = "Tekin", TcKimlikNo = "23453211304", DogumTarihi = new DateTime(2001, 5, 9), Cinsiyet = Cinsiyet.Erkek, KanGrubu = "AB Rh+", Telefon = "0541 200 00 04", Adres = "Elazığ" },
        new() { Ad = "Hatice", Soyad = "Çınar", TcKimlikNo = "23453948446", DogumTarihi = new DateTime(1958, 1, 30), Cinsiyet = Cinsiyet.Kadin, KanGrubu = "A Rh-", Telefon = "0541 200 00 05", Adres = "Bingöl", Alerjiler = "Penisilin alerjisi" },
        new() { Ad = "Burak", Soyad = "Güneş", TcKimlikNo = "23454685524", DogumTarihi = new DateTime(1995, 9, 17), Cinsiyet = Cinsiyet.Erkek, KanGrubu = "0 Rh-", Telefon = "0541 200 00 06", Adres = "Elazığ" },
        new() { Ad = "Elif Naz", Soyad = "Kurt", TcKimlikNo = "23455422692", DogumTarihi = new DateTime(2016, 4, 21), Cinsiyet = Cinsiyet.Kadin, KanGrubu = "B Rh+", Telefon = "0541 200 00 07", Adres = "Elazığ" },
        new() { Ad = "Yusuf Eren", Soyad = "Acar", TcKimlikNo = "23456159702", DogumTarihi = new DateTime(2019, 8, 12), Cinsiyet = Cinsiyet.Erkek, KanGrubu = "A Rh+", Telefon = "0541 200 00 08", Adres = "Elazığ" },
        new() { Ad = "Merve", Soyad = "Aksu", TcKimlikNo = "23456896812", DogumTarihi = new DateTime(1998, 12, 5), Cinsiyet = Cinsiyet.Kadin, KanGrubu = "0 Rh+", Telefon = "0541 200 00 09", Adres = "Tunceli" },
        new() { Ad = "İbrahim", Soyad = "Kaplan", TcKimlikNo = "23457633980", DogumTarihi = new DateTime(1965, 6, 18), Cinsiyet = Cinsiyet.Erkek, KanGrubu = "A Rh+", Telefon = "0541 200 00 10", Adres = "Elazığ", Alerjiler = "Aspirin alerjisi" },
        new() { Ad = "Sevgi", Soyad = "Doğan", TcKimlikNo = "23458371058", DogumTarihi = new DateTime(1980, 2, 27), Cinsiyet = Cinsiyet.Kadin, KanGrubu = "B Rh-", Telefon = "0541 200 00 11", Adres = "Elazığ" },
        new() { Ad = "Kemal", Soyad = "Özkan", TcKimlikNo = "23459108158", DogumTarihi = new DateTime(1949, 10, 3), Cinsiyet = Cinsiyet.Erkek, KanGrubu = "AB Rh-", Telefon = "0541 200 00 12", Adres = "Malatya" }
    };

    private static List<Randevu> RandevulariOlustur(List<Doktor> doktorlar, List<Hasta> hastalar)
    {
        var rastgele = new Random(2026);   // aynı sayı = her seferinde aynı demo verisi
        var randevular = new List<Randevu>();
        DateTime simdi = DateTime.Now;
        DateTime bugun = DateTime.Today;

        List<Hasta> yetiskinler = hastalar.Where(h => h.Yas >= 18).ToList();
        List<Hasta> cocuklar = hastalar.Where(h => h.Yas < 18).ToList();

        foreach (Doktor doktor in doktorlar)
        {
            string poliklinikAdi = doktor.Poliklinik!.Ad;
            List<Hasta> uygunHastalar = poliklinikAdi == "Çocuk Sağlığı" ? cocuklar : yetiskinler;

            // Bugünden 10 gün öncesi ile 10 gün sonrası arası
            for (int gunFarki = -10; gunFarki <= 10; gunFarki++)
            {
                DateTime gun = bugun.AddDays(gunFarki);
                if (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    continue;

                List<DateTime> tumSlotlar = doktor.GunlukSlotlar(gun);
                if (tumSlotlar.Count == 0)
                    continue;

                int sure = doktor.CalismaSaatleri.First(c => c.Gun == gun.DayOfWeek).RandevuSuresiDakika;
                int adet = rastgele.Next(2, 5);   // günde 2 ile 4 randevu

                List<DateTime> secilenSlotlar = tumSlotlar
                    .OrderBy(_ => rastgele.Next())
                    .Take(adet)
                    .OrderBy(s => s)
                    .ToList();

                foreach (DateTime baslangic in secilenSlotlar)
                {
                    var randevu = new Randevu
                    {
                        Hasta = uygunHastalar[rastgele.Next(uygunHastalar.Count)],
                        Doktor = doktor,
                        BaslangicZamani = baslangic,
                        BitisZamani = baslangic.AddMinutes(sure),
                        Sikayet = Sikayetler[poliklinikAdi][rastgele.Next(Sikayetler[poliklinikAdi].Length)]
                    };

                    DurumuBelirle(randevu, poliklinikAdi, rastgele, simdi);
                    randevular.Add(randevu);
                }
            }
        }

        return randevular;
    }

    private static void DurumuBelirle(Randevu randevu, string poliklinikAdi, Random rastgele, DateTime simdi)
    {
        if (randevu.BitisZamani < simdi)
        {
            // Geçmiş randevular
            int zar = rastgele.Next(100);
            if (zar < 82)
            {
                randevu.DurumDegistir(RandevuDurumu.Tamamlandi);

                var ornekler = Muayeneler[poliklinikAdi];
                var secilen = ornekler[rastgele.Next(ornekler.Length)];
                randevu.MuayeneKaydi = new MuayeneKaydi
                {
                    Tani = secilen.Tani,
                    Tedavi = secilen.Tedavi,
                    ReceteNotu = secilen.Recete
                };
            }
            else if (zar < 92)
            {
                randevu.DurumDegistir(RandevuDurumu.Gelmedi);
            }
            else
            {
                randevu.DurumDegistir(RandevuDurumu.IptalEdildi);
            }
        }
        else if (randevu.BaslangicZamani <= simdi)
        {
            // Şu anda süren randevu
            randevu.DurumDegistir(RandevuDurumu.Geldi);
        }
        else if (rastgele.Next(100) < 10)
        {
            // Gelecekteki randevulardan bir kısmı iptal edilmiş olsun
            randevu.DurumDegistir(RandevuDurumu.IptalEdildi);
        }
        // Diğerleri "Planlandi" olarak kalır
    }

    private static List<Kullanici> KullanicilariOlustur(List<Doktor> doktorlar)
    {
        // DEMO HESAPLARI: Sunumda giriş yapmak içindir, gerçek bir sistemde kullanılmaz.
        return new List<Kullanici>
        {
            new() { KullaniciAdi = "yonetici", ParolaOzeti = ParolaYoneticisi.Ozetle("Yonetici123!"), Rol = KullaniciRolu.Yonetici },
            new() { KullaniciAdi = "sekreter", ParolaOzeti = ParolaYoneticisi.Ozetle("Sekreter123!"), Rol = KullaniciRolu.Sekreter },
            new()
            {
                KullaniciAdi = "dr.yilmaz",
                ParolaOzeti = ParolaYoneticisi.Ozetle("Doktor123!"),
                Rol = KullaniciRolu.Doktor,
                Doktor = doktorlar.First(d => d.Soyad == "Yılmaz")
            },
            new()
            {
                KullaniciAdi = "dr.demir",
                ParolaOzeti = ParolaYoneticisi.Ozetle("Doktor123!"),
                Rol = KullaniciRolu.Doktor,
                Doktor = doktorlar.First(d => d.Soyad == "Demir")
            }
        };
    }
}