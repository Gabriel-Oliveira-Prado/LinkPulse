using LinkPulse.Server.Models;
using Microsoft.AspNetCore.Identity;

namespace LinkPulse.Server.Security;

public sealed class AuthCredentialTimingService
{
    private readonly Usuario _usuarioFicticio;
    private readonly string _hashSenhaFicticia;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public AuthCredentialTimingService(IPasswordHasher<Usuario> passwordHasher)
    {
        _passwordHasher = passwordHasher;
        _usuarioFicticio = new Usuario
        {
            Id = Guid.Empty,
            IdProprietario = new string('0', 64),
            Email = "timing-placeholder@linkpulse.invalid",
            EmailNormalizado = "TIMING-PLACEHOLDER@LINKPULSE.INVALID",
            HashSenha = string.Empty,
            HashCodigoRecuperacao = string.Empty,
            SeloSeguranca = new string('0', 64)
        };
        _hashSenhaFicticia = passwordHasher.HashPassword(
            _usuarioFicticio,
            "timing-placeholder-password");
    }

    public void VerificarSenhaDesconhecida(string senha) =>
        _passwordHasher.VerifyHashedPassword(_usuarioFicticio, _hashSenhaFicticia, senha);
}
