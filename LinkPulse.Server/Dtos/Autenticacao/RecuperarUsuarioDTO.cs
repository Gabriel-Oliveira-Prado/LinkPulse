namespace LinkPulse.Server.Dtos;

public sealed class RecuperarUsuarioDTO
{
    public string? Email { get; set; }
    public string? CodigoRecuperacao { get; set; }
    public string? NovaSenha { get; set; }
}