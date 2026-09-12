using LinkPulse.Server.Domain;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Security;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;

namespace LinkPulse.Server.Endpoints;

public static partial class AuthEndpoints
{
    private static void MapearEndpointsSessao(IEndpointRouteBuilder grupo)
    {
        grupo.MapGet("/csrf", EmitirTokenCsrf)
            .AllowAnonymous()
            .WithName("v1_GetCsrfToken")
            .WithSummary("Emite um token CSRF para a sessão do navegador");

        grupo.MapPost("/session", CriarSessaoVisitante)
            .AllowAnonymous()
            .RequireRateLimiting("SessionPolicy")
            .WithName("v1_CreateAnonymousSession")
            .WithSummary("Cria automaticamente uma sessão visitante para o navegador");

        grupo.MapGet("/session", ObterSessao)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacao)
            .WithName("v1_GetSession")
            .WithSummary("Valida a sessão e informa se ela pertence a uma conta");

        grupo.MapPost("/logout", Sair)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacao)
            .WithName("v1_LogoutAccount")
            .WithSummary("Sai da conta e continua usando o LinkPulse como visitante");
    }

    private static IResult EmitirTokenCsrf(
        HttpContext contexto,
        IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(contexto);
        contexto.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new { token = tokens.RequestToken });
    }

    private static async Task<IResult> CriarSessaoVisitante(
        HttpContext contexto,
        TimeProvider relogio)
    {
        string? idProprietario = contexto.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (contexto.User.Identity?.IsAuthenticated != true || idProprietario is null)
            await CriarSessao(contexto, CriarTokenAleatorio(), relogio);

        return Results.NoContent();
    }

    private static IResult ObterSessao(
        ClaimsPrincipal usuario,
        IConfiguration configuracao)
    {
        bool visitante = !TemConta(usuario);
        return Results.Ok(new SessaoDTO(
            autenticado: true,
            visitante,
            usuario.Identity?.Name,
            visitante ? LimitesUso.LinksVisitante : null,
            visitante
                ? ConfiguracaoPrivacidade.DiasRetencaoAnalytics(configuracao)
                : null));
    }

    private static async Task<IResult> Sair(
        HttpContext contexto,
        TimeProvider relogio)
    {
        await CriarSessao(contexto, CriarTokenAleatorio(), relogio);
        return Results.NoContent();
    }
}
