using LinkPulse.Server.Configuration;
using LinkPulse.Server.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

namespace LinkPulse.Server.Security;

public sealed class GerenciadorTokenRedefinicaoSenha
{
    private readonly ITimeLimitedDataProtector _protetor;
    private readonly TimeSpan _validade;

    public GerenciadorTokenRedefinicaoSenha(
        IDataProtectionProvider protecaoDados,
        IOptions<ConfiguracaoEmail> configuracaoEmail)
    {
        _protetor = protecaoDados
            .CreateProtector("LinkPulse.PasswordReset.v1")
            .ToTimeLimitedDataProtector();
        _validade = TimeSpan.FromMinutes(Math.Clamp(
            configuracaoEmail.Value.MinutosValidadeRedefinicaoSenha,
            10,
            120));
    }

    public string Criar(Usuario usuario) =>
        _protetor.Protect($"{usuario.Id:N}|{usuario.SeloSeguranca}", _validade);

    public bool TentarLer(
        string? token,
        out Guid idConta,
        [NotNullWhen(true)] out string? seloSeguranca)
    {
        idConta = Guid.Empty;
        seloSeguranca = null;

        if (string.IsNullOrWhiteSpace(token))
            return false;

        try
        {
            string conteudo = _protetor.Unprotect(token, out _);
            string[] partes = conteudo.Split('|', 2, StringSplitOptions.None);
            if (partes.Length != 2 || !Guid.TryParseExact(partes[0], "N", out idConta))
                return false;

            seloSeguranca = partes[1];
            return !string.IsNullOrWhiteSpace(seloSeguranca);
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static bool SeloSegurancaConfere(string esperado, string recebido)
    {
        byte[] bytesEsperados = Encoding.UTF8.GetBytes(esperado);
        byte[] bytesRecebidos = Encoding.UTF8.GetBytes(recebido);
        return bytesEsperados.Length == bytesRecebidos.Length &&
               CryptographicOperations.FixedTimeEquals(bytesEsperados, bytesRecebidos);
    }
}
