using LinkPulse.Server.Domain;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using Microsoft.AspNetCore.Identity;
using Npgsql;

namespace LinkPulse.Server.Services;

public sealed class GerenciadorUsuarios(
    IUsuario usuarioRepositorio,
    IPasswordHasher<Usuario> hasher,
    VerificadorTempoCredencial verificadorTempoCredencial,
    LinkCache cache,
    TimeProvider relogio)
{
    private const int MaximoTentativasLogin = 5;
    private static readonly TimeSpan DuracaoBloqueio = TimeSpan.FromMinutes(15);

    public async Task<ResultadoCredenciais?> Cadastrar(
        CadastroUsuarioDTO requisicao,
        string idProprietario,
        CancellationToken cancellationToken)
    {
        string email = requisicao.Email!.Trim();
        string emailNormalizado = CredenciaisUsuario.NormalizarEmail(email);
        if (await usuarioRepositorio.EmailExiste(emailNormalizado, cancellationToken))
            return null;

        string codigoRecuperacao = CredenciaisUsuario.CriarCodigoRecuperacao();
        var conta = new Usuario
        {
            Id = Guid.NewGuid(),
            IdProprietario = idProprietario,
            Email = email,
            EmailNormalizado = emailNormalizado,
            SeloSeguranca = CredenciaisUsuario.CriarTokenAleatorio(),
            CriadoEm = relogio.GetUtcNow()
        };
        conta.HashSenha = hasher.HashPassword(conta, requisicao.Senha!);
        conta.HashCodigoRecuperacao = hasher.HashPassword(
            conta,
            CredenciaisUsuario.NormalizarCodigoRecuperacao(codigoRecuperacao));

        try
        {
            await usuarioRepositorio.Cadastrar(conta, cancellationToken);
        }
        catch (PostgresException exception) when (
            exception.SqlState == PostgresErrorCodes.UniqueViolation &&
            exception.ConstraintName == "IX_Usuarios_EmailNormalizado")
        {
            throw new EmailJaCadastradoException(exception);
        }
        catch (PostgresException exception) when (
            exception.SqlState == PostgresErrorCodes.UniqueViolation &&
            exception.ConstraintName == "IX_Usuarios_IdProprietario")
        {
            throw new SessaoJaVinculadaException(exception);
        }

        return new ResultadoCredenciais(conta, codigoRecuperacao);
    }

    public async Task<ResultadoLogin> Entrar(
        LoginDTO requisicao,
        bool vincularLinksVisitante,
        CancellationToken cancellationToken)
    {
        var conta = await usuarioRepositorio.ConsultarPorEmail(
            CredenciaisUsuario.NormalizarEmail(requisicao.Email!),
            cancellationToken);
        if (conta is null)
        {
            verificadorTempoCredencial.VerificarSenhaDesconhecida(requisicao.Senha!);
            return new ResultadoLogin(StatusLogin.CredenciaisInvalidas);
        }

        DateTimeOffset agora = relogio.GetUtcNow();
        if (conta.BloqueadoAte is { } bloqueadoAte && bloqueadoAte > agora)
        {
            return new ResultadoLogin(
                StatusLogin.ContaBloqueada,
                TentarNovamenteEm: bloqueadoAte - agora);
        }

        var resultadoSenha = CredenciaisUsuario.VerificarSenha(
            hasher,
            conta,
            requisicao.Senha!);
        if (resultadoSenha == PasswordVerificationResult.Failed)
        {
            conta.TentativasFalhasLogin++;
            if (conta.TentativasFalhasLogin >= MaximoTentativasLogin)
            {
                conta.TentativasFalhasLogin = 0;
                conta.BloqueadoAte = agora.Add(DuracaoBloqueio);
            }

            await usuarioRepositorio.Salvar(conta, false, cancellationToken);
            return conta.BloqueadoAte > agora
                ? new ResultadoLogin(
                    StatusLogin.ContaBloqueada,
                    TentarNovamenteEm: conta.BloqueadoAte - agora)
                : new ResultadoLogin(StatusLogin.CredenciaisInvalidas);
        }

        conta.TentativasFalhasLogin = 0;
        conta.BloqueadoAte = null;
        if (resultadoSenha == PasswordVerificationResult.SuccessRehashNeeded)
            conta.HashSenha = hasher.HashPassword(conta, requisicao.Senha!);

        await usuarioRepositorio.Salvar(
            conta,
            vincularLinksVisitante,
            cancellationToken);

        return new ResultadoLogin(StatusLogin.Sucesso, conta);
    }

    public async Task<ResultadoOperacaoConta> AlterarSenha(
        Guid idConta,
        AlterarSenhaDTO requisicao,
        CancellationToken cancellationToken)
    {
        var conta = await usuarioRepositorio.ConsultarPorId(idConta, cancellationToken);
        if (conta is null)
            return new ResultadoOperacaoConta(StatusOperacaoConta.ContaNaoEncontrada);

        if (CredenciaisUsuario.VerificarSenha(
                hasher,
                conta,
                requisicao.SenhaAtual!) == PasswordVerificationResult.Failed)
        {
            return new ResultadoOperacaoConta(StatusOperacaoConta.CredenciaisInvalidas);
        }

        conta.HashSenha = hasher.HashPassword(conta, requisicao.NovaSenha!);
        conta.SeloSeguranca = CredenciaisUsuario.CriarTokenAleatorio();
        await usuarioRepositorio.Salvar(conta, false, cancellationToken);

        return new ResultadoOperacaoConta(StatusOperacaoConta.Sucesso, conta);
    }

    public async Task<StatusOperacaoConta> RevogarSessoes(
        Guid idConta,
        CancellationToken cancellationToken)
    {
        var conta = await usuarioRepositorio.ConsultarPorId(idConta, cancellationToken);
        if (conta is null)
            return StatusOperacaoConta.ContaNaoEncontrada;

        conta.SeloSeguranca = CredenciaisUsuario.CriarTokenAleatorio();
        await usuarioRepositorio.Salvar(conta, false, cancellationToken);
        return StatusOperacaoConta.Sucesso;
    }

    public async Task<StatusOperacaoConta> Excluir(
        Guid idConta,
        string senha,
        CancellationToken cancellationToken)
    {
        var conta = await usuarioRepositorio.ConsultarPorId(idConta, cancellationToken);
        if (conta is null)
            return StatusOperacaoConta.ContaNaoEncontrada;

        if (CredenciaisUsuario.VerificarSenha(hasher, conta, senha) ==
            PasswordVerificationResult.Failed)
        {
            return StatusOperacaoConta.CredenciaisInvalidas;
        }

        await usuarioRepositorio.Excluir(conta.Id, cancellationToken);
        await cache.Limpar();
        return StatusOperacaoConta.Sucesso;
    }
}