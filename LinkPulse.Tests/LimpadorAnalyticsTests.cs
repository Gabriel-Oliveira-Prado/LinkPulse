using LinkPulse.Server.Data;
using LinkPulse.Server.Models;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Services;
using LinkPulse.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LinkPulse.Tests;

public sealed class LimpadorAnalyticsTests(LinkPulseWebFactory fabrica)
    : IClassFixture<LinkPulseWebFactory>
{
    [Fact(DisplayName = "Retenção deve apagar dados antigos de visitante e preservar os de conta")]
    public async Task Limpeza_RemoveSomenteAnalyticsExpiradosDeVisitante()
    {
        // As pendências precisam permanecer disponíveis para testar a retenção.
        await fabrica.PararProcessadorCliques();
        await using var escopo = fabrica.Services.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
        var agora = TimeProvider.System.GetUtcNow();

        string idProprietarioVisitante = $"guest-{Guid.NewGuid():N}";
        string idProprietarioConta = $"account-{Guid.NewGuid():N}";
        string email = $"retencao-{Guid.NewGuid():N}@example.com";
        Guid idConta = Guid.NewGuid();
        var linkVisitante = CriarLink(idProprietarioVisitante, $"g{Guid.NewGuid():N}"[..12], agora);
        var linkConta = CriarLink(idProprietarioConta, $"a{Guid.NewGuid():N}"[..12], agora);
        linkConta.IdUsuario = idConta;
        db.Usuarios.Add(new Usuario
        {
            Id = idConta,
            IdProprietario = idProprietarioConta,
            Email = email,
            EmailNormalizado = email.ToUpperInvariant(),
            HashSenha = "nao-utilizado-neste-teste",
            HashCodigoRecuperacao = "nao-utilizado-neste-teste",
            SeloSeguranca = Guid.NewGuid().ToString("N"),
            CriadoEm = agora
        });
        db.LinksEncurtados.AddRange(linkVisitante, linkConta);

        var cliqueAntigoVisitante = CriarClique(linkVisitante.Id, agora.AddDays(-181));
        var cliqueRecenteVisitante = CriarClique(linkVisitante.Id, agora.AddDays(-10));
        var cliqueAntigoConta = CriarClique(linkConta.Id, agora.AddDays(-500));
        var pendenteAntigoVisitante = CriarCliquePendente(linkVisitante.Id, agora.AddDays(-181));
        var pendenteAntigoConta = CriarCliquePendente(linkConta.Id, agora.AddDays(-500));
        db.Cliques.AddRange(cliqueAntigoVisitante, cliqueRecenteVisitante, cliqueAntigoConta);
        db.CliquesPendentes.AddRange(pendenteAntigoVisitante, pendenteAntigoConta);
        await db.SaveChangesAsync();

        var resultado = await LimpadorAnalytics.ExcluirAnalyticsExpiradosDeVisitantes(
            escopo.ServiceProvider.GetRequiredService<IClique>(),
            180,
            TimeProvider.System);

        Assert.Equal(1, resultado.CliquesExcluidos);
        Assert.Equal(1, resultado.PendentesExcluidos);
        Assert.False(await db.Cliques.AnyAsync(clique => clique.Id == cliqueAntigoVisitante.Id));
        Assert.True(await db.Cliques.AnyAsync(clique => clique.Id == cliqueRecenteVisitante.Id));
        Assert.True(await db.Cliques.AnyAsync(clique => clique.Id == cliqueAntigoConta.Id));
        Assert.False(await db.CliquesPendentes.AnyAsync(clique => clique.Id == pendenteAntigoVisitante.Id));
        Assert.True(await db.CliquesPendentes.AnyAsync(clique => clique.Id == pendenteAntigoConta.Id));

    }

    private static LinkEncurtado CriarLink(string idProprietario, string codigo, DateTimeOffset agora) => new()
    {
        Id = Guid.NewGuid(),
        IdProprietario = idProprietario,
        Codigo = codigo,
        UrlOriginal = "https://example.com",
        Etiquetas = "",
        CriadoEm = agora.AddDays(-600)
    };

    private static Clique CriarClique(Guid idLink, DateTimeOffset registradoEm) => new()
    {
        Id = Guid.NewGuid(),
        IdLink = idLink,
        RegistradoEm = registradoEm,
        TipoDispositivo = "Desktop"
    };

    private static CliquePendente CriarCliquePendente(Guid idLink, DateTimeOffset registradoEm) => new()
    {
        Id = Guid.NewGuid(),
        IdLink = idLink,
        RegistradoEm = registradoEm,
        TipoDispositivo = "Desktop"
    };
}
