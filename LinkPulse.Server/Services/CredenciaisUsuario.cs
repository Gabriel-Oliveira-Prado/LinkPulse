using LinkPulse.Server.Models;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;

namespace LinkPulse.Server.Services;

internal static class CredenciaisUsuario
{
    public static PasswordVerificationResult VerificarSenha(
        IPasswordHasher<Usuario> hasher,
        Usuario usuario,
        string senha) =>
        string.IsNullOrWhiteSpace(usuario.HashSenha)
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(usuario, usuario.HashSenha, senha);

    public static PasswordVerificationResult VerificarCodigoRecuperacao(
        IPasswordHasher<Usuario> hasher,
        Usuario usuario,
        string codigo) =>
        string.IsNullOrWhiteSpace(usuario.HashCodigoRecuperacao)
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(usuario, usuario.HashCodigoRecuperacao, codigo);

    public static string CriarTokenAleatorio() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public static string CriarCodigoRecuperacao()
    {
        string valor = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        return string.Join(
            '-',
            Enumerable.Range(0, 4).Select(indice => valor.Substring(indice * 6, 6)));
    }

    public static string NormalizarCodigoRecuperacao(string codigo) =>
        codigo.Replace("-", string.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant();

    public static string NormalizarEmail(string email) =>
        email.Trim().Normalize().ToUpperInvariant();
}
