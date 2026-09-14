using LinkPulse.Server.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LinkPulse.Server.Infrastructure;

public sealed class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problema = exception switch
        {
            DominioPersonalizadoInvalidoException dominio => CriarProblema(400,
                "Confira o domínio personalizado",
                $"'{dominio.Dominio}' não é um domínio válido. Informe somente um domínio que você controla, como go.seusite.com, sem https://, barras ou caminhos."),
            CodigoLinkEmUsoException codigo => CriarProblema(409,
                "Código em uso", $"O código personalizado '{codigo.Codigo}' já está sendo utilizado."),
            LimiteLinksVisitanteException => new ProblemDetails
            {
                Status = 409,
                Title = "Limite de links atingido",
                Detail = $"Como visitante, você pode manter até {LimitesUso.LinksVisitante} links. Exclua um link ou entre em uma conta para criar mais.",
                Extensions = { ["codigo"] = "limite_links_visitante", ["limite"] = LimitesUso.LinksVisitante }
            },
            SessaoVisitanteConvertidaException => new ProblemDetails
            {
                Status = 409,
                Title = "Sessão visitante desatualizada",
                Detail = "Esta sessão visitante já foi convertida em uma conta. Atualize a página e tente novamente.",
                Extensions = { ["codigo"] = "sessao_visitante_convertida" }
            },
            FalhaGeracaoCodigoException => CriarProblema(503,
                "Não foi possível gerar um código único", "Tente criar o link novamente."),
            EmailJaCadastradoException => CriarProblema(409,
                "Não foi possível criar a conta", "Este e-mail já está cadastrado."),
            SessaoJaVinculadaException => CriarProblema(409,
                "Não foi possível criar a conta", "Esta sessão já está vinculada a uma conta."),
            _ => null
        };

        if (problema is null)
            return false;

        await Results.Problem(problema).ExecuteAsync(httpContext);
        return true;
    }

    private static ProblemDetails CriarProblema(int status, string titulo, string detalhe) => new()
    {
        Status = status,
        Title = titulo,
        Detail = detalhe
    };
}
