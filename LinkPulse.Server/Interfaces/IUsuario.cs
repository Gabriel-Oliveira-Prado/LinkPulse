using LinkPulse.Server.Models;
namespace LinkPulse.Server.Interfaces;

public interface IUsuario
{
    Task<bool> EmailExiste(string emailNormalizado, CancellationToken cancellationToken);
    Task<Usuario?> ConsultarPorEmail(string emailNormalizado, CancellationToken cancellationToken);
    Task<Usuario?> ConsultarPorId(Guid id, CancellationToken cancellationToken);
    Task<string?> ConsultarSelo(Guid id, CancellationToken cancellationToken);
    Task Cadastrar(Usuario usuario, CancellationToken cancellationToken);
    Task Salvar(Usuario usuario, bool vincularLinksVisitante, CancellationToken cancellationToken);
    Task Excluir(Guid id, CancellationToken cancellationToken);
}
