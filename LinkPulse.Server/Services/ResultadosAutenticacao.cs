using LinkPulse.Server.Models;

namespace LinkPulse.Server.Services;

public enum StatusLogin
{
    Sucesso,
    CredenciaisInvalidas,
    ContaBloqueada
}

public sealed record ResultadoLogin(
    StatusLogin Status,
    Usuario? Conta = null,
    TimeSpan? TentarNovamenteEm = null);

public enum StatusOperacaoConta
{
    Sucesso,
    ContaNaoEncontrada,
    CredenciaisInvalidas
}

public sealed record ResultadoOperacaoConta(
    StatusOperacaoConta Status,
    Usuario? Conta = null);

public sealed record ResultadoCredenciais(
    Usuario Conta,
    string CodigoRecuperacao);
