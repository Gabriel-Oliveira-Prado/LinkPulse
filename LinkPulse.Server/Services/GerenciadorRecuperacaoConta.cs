using LinkPulse.Server.Dtos;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using Microsoft.AspNetCore.Identity;

namespace LinkPulse.Server.Services;

public sealed class GerenciadorRecuperacaoConta(
    IUsuario usuarioRepositorio,
    IPasswordHasher<Usuario> hasher,
    VerificadorTempoCredencial verificadorTempoCredencial,
    GerenciadorTokenRedefinicaoSenha gerenciadorToken,
    EmissorEmailAutenticacao emissorEmail,
    ILogger<GerenciadorRecuperacaoConta> logger)
{
    public async Task<bool> SolicitarRedefinicao(
        string email,
        CancellationToken cancellationToken)
    {
        if (!emissorEmail.Configurado)
            return false;

        var conta = await usuarioRepositorio.ConsultarPorEmail(
            CredenciaisUsuario.NormalizarEmail(email),
            cancellationToken);
        if (conta is null)
        {
            // Mantém um custo semelhante ao fluxo de uma conta conhecida.
            verificadorTempoCredencial.VerificarSenhaDesconhecida(email);
            return true;
        }

        string token = gerenciadorToken.Criar(conta);
        try
        {
            await emissorEmail.EnviarRedefinicao(
                new EmailRedefinicaoSenhaDTO(conta.Email, token),
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(
                exception,
                "Falha ao enviar a redefinição de senha da conta {IdConta}.",
                conta.Id);
        }

        return true;
    }

    public async Task<ResultadoCredenciais?> RedefinirSenha(
        string token,
        string novaSenha,
        bool vincularLinksVisitante,
        CancellationToken cancellationToken)
    {
        if (!gerenciadorToken.TentarLer(token, out Guid idConta, out string? seloSeguranca))
            return null;

        var conta = await usuarioRepositorio.ConsultarPorId(idConta, cancellationToken);
        if (conta is null ||
            !GerenciadorTokenRedefinicaoSenha.SeloSegurancaConfere(
                conta.SeloSeguranca,
                seloSeguranca))
        {
            return null;
        }

        return await AtualizarCredenciais(
            conta,
            novaSenha,
            vincularLinksVisitante,
            cancellationToken);
    }

    public async Task<ResultadoCredenciais?> RecuperarComCodigo(
        string email,
        string codigoRecuperacao,
        string novaSenha,
        bool vincularLinksVisitante,
        CancellationToken cancellationToken)
    {
        string codigoNormalizado =
            CredenciaisUsuario.NormalizarCodigoRecuperacao(codigoRecuperacao);
        var conta = await usuarioRepositorio.ConsultarPorEmail(
            CredenciaisUsuario.NormalizarEmail(email),
            cancellationToken);

        if (conta is null)
        {
            verificadorTempoCredencial.VerificarSenhaDesconhecida(codigoNormalizado);
            return null;
        }

        if (CredenciaisUsuario.VerificarCodigoRecuperacao(
                hasher,
                conta,
                codigoNormalizado) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return await AtualizarCredenciais(
            conta,
            novaSenha,
            vincularLinksVisitante,
            cancellationToken);
    }

    private async Task<ResultadoCredenciais> AtualizarCredenciais(
        Usuario conta,
        string novaSenha,
        bool vincularLinksVisitante,
        CancellationToken cancellationToken)
    {
        string novoCodigoRecuperacao = CredenciaisUsuario.CriarCodigoRecuperacao();
        conta.HashSenha = hasher.HashPassword(conta, novaSenha);
        conta.HashCodigoRecuperacao = hasher.HashPassword(
            conta,
            CredenciaisUsuario.NormalizarCodigoRecuperacao(novoCodigoRecuperacao));
        conta.SeloSeguranca = CredenciaisUsuario.CriarTokenAleatorio();
        conta.TentativasFalhasLogin = 0;
        conta.BloqueadoAte = null;

        await usuarioRepositorio.Salvar(
            conta,
            vincularLinksVisitante,
            cancellationToken);

        return new ResultadoCredenciais(conta, novoCodigoRecuperacao);
    }
}
