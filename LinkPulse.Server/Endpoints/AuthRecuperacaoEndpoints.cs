using FluentValidation;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using System.Security.Claims;

namespace LinkPulse.Server.Endpoints;

public static partial class AuthEndpoints
{
    private static void MapearEndpointsRecuperacao(IEndpointRouteBuilder grupo)
    {
        grupo.MapPost("/forgot-password", SolicitarRedefinicao)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacao)
            .RequireRateLimiting("AccountPolicy")
            .WithName("v1_RequestPasswordReset")
            .WithSummary("Envia um link temporário para redefinir a senha");

        grupo.MapPost("/reset-password", RedefinirSenha)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacao)
            .RequireRateLimiting("AccountPolicy")
            .WithName("v1_ResetPassword")
            .WithSummary("Redefine a senha usando um link temporário de uso único");

        grupo.MapPost("/recover", RecuperarConta)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacao)
            .RequireRateLimiting("AccountPolicy")
            .WithName("v1_RecoverAccount")
            .WithSummary("Redefine a senha usando o código de recuperação e rotaciona o código");
    }

    private static async Task<IResult> SolicitarRedefinicao(
        EsqueciSenhaDTO requisicao,
        IValidator<EsqueciSenhaDTO> validador,
        GerenciadorRecuperacaoConta recuperacao,
        CancellationToken cancellationToken)
    {
        var validacao = await validador.ValidateAsync(requisicao, cancellationToken);
        if (!validacao.IsValid)
            return Results.ValidationProblem(validacao.ToDictionary());

        bool disponivel = await recuperacao.SolicitarRedefinicao(
            requisicao.Email!,
            cancellationToken);
        if (!disponivel)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Recuperação por e-mail indisponível",
                detail: "Configure o provedor de e-mail ou use seu código de recuperação.");
        }

        return RedefinicaoSolicitada();
    }

    private static async Task<IResult> RedefinirSenha(
        RedefinirSenhaDTO requisicao,
        IValidator<RedefinirSenhaDTO> validador,
        ClaimsPrincipal usuarioAtual,
        HttpContext contexto,
        GerenciadorRecuperacaoConta recuperacao,
        TimeProvider relogio,
        CancellationToken cancellationToken)
    {
        var validacao = await validador.ValidateAsync(requisicao, cancellationToken);
        if (!validacao.IsValid)
            return Results.ValidationProblem(validacao.ToDictionary());

        var resultado = await recuperacao.RedefinirSenha(
            requisicao.Token!,
            requisicao.NovaSenha!,
            vincularLinksVisitante: !TemConta(usuarioAtual),
            cancellationToken);
        if (resultado is null)
            return TokenRedefinicaoInvalido();

        await CriarSessao(
            contexto,
            resultado.Conta.IdProprietario,
            relogio,
            resultado.Conta);

        return Results.Ok(new
        {
            resultado.Conta.Email,
            codigoRecuperacao = resultado.CodigoRecuperacao
        });
    }

    private static async Task<IResult> RecuperarConta(
        RecuperarUsuarioDTO requisicao,
        IValidator<RecuperarUsuarioDTO> validador,
        ClaimsPrincipal usuarioAtual,
        HttpContext contexto,
        GerenciadorRecuperacaoConta recuperacao,
        TimeProvider relogio,
        CancellationToken cancellationToken)
    {
        var validacao = await validador.ValidateAsync(requisicao, cancellationToken);
        if (!validacao.IsValid)
            return RecuperacaoInvalida();

        var resultado = await recuperacao.RecuperarComCodigo(
            requisicao.Email!,
            requisicao.CodigoRecuperacao!,
            requisicao.NovaSenha!,
            vincularLinksVisitante: !TemConta(usuarioAtual),
            cancellationToken);
        if (resultado is null)
            return RecuperacaoInvalida();

        await CriarSessao(
            contexto,
            resultado.Conta.IdProprietario,
            relogio,
            resultado.Conta);

        return Results.Ok(new
        {
            resultado.Conta.Email,
            codigoRecuperacao = resultado.CodigoRecuperacao
        });
    }
}
