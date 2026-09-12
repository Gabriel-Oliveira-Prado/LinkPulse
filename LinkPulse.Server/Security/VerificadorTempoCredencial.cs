using LinkPulse.Server.Models;
using Microsoft.AspNetCore.Identity;

namespace LinkPulse.Server.Security;

public sealed class VerificadorTempoCredencial
{
    private readonly Usuario _usuarioFicticio;
    private readonly string _hashSenhaFicticia;
    private readonly IPasswordHasher<Usuario> _hasherSenha;

    public VerificadorTempoCredencial(IPasswordHasher<Usuario> hasherSenha)
    {
        _hasherSenha = hasherSenha;
        _usuarioFicticio = new Usuario
        {
            Id = Guid.Empty,
            IdProprietario = new string('0', 64),
            Email = "timing-placeholder@linkpulse.invalid",
            EmailNormalizado = "TIMING-PLACEHOLDER@LINKPULSE.INVALID",
            SeloSeguranca = new string('0', 64)
        };
        _hashSenhaFicticia = hasherSenha.HashPassword(
            _usuarioFicticio,
            "timing-placeholder-password");
    }

    public void VerificarSenhaDesconhecida(string senha) =>
        _hasherSenha.VerifyHashedPassword(_usuarioFicticio, _hashSenhaFicticia, senha);
}
