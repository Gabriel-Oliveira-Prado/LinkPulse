using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace LinkPulse.Server.Endpoints;

public static partial class AuthEndpoints
{
    private static readonly TimeSpan DuracaoSessaoConta = TimeSpan.FromDays(30);
    private static readonly TimeSpan DuracaoSessaoVisitante = TimeSpan.FromDays(365);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup("/api/v1/auth")
            .WithTags("Authentication")
            .AddEndpointFilter<FiltroAntifalsificacao>();

        MapearEndpointsSessao(grupo);
        MapearEndpointsConta(grupo);
        MapearEndpointsRecuperacao(grupo);
        return rotas;
    }

    private static bool TemConta(ClaimsPrincipal usuario) =>
        usuario.HasClaim(claim => claim.Type == DefinicoesSessaoAnonima.TipoClaimIdConta);

    private static string CriarTokenAleatorio() =>
        CredenciaisUsuario.CriarTokenAleatorio();

    private static async Task CriarSessao(
        HttpContext contexto,
        string idProprietario,
        TimeProvider relogio,
        Usuario? conta = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, idProprietario) };
        if (conta is not null)
        {
            claims.Add(new Claim(ClaimTypes.Name, conta.Email));
            claims.Add(new Claim(DefinicoesSessaoAnonima.TipoClaimIdConta, conta.Id.ToString()));
            claims.Add(new Claim(DefinicoesSessaoAnonima.TipoClaimSeloSeguranca, conta.SeloSeguranca));
        }

        var identidade = new ClaimsIdentity(
            claims,
            DefinicoesSessaoAnonima.EsquemaAutenticacao);
        var principal = new ClaimsPrincipal(identidade);
        TimeSpan duracao = conta is null ? DuracaoSessaoVisitante : DuracaoSessaoConta;

        await contexto.SignInAsync(
            DefinicoesSessaoAnonima.EsquemaAutenticacao,
            principal,
            new AuthenticationProperties
            {
                AllowRefresh = true,
                IsPersistent = true,
                ExpiresUtc = relogio.GetUtcNow().Add(duracao)
            });
    }

    private static IResult CredenciaisInvalidas() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Não foi possível entrar",
        detail: "E-mail ou senha incorretos.");

    private static IResult RecuperacaoInvalida() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Não foi possível recuperar a conta",
        detail: "E-mail ou código de recuperação incorretos.");

    private static IResult TokenRedefinicaoInvalido() => Results.Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Link de redefinição inválido",
        detail: "Solicite um novo link. Este link expirou, já foi utilizado ou não é válido.");

    private static IResult RedefinicaoSolicitada() => Results.Accepted(value: new
    {
        mensagem = "Se houver uma conta com este e-mail, você receberá um link para redefinir a senha."
    });

    private static IResult ContaBloqueada() => Results.Problem(
        statusCode: StatusCodes.Status429TooManyRequests,
        title: "Conta temporariamente bloqueada",
        detail: "Aguarde 15 minutos antes de tentar entrar novamente ou use seu código de recuperação.");

    private static IResult Conflito(string detalhe) => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Não foi possível criar a conta",
        detail: detalhe);
}
