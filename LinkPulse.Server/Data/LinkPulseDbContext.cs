using LinkPulse.Server.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace LinkPulse.Server.Data;

public class LinkPulseDbContext : DbContext
{
    public LinkPulseDbContext(DbContextOptions<LinkPulseDbContext> options) : base(options)
    {
    }

    public DbSet<LinkEncurtado> LinksEncurtados => Set<LinkEncurtado>();
    public DbSet<Clique> Cliques => Set<Clique>();
    public DbSet<CliquePendente> CliquesPendentes => Set<CliquePendente>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var dateTimeOffsetConverter = new DateTimeOffsetToStringConverter();

        if (Database.ProviderName?.Contains("Sqlite", StringComparison.Ordinal) == true)
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset?))
                        property.SetValueConverter(dateTimeOffsetConverter);
                }
            }
        }

        modelBuilder.Entity<LinkEncurtado>(entity =>
        {
            entity.ToTable("LinksEncurtados");
            entity.HasKey(e => e.Id).HasName("PK_LinksEncurtados");
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.IdUsuario).HasColumnName("IdUsuario");
            entity.Property(e => e.IdProprietario).HasColumnName("IdProprietario").IsRequired().HasMaxLength(64);
            entity.HasIndex(e => new { e.IdProprietario, e.CriadoEm })
                .HasDatabaseName("IX_LinksEncurtados_IdProprietario_CriadoEm");
            entity.Property(e => e.Codigo).HasColumnName("Codigo").IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.Codigo).HasDatabaseName("IX_LinksEncurtados_Codigo").IsUnique();

            entity.Property(e => e.UrlOriginal).HasColumnName("UrlOriginal").IsRequired().HasMaxLength(2048);
            entity.Property(e => e.DominioPersonalizado).HasColumnName("DominioPersonalizado").HasMaxLength(253);
            entity.Property(e => e.Pasta).HasColumnName("Pasta").HasMaxLength(80);
            entity.Property(e => e.Etiquetas).HasColumnName("Etiquetas").IsRequired().HasMaxLength(500);
            entity.Property(e => e.CriadoEm).HasColumnName("CriadoEm").IsRequired();
            entity.Property(e => e.ExpiraEm).HasColumnName("ExpiraEm");
            entity.Property(e => e.Ativo).HasColumnName("Ativo").IsRequired();

            entity.HasOne(e => e.Usuario)
                .WithMany(e => e.LinksEncurtados)
                .HasForeignKey(e => e.IdUsuario)
                .HasConstraintName("FK_LinksEncurtados_Usuarios_IdUsuario")
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Cliques)
                  .WithOne(c => c.LinkEncurtado)
                  .HasForeignKey(c => c.IdLink)
                  .HasConstraintName("FK_Cliques_LinksEncurtados_IdLink")
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.IdUsuario).HasDatabaseName("IX_LinksEncurtados_IdUsuario");
            entity.HasIndex(e => new { e.IdProprietario, e.Pasta })
                .HasDatabaseName("IX_LinksEncurtados_IdProprietario_Pasta");
            entity.HasIndex(e => new { e.DominioPersonalizado, e.Codigo })
                .HasDatabaseName("IX_LinksEncurtados_DominioPersonalizado_Codigo");
        });

        modelBuilder.Entity<Clique>(entity =>
        {
            entity.ToTable("Cliques");
            entity.HasKey(e => e.Id).HasName("PK_Cliques");
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.IdLink).HasColumnName("IdLink");
            entity.Property(e => e.RegistradoEm).HasColumnName("RegistradoEm");
            entity.Property(e => e.Referenciador).HasColumnName("Referenciador").HasMaxLength(500);
            entity.Property(e => e.TipoDispositivo).HasColumnName("TipoDispositivo").HasMaxLength(50);
            entity.Property(e => e.OrigemAcesso).HasColumnName("OrigemAcesso")
                .IsRequired().HasMaxLength(20).HasDefaultValue("direct");

            entity.HasIndex(e => new { e.IdLink, e.RegistradoEm })
                .HasDatabaseName("IX_Cliques_IdLink_RegistradoEm");
            entity.HasIndex(e => new { e.IdLink, e.OrigemAcesso })
                .HasDatabaseName("IX_Cliques_IdLink_OrigemAcesso");
        });

        modelBuilder.Entity<CliquePendente>(entity =>
        {
            entity.ToTable("CliquesPendentes");
            entity.HasKey(e => e.Id).HasName("PK_CliquesPendentes");
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.IdLink).HasColumnName("IdLink");
            entity.Property(e => e.RegistradoEm).HasColumnName("RegistradoEm");
            entity.Property(e => e.Referenciador).HasColumnName("Referenciador").HasMaxLength(500);
            entity.Property(e => e.TipoDispositivo).HasColumnName("TipoDispositivo").HasMaxLength(50);
            entity.Property(e => e.OrigemAcesso).HasColumnName("OrigemAcesso")
                .IsRequired().HasMaxLength(20).HasDefaultValue("direct");
            entity.HasIndex(e => e.RegistradoEm).HasDatabaseName("IX_CliquesPendentes_RegistradoEm");
            entity.HasIndex(e => e.IdLink).HasDatabaseName("IX_CliquesPendentes_IdLink");
            entity.HasOne(e => e.LinkEncurtado)
                .WithMany()
                .HasForeignKey(e => e.IdLink)
                .HasConstraintName("FK_CliquesPendentes_LinksEncurtados_IdLink")
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuarios");
            entity.HasKey(e => e.Id).HasName("PK_Usuarios");
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.IdProprietario).HasColumnName("IdProprietario").IsRequired().HasMaxLength(64);
            entity.HasIndex(e => e.IdProprietario).HasDatabaseName("IX_Usuarios_IdProprietario").IsUnique();
            entity.Property(e => e.Email).HasColumnName("Email").IsRequired().HasMaxLength(254);
            entity.Property(e => e.EmailNormalizado).HasColumnName("EmailNormalizado").IsRequired().HasMaxLength(254);
            entity.HasIndex(e => e.EmailNormalizado).HasDatabaseName("IX_Usuarios_EmailNormalizado").IsUnique();
            entity.Property(e => e.HashSenha).HasColumnName("HashSenha").IsRequired().HasMaxLength(512);
            entity.Property(e => e.HashCodigoRecuperacao).HasColumnName("HashCodigoRecuperacao").IsRequired().HasMaxLength(512);
            entity.Property(e => e.SeloSeguranca).HasColumnName("SeloSeguranca").IsRequired().HasMaxLength(64);
            entity.Property(e => e.TentativasFalhasLogin).HasColumnName("TentativasFalhasLogin").IsRequired();
            entity.Property(e => e.BloqueadoAte).HasColumnName("BloqueadoAte");
            entity.Property(e => e.CriadoEm).HasColumnName("CriadoEm").IsRequired();
        });
    }
}
