using FluentValidation;
using LinkPulse.Server.Domain;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace LinkPulse.Server.Endpoints;

public static partial class AuthEndpoints
{
    private static void MapearEndpointsConta(IEndpointRouteBuilder grupo)
    {
        grupo.MapPost("/register", Cadastrar)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacao)
            .RequireRateLimiting("AccountPolicy")
            .WithName("v1_RegisterAccount")
            .WithSummary("Transforma a sessão visitante em uma conta opcional");

        grupo.MapPost("/login", Entrar)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacao)
            .RequireRateLimiting("AccountPolicy")
            .WithName("v1_LoginAccount")
            .WithSummary("Entra em uma conta opcional e preserva links da sessão visitante");

        grupo.MapPost("/change-password", AlterarSenha)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacaoConta)
            .RequireRateLimiting("AccountPolicy")
            .WithName("v1_ChangePassword")
            .WithSummary("Altera a senha e invalida as demais sessões da conta");

        grupo.MapPost("/revoke-sessions", RevogarSessoes)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacaoConta)
            .WithName("v1_RevokeAccountSessions")
            .WithSummary("Invalida todas as sessões da conta e continua como visitante");

        grupo.MapDelete("/account", ExcluirConta)
            .RequireAuthorization(DefinicoesSessaoAnonima.PoliticaAutorizacaoConta)
            .RequireRateLimiting("AccountPolicy")
            .WithName("v1_DeleteAccount")
            .WithSummary("Exclui permanentemente a conta, seus links e analytics");
    }

    private static async Task<IResult> Cadastrar(
        CadastroUsuarioDTO requisicao,
        IValidator<CadastroUsuarioDTO> validador,
        ClaimsPrincipal usuarioAtual,
        HttpContext contexto,
        GerenciadorUsuarios usuarios,
        TimeProvider relogio,
        CancellationToken cancellationToken)
    {
        var validacao = await validador.ValidateAsync(requisicao, cancellationToken);
        if (!validacao.IsValid)
            return Results.ValidationProblem(validacao.ToDictionary());
        if (TemConta(usuarioAtual))
            return Conflito("Esta sessão já está vinculada a uma conta.");

        ResultadoCredenciais? resultado;
        try
        {
            resultado = await usuarios.Cadastrar(
                requisicao,
                DefinicoesSessaoAnonima.ObterIdProprietario(usuarioAtual),
                cancellationToken);
        }
        catch (EmailJaCadastradoException)
        {
            return Conflito("Este e-mail já está cadastrado.");
        }
        catch (SessaoJaVinculadaException)
        {
            return Conflito("Esta sessão já está vinculada a uma conta.");
        }

        if (resultado is null)
            return Conflito("Este e-mail já está cadastrado.");

        await CriarSessao(
            contexto,
            resultado.Conta.IdProprietario,
            relogio,
            resultado.Conta);

        return Results.Created("/api/v1/auth/session", new
        {
            resultado.Conta.Email,
            codigoRecuperacao = resultado.CodigoRecuperacao
        });
    }

    private static async Task<IResult> Entrar(
        LoginDTO requisicao,
        IValidator<LoginDTO> validador,
        ClaimsPrincipal usuarioAtual,
        HttpContext contexto,
        GerenciadorUsuarios usuarios,
        TimeProvider relogio,
        CancellationToken cancellationToken)
    {
        var validacao = await validador.ValidateAsync(requisicao, cancellationToken);
        if (!validacao.IsValid)
            return CredenciaisInvalidas();

        var resultado = await usuarios.Entrar(
            requisicao,
            vincularLinksVisitante: !TemConta(usuarioAtual),
            cancellationToken);

        if (resultado.Status == StatusLogin.CredenciaisInvalidas)
            return CredenciaisInvalidas();

        if (resultado.Status == StatusLogin.ContaBloqueada)
        {
            if (resultado.TentarNovamenteEm is { } tempoRestante)
            {
                contexto.Response.Headers.RetryAfter =
                    Math.Ceiling(tempoRestante.TotalSeconds).ToString();
            }

            return ContaBloqueada();
        }

        var conta = resultado.Conta
            ?? throw new InvalidOperationException("O login concluído não retornou a conta.");
        await CriarSessao(contexto, conta.IdProprietario, relogio, conta);
        return Results.NoContent();
    }

    private static async Task<IResult> AlterarSenha(
        AlterarSenhaDTO requisicao,
        IValidator<AlterarSenhaDTO> validador,
        ClaimsPrincipal usuarioAtual,
        HttpContext contexto,
        GerenciadorUsuarios usuarios,
        TimeProvider relogio,
        CancellationToken cancellationToken)
    {
        var validacao = await validador.ValidateAsync(requisicao, cancellationToken);
        if (!validacao.IsValid)
            return Results.ValidationProblem(validacao.ToDictionary());

        if (DefinicoesSessaoAnonima.ObterIdConta(usuarioAtual) is not { } idConta)
            return Results.Unauthorized();

        var resultado = await usuarios.AlterarSenha(idConta, requisicao, cancellationToken);
        if (resultado.Status == StatusOperacaoConta.ContaNaoEncontrada)
            return Results.Unauthorized();
        if (resultado.Status == StatusOperacaoConta.CredenciaisInvalidas)
            return CredenciaisInvalidas();

        var conta = resultado.Conta
            ?? throw new InvalidOperationException("A alteração da senha não retornou a conta.");
        await CriarSessao(contexto, conta.IdProprietario, relogio, conta);
        return Results.NoContent();
    }

    private static async Task<IResult> RevogarSessoes(
        ClaimsPrincipal usuarioAtual,
        HttpContext contexto,
        GerenciadorUsuarios usuarios,
        TimeProvider relogio,
        CancellationToken cancellationToken)
    {
        if (DefinicoesSessaoAnonima.ObterIdConta(usuarioAtual) is not { } idConta)
            return Results.Unauthorized();

        var status = await usuarios.RevogarSessoes(idConta, cancellationToken);
        if (status == StatusOperacaoConta.ContaNaoEncontrada)
            return Results.Unauthorized();

        await CriarSessao(contexto, CriarTokenAleatorio(), relogio);
        return Results.NoContent();
    }

    private static async Task<IResult> ExcluirConta(
        [FromBody] ExcluirUsuarioDTO requisicao,
        IValidator<ExcluirUsuarioDTO> validador,
        ClaimsPrincipal usuarioAtual,
        HttpContext contexto,
        GerenciadorUsuarios usuarios,
        TimeProvider relogio,
        CancellationToken cancellationToken)
    {
        var validacao = await validador.ValidateAsync(requisicao, cancellationToken);
        if (!validacao.IsValid)
            return Results.ValidationProblem(validacao.ToDictionary());

        if (DefinicoesSessaoAnonima.ObterIdConta(usuarioAtual) is not { } idConta)
            return Results.Unauthorized();

        var status = await usuarios.Excluir(
            idConta,
            requisicao.Senha!,
            cancellationToken);
        if (status == StatusOperacaoConta.ContaNaoEncontrada)
            return Results.Unauthorized();
        if (status == StatusOperacaoConta.CredenciaisInvalidas)
            return CredenciaisInvalidas();

        await CriarSessao(contexto, CriarTokenAleatorio(), relogio);
        return Results.NoContent();
    }
}
