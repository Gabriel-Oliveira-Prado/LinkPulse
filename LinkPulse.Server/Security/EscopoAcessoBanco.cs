using System.Security.Claims;

namespace LinkPulse.Server.Security;

public static class EscopoAcessoBanco
{
    public const string Proprietario = "proprietario";
    public const string Publico = "publico";
    public const string Interno = "interno";
    public const string Nenhum = "nenhum";

    public static (string Escopo, string IdProprietario, string IdUsuario) Resolver(
        HttpContext? contexto)
    {
        if (contexto is null)
            return (Interno, string.Empty, string.Empty);

        string idProprietario = contexto.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;
        string idUsuario = contexto.User.FindFirstValue(DefinicoesSessaoAnonima.TipoClaimIdConta)
            ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(idProprietario) &&
            contexto.Request.Path.StartsWithSegments("/api/v1"))
        {
            return (Proprietario, idProprietario, idUsuario);
        }

        if (!contexto.Request.Path.StartsWithSegments("/api"))
            return (Publico, string.Empty, string.Empty);

        return (Nenhum, string.Empty, string.Empty);
    }
}
