using LinkPulse.Server.Data;
using LinkPulse.Server.Models;
using LinkPulse.Server.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LinkPulse.Tests;

public sealed class AnalyticsRetentionServiceTests
{
    [Fact(DisplayName = "Retenção deve apagar dados antigos de visitante e preservar os de conta")]
    public async Task Cleanup_RemovesOnlyExpiredGuestAnalytics()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<LinkPulseDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new LinkPulseDbContext(options);
        await db.Database.EnsureCreatedAsync();

        string guestOwnerId = $"guest-{Guid.NewGuid():N}";
        string accountOwnerId = $"account-{Guid.NewGuid():N}";
        Guid accountId = Guid.NewGuid();
        var guestLink = CreateLink(guestOwnerId, $"g{Guid.NewGuid():N}"[..12]);
        var accountLink = CreateLink(accountOwnerId, $"a{Guid.NewGuid():N}"[..12]);
        accountLink.IdUsuario = accountId;
        db.Usuarios.Add(new Usuario
        {
            Id = accountId,
            IdProprietario = accountOwnerId,
            Email = "retention-user@example.com",
            EmailNormalizado = "RETENTION-USER@EXAMPLE.COM",
            HashSenha = "not-used-in-this-test",
            HashCodigoRecuperacao = "not-used-in-this-test",
            SeloSeguranca = Guid.NewGuid().ToString("N")
        });
        db.LinksEncurtados.AddRange(guestLink, accountLink);

        var oldGuestClick = CreateClick(guestLink.Id, DateTimeOffset.UtcNow.AddDays(-181));
        var recentGuestClick = CreateClick(guestLink.Id, DateTimeOffset.UtcNow.AddDays(-10));
        var oldAccountClick = CreateClick(accountLink.Id, DateTimeOffset.UtcNow.AddDays(-500));
        var oldGuestPending = CreateCliquePendente(guestLink.Id, DateTimeOffset.UtcNow.AddDays(-181));
        var oldAccountPending = CreateCliquePendente(accountLink.Id, DateTimeOffset.UtcNow.AddDays(-500));
        db.Cliques.AddRange(oldGuestClick, recentGuestClick, oldAccountClick);
        db.CliquesPendentes.AddRange(oldGuestPending, oldAccountPending);
        await db.SaveChangesAsync();

        var result = await AnalyticsRetentionService.DeleteExpiredGuestAnalyticsAsync(db, 180);

        Assert.Equal(1, result.CliquesExcluidos);
        Assert.Equal(1, result.PendentesExcluidos);
        Assert.False(await db.Cliques.AnyAsync(click => click.Id == oldGuestClick.Id));
        Assert.True(await db.Cliques.AnyAsync(click => click.Id == recentGuestClick.Id));
        Assert.True(await db.Cliques.AnyAsync(click => click.Id == oldAccountClick.Id));
        Assert.False(await db.CliquesPendentes.AnyAsync(click => click.Id == oldGuestPending.Id));
        Assert.True(await db.CliquesPendentes.AnyAsync(click => click.Id == oldAccountPending.Id));
    }

    private static LinkEncurtado CreateLink(string ownerId, string slug) => new()
    {
        Id = Guid.NewGuid(),
        IdProprietario = ownerId,
        Codigo = slug,
        UrlOriginal = "https://example.com",
        CriadoEm = DateTimeOffset.UtcNow.AddDays(-600)
    };

    private static Clique CreateClick(Guid linkId, DateTimeOffset timestamp) => new()
    {
        Id = Guid.NewGuid(),
        IdLink = linkId,
        RegistradoEm = timestamp,
        TipoDispositivo = "Desktop"
    };

    private static CliquePendente CreateCliquePendente(Guid linkId, DateTimeOffset timestamp) => new()
    {
        Id = Guid.NewGuid(),
        IdLink = linkId,
        RegistradoEm = timestamp,
        TipoDispositivo = "Desktop"
    };
}
