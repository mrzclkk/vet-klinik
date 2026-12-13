using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarının ayarları için gerekli
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>()
            .HasIndex(user => user.McpApiKeyHash)
            .IsUnique();

        // Başlangıç verisi
        builder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Muayene", SureDakika = 30, Ucret = 500 },
            new Hizmet { Id = 2, Ad = "Aşı", SureDakika = 15, Ucret = 400 },
            new Hizmet { Id = 3, Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 3500 },
            new Hizmet { Id = 4, Ad = "Diş temizliği", SureDakika = 45, Ucret = 1500 },
            new Hizmet { Id = 5, Ad = "Tıraş ve bakım", SureDakika = 60, Ucret = 800 });

        builder.Entity<UzmanlikAlani>().HasData(
            new UzmanlikAlani { Id = 1, Ad = "Küçük hayvan" },
            new UzmanlikAlani { Id = 2, Ad = "Egzotik hayvan" },
            new UzmanlikAlani { Id = 3, Ad = "Cerrahi" },
            new UzmanlikAlani { Id = 4, Ad = "Dermatoloji" });

        // Bir güne tek çalışma saati kaydı
        builder.Entity<CalismaSaati>()
            .HasIndex(c => c.Gun)
            .IsUnique();

        builder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip)
            .WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId);

        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithOne()
            .HasForeignKey<Veteriner>(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        // Randevusu olan hekim, hizmet veya hayvan silinemez
        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany(h => h.Randevular)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(h => h.Randevular)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
