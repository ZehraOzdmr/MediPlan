using MediPlan.Domain.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace MediPlan.Data.VeriTabani;

/// <summary>
/// Programın veritabanıyla konuşan ana sınıf. Her DbSet bir tabloya karşılık gelir.
/// </summary>
public class MediPlanVeriTabani : DbContext
{
    public MediPlanVeriTabani(DbContextOptions<MediPlanVeriTabani> secenekler)
        : base(secenekler)
    {
    }

    public DbSet<Poliklinik> Poliklinikler => Set<Poliklinik>();
    public DbSet<Doktor> Doktorlar => Set<Doktor>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<Hasta> Hastalar => Set<Hasta>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneKaydi> MuayeneKayitlari => Set<MuayeneKaydi>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Hasta>(hasta =>
        {
            hasta.Property(h => h.Ad).HasMaxLength(50);
            hasta.Property(h => h.Soyad).HasMaxLength(50);
            hasta.Property(h => h.TcKimlikNo).HasMaxLength(11).IsRequired();
            hasta.HasIndex(h => h.TcKimlikNo).IsUnique();
            hasta.Property(h => h.Cinsiyet).HasConversion<string>();
        });

        modelBuilder.Entity<Doktor>(doktor =>
        {
            doktor.Property(d => d.Ad).HasMaxLength(50);
            doktor.Property(d => d.Soyad).HasMaxLength(50);
            doktor.HasOne(d => d.Poliklinik)
                  .WithMany(p => p.Doktorlar)
                  .HasForeignKey(d => d.PoliklinikId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CalismaSaati>(calismaSaati =>
        {
            calismaSaati.HasOne(c => c.Doktor)
                        .WithMany(d => d.CalismaSaatleri)
                        .HasForeignKey(c => c.DoktorId)
                        .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Randevu>(randevu =>
        {
            randevu.HasOne(r => r.Hasta)
                   .WithMany(h => h.Randevular)
                   .HasForeignKey(r => r.HastaId)
                   .OnDelete(DeleteBehavior.Restrict);

            randevu.HasOne(r => r.Doktor)
                   .WithMany()
                   .HasForeignKey(r => r.DoktorId)
                   .OnDelete(DeleteBehavior.Restrict);

            randevu.Property(r => r.Durum).HasConversion<string>();
            randevu.HasIndex(r => new { r.DoktorId, r.BaslangicZamani });
        });

        modelBuilder.Entity<MuayeneKaydi>(muayene =>
        {
            muayene.HasOne(m => m.Randevu)
                   .WithOne(r => r.MuayeneKaydi)
                   .HasForeignKey<MuayeneKaydi>(m => m.RandevuId)
                   .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Kullanici>(kullanici =>
        {
            kullanici.HasIndex(k => k.KullaniciAdi).IsUnique();
            kullanici.Property(k => k.Rol).HasConversion<string>();
            kullanici.HasOne(k => k.Doktor)
                     .WithMany()
                     .HasForeignKey(k => k.DoktorId)
                     .OnDelete(DeleteBehavior.SetNull);
        });
    }
}