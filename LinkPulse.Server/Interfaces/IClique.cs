using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
namespace LinkPulse.Server.Interfaces;

public interface IClique
{
    Task SalvarPendente(CliquePendente clique, CancellationToken cancellationToken);
    Task<int> ProcessarPendentes(int limite, CancellationToken cancellationToken);
    Task<DateTimeOffset?> ConsultarPrimeiroClique(Guid idLink, CancellationToken cancellationToken);
    Task<List<CliquesPorDiaDTO>> ConsultarCliquesPorDia(ConsultaCliquesPorDiaDTO consulta, CancellationToken cancellationToken);
    Task<List<ReferenciadorDTO>> ConsultarReferenciadores(ConsultaReferenciadoresDTO consulta, CancellationToken cancellationToken);
    Task<List<DistribuicaoDispositivoDTO>> ConsultarDispositivos(ConsultaDispositivosDTO consulta, CancellationToken cancellationToken);
    Task<List<DistribuicaoOrigemAcessoDTO>> ConsultarOrigens(ConsultaOrigensDTO consulta, CancellationToken cancellationToken);
    Task<ResultadoLimpezaAnalyticsDTO> ExcluirAnalyticsExpiradosDeVisitantes(DateTimeOffset limite, CancellationToken cancellationToken);
}
