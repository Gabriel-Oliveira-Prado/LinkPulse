using LinkPulse.Server.Security;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Xunit;

namespace LinkPulse.Tests;

public sealed class PostgresRlsScopeTests
{
    [Fact]
    public void RequisicaoAdministrativa_UsaEscopoDoProprietario()
    {
        var contexto = CriarContexto("/api/v1/links", "proprietario-1");

        var resultado = PostgresRlsScope.Resolver(contexto);

        Assert.Equal(PostgresRlsScope.Proprietario, resultado.Escopo);
        Assert.Equal("proprietario-1", resultado.IdProprietario);
    }

    [Fact]
    public void Redirecionamento_UsaEscopoPublicoSemProprietario()
    {
        var contexto = CriarContexto("/r/exemplo");

        var resultado = PostgresRlsScope.Resolver(contexto);

        Assert.Equal(PostgresRlsScope.Publico, resultado.Escopo);
        Assert.Empty(resultado.IdProprietario);
    }

    [Fact]
    public void WorkerSemHttpContext_UsaEscopoInterno()
    {
        var resultado = PostgresRlsScope.Resolver(null);

        Assert.Equal(PostgresRlsScope.Interno, resultado.Escopo);
        Assert.Empty(resultado.IdProprietario);
    }

    [Fact]
    public void ApiSemSessao_UsaEscopoSemAcesso()
    {
        var contexto = CriarContexto("/api/v1/links");

        var resultado = PostgresRlsScope.Resolver(contexto);

        Assert.Equal(PostgresRlsScope.Nenhum, resultado.Escopo);
        Assert.Empty(resultado.IdProprietario);
    }

    private static DefaultHttpContext CriarContexto(string caminho, string? idProprietario = null)
    {
        var contexto = new DefaultHttpContext();
        contexto.Request.Path = caminho;
        if (idProprietario is not null)
        {
            contexto.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, idProprietario)],
                "teste"));
        }

        return contexto;
    }
}
