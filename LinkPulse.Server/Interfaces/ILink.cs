using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
namespace LinkPulse.Server.Interfaces;

public interface ILink
{
    Task Salvar(LinkEncurtado link, int limiteVisitante, CancellationToken cancellationToken);
    Task<LinkEncurtadoDTO?> Consultar(string codigo, CancellationToken cancellationToken);
    Task<ResultadoConsultaLinksDTO> Listar(FiltroLinksDTO filtro, CancellationToken cancellationToken);
    Task<List<LinkEncurtadoDTO>> ListarParaExportacao(CancellationToken cancellationToken);
    Task<DadosRedirecionamentoDTO?> ConsultarRedirecionamento(ConsultaRedirecionamentoDTO consulta, CancellationToken cancellationToken);
    Task<LinkEncurtadoDTO?> AlternarEstado(string codigo, CancellationToken cancellationToken);
    Task<LinkEncurtadoDTO?> AlterarExpiracao(AlteracaoExpiracaoLinkDTO alteracao, CancellationToken cancellationToken);
    Task<LinkEncurtadoDTO?> AlterarMetadados(AlteracaoMetadadosLinkDTO alteracao, CancellationToken cancellationToken);
    Task<bool> Excluir(string codigo, CancellationToken cancellationToken);
    Task ExcluirTodos(CancellationToken cancellationToken);
}
