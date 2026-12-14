using Microsoft.EntityFrameworkCore;
using TurnosApi.Domain;

namespace TurnosApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Negocio> Negocios => Set<Negocio>();
    public DbSet<Servicio> Servicios => Set<Servicio>();
    public DbSet<Cita> Citas => Set<Cita>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(200).IsRequired();
            e.Property(u => u.Nombre).HasMaxLength(120).IsRequired();
        });

        modelBuilder.Entity<Negocio>(e =>
        {
            e.HasIndex(n => n.Slug).IsUnique();
            e.Property(n => n.Nombre).HasMaxLength(120).IsRequired();
            e.Property(n => n.Slug).HasMaxLength(120).IsRequired();
        });

        modelBuilder.Entity<Servicio>(e =>
        {
            e.Property(s => s.Nombre).HasMaxLength(120).IsRequired();
            e.Property(s => s.Precio).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Cita>(e =>
        {
            e.HasIndex(c => new { c.NegocioId, c.Inicio });
            e.Property(c => c.ClienteNombre).HasMaxLength(120).IsRequired();
            e.Property(c => c.ClienteTelefono).HasMaxLength(20).IsRequired();
            e.HasOne(c => c.Servicio).WithMany().HasForeignKey(c => c.ServicioId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
