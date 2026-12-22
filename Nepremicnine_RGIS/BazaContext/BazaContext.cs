using Microsoft.EntityFrameworkCore;

public class BazaContext : DbContext
{
    public BazaContext(DbContextOptions<BazaContext> options) : base(options){}


    public DbSet<Uporabnik> Uporabniki { get; set; }
    public DbSet<Oglas> Oglasi { get; set; }
    public DbSet<Povprasevanje> Povprasevanja { get; set; }
    public DbSet<Sporocilo> Sporocila { get; set; }
    public DbSet<Priljubljen> Priljubljeni { get; set; }
    public DbSet<ShranjenoIskanje> ShranjenaIskanja { get; set; }
    public DbSet<ZgodovinaIskanja> ZgodovinaIskanj { get; set; }
    public DbSet<OcenaNajemodajalca> OceneNajemodajalcev { get; set; }
    public DbSet<OcenaOglasa> OceneOglasov { get; set; }
    public DbSet<BlokiranUporabnik> BlokiraniUporabniki { get; set; }
    public DbSet<Prijava> Prijave { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
            modelBuilder.Entity<Uporabnik>()
        .HasIndex(u => u.UporabniskoIme)
        .IsUnique();

        modelBuilder.Entity<Priljubljen>()
            .HasKey(p => new { p.UporabnikId, p.OglasId });

        modelBuilder.Entity<BlokiranUporabnik>()
            .HasKey(b => new { b.BlokerId, b.BlokiranId });

        modelBuilder.Entity<BlokiranUporabnik>()
            .HasOne(b => b.Bloker).WithMany()
            .HasForeignKey(b => b.BlokerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BlokiranUporabnik>()
            .HasOne(b => b.Blokiran).WithMany()
            .HasForeignKey(b => b.BlokiranId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OcenaOglasa>()
            .HasOne(o => o.Avtor).WithMany()
            .HasForeignKey(o => o.AvtorId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OcenaOglasa>()
            .HasOne(o => o.Oglas).WithMany()
            .HasForeignKey(o => o.OglasId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OcenaOglasa>()
            .HasIndex(o => new { o.AvtorId, o.OglasId })
            .IsUnique();

        modelBuilder.Entity<OcenaNajemodajalca>()
            .HasOne(o => o.Avtor).WithMany()
            .HasForeignKey(o => o.AvtorId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OcenaNajemodajalca>()
            .HasOne(o => o.OcenjeniUporabnik).WithMany()
            .HasForeignKey(o => o.OcenjeniUporabnikId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OcenaNajemodajalca>()
            .HasIndex(o => new { o.AvtorId, o.OcenjeniUporabnikId })
            .IsUnique();
    }

}