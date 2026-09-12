using LinkPulse.Server.Security;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Xunit;

namespace LinkPulse.Tests;

public sealed class EscopoAcessoBancoTests
{
    [Fact]
    public void RequisicaoAdministrativa_UsaEscopoDoProprietario()
    {
        var contexto = CriarContexto("/api/v1/links", "proprietario-1");

        var resultado = EscopoAcessoBanco.Resolver(contexto);

        Assert.Equal(EscopoAcessoBanco.Proprietario, resultado.Escopo);
        Assert.Equal("proprietario-1", resultado.IdProprietario);
        Assert.Empty(resultado.IdUsuario);
    }

    [Fact]
    public void RequisicaoDeConta_EnviaUsuarioParaASessaoDoBanco()
    {
        Guid idUsuario = Guid.NewGuid();
        var contexto = CriarContexto("/api/v1/links", "proprietario-1", idUsuario);

        var resultado = EscopoAcessoBanco.Resolver(contexto);

        Assert.Equal(idUsuario.ToString(), resultado.IdUsuario);
    }

    [Fact]
    public void Redirecionamento_UsaEscopoPublicoSemProprietario()
    {
        var contexto = CriarContexto("/r/exemplo");

        var resultado = EscopoAcessoBanco.Resolver(contexto);

        Assert.Equal(EscopoAcessoBanco.Publico, resultado.Escopo);
        Assert.Empty(resultado.IdProprietario);
    }

    [Fact]
    public void WorkerSemHttpContext_UsaEscopoInterno()
    {
        var resultado = EscopoAcessoBanco.Resolver(null);

        Assert.Equal(EscopoAcessoBanco.Interno, resultado.Escopo);
        Assert.Empty(resultado.IdProprietario);
    }

    [Fact]
    public void ApiSemSessao_UsaEscopoSemAcesso()
    {
        var contexto = CriarContexto("/api/v1/links");

        var resultado = EscopoAcessoBanco.Resolver(contexto);

        Assert.Equal(EscopoAcessoBanco.Nenhum, resultado.Escopo);
        Assert.Empty(resultado.IdProprietario);
    }

    private static DefaultHttpContext CriarContexto(
        string caminho,
        string? idProprietario = null,
        Guid? idUsuario = null)
    {
        var contexto = new DefaultHttpContext();
        contexto.Request.Path = caminho;
        if (idProprietario is not null)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, idProprietario)
            };
            if (idUsuario.HasValue)
                claims.Add(new Claim(DefinicoesSessaoAnonima.TipoClaimIdConta, idUsuario.Value.ToString()));

            contexto.User = new ClaimsPrincipal(new ClaimsIdentity(
                claims,
                "teste"));
        }

        return contexto;
    }
}
