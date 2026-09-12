namespace LinkPulse.Server.Security;

public sealed class ContextoAcessoBanco
{
    private readonly IHttpContextAccessor _contextoHttp;

    public ContextoAcessoBanco(IHttpContextAccessor contextoHttp)
    {
        _contextoHttp = contextoHttp;
    }

    public (string Escopo, string IdProprietario, string IdUsuario) Obter() =>
        EscopoAcessoBanco.Resolver(_contextoHttp.HttpContext);
}
