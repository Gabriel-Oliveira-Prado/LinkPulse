using LinkPulse.Server.Dtos;
using LinkPulse.Server.Interfaces;

namespace LinkPulse.Server.Services;

public sealed class AnalisadorLinks(
    GerenciadorLinks gerenciadorLinks,
    IClique cliqueRepositorio,
    TimeProvider relogio)
{
    public async Task<EstatisticasLinkDTO?> ObterEstatisticas(
        string codigo,
        int dias,
        CancellationToken cancellationToken)
    {
        dias = dias is 0 or 7 or 30 or 90 or 180 ? dias : 30;
        bool todoHistoricoDisponivel = dias == 0;
        var link = await gerenciadorLinks.Consultar(codigo, cancellationToken);
        if (link is null)
            return null;

        var hoje = new DateTimeOffset(relogio.GetUtcNow().UtcDateTime.Date, TimeSpan.Zero);
        var amanha = hoje.AddDays(1);
        DateTimeOffset? cliqueMaisAntigo = await cliqueRepositorio.ConsultarPrimeiroClique(
            link.Id,
            cancellationToken);
        var disponivelDesde = cliqueMaisAntigo is { } maisAntigo
            ? new DateTimeOffset(maisAntigo.UtcDateTime.Date, TimeSpan.Zero)
            : hoje;

        int diasPeriodo = todoHistoricoDisponivel
            ? Math.Max(1, (hoje - disponivelDesde).Days + 1)
            : dias;
        var inicioPeriodoAtual = todoHistoricoDisponivel
            ? disponivelDesde
            : hoje.AddDays(-(diasPeriodo - 1));
        var inicioPeriodoAnterior = inicioPeriodoAtual.AddDays(-diasPeriodo);
        var inicioConsulta = todoHistoricoDisponivel ? inicioPeriodoAtual : inicioPeriodoAnterior;
        var cliquesAgrupados = await cliqueRepositorio.ConsultarCliquesPorDia(
            new ConsultaCliquesPorDiaDTO(link.Id, inicioConsulta, amanha),
            cancellationToken);
        string inicioPeriodoAtualTexto = inicioPeriodoAtual.ToString("yyyy-MM-dd");
        int cliquesPeriodo = cliquesAgrupados
            .Where(item => string.CompareOrdinal(item.Data, inicioPeriodoAtualTexto) >= 0)
            .Sum(item => item.Quantidade);
        int cliquesPeriodoAnterior = todoHistoricoDisponivel
            ? 0
            : cliquesAgrupados.Sum(item => item.Quantidade) - cliquesPeriodo;

        var quantidadePorDia = cliquesAgrupados.ToDictionary(
            item => item.Data,
            item => item.Quantidade);
        var cliquesPorDia = Enumerable.Range(0, diasPeriodo)
            .Select(dia => hoje.AddDays(-(diasPeriodo - 1) + dia).ToString("yyyy-MM-dd"))
            .Select(data => new CliquesPorDiaDTO(data, quantidadePorDia.GetValueOrDefault(data)))
            .ToList();

        var referenciadores = await cliqueRepositorio.ConsultarReferenciadores(
            new ConsultaReferenciadoresDTO(link.Id, inicioPeriodoAtual, amanha),
            cancellationToken);
        var dispositivos = await cliqueRepositorio.ConsultarDispositivos(
            new ConsultaDispositivosDTO(link.Id, inicioPeriodoAtual, amanha, somenteQr: false),
            cancellationToken);
        var origens = await cliqueRepositorio.ConsultarOrigens(
            new ConsultaOrigensDTO(link.Id, inicioPeriodoAtual, amanha),
            cancellationToken);
        var dispositivosQr = await cliqueRepositorio.ConsultarDispositivos(
            new ConsultaDispositivosDTO(link.Id, inicioPeriodoAtual, amanha, somenteQr: true),
            cancellationToken);

        return new EstatisticasLinkDTO(
            link,
            diasPeriodo,
            todoHistoricoDisponivel,
            disponivelDesde,
            cliquesPeriodo,
            cliquesPeriodoAnterior,
            CalcularVariacao(
                todoHistoricoDisponivel,
                cliquesPeriodo,
                cliquesPeriodoAnterior),
            cliquesPorDia,
            referenciadores,
            dispositivos,
            origens,
            dispositivosQr);
    }

    private static double? CalcularVariacao(
        bool todoHistoricoDisponivel,
        int cliquesPeriodo,
        int cliquesPeriodoAnterior)
    {
        if (todoHistoricoDisponivel)
            return null;
        if (cliquesPeriodoAnterior == 0)
            return cliquesPeriodo == 0 ? 0 : null;

        return Math.Round(
            (cliquesPeriodo - cliquesPeriodoAnterior) * 100d / cliquesPeriodoAnterior,
            1);
    }
}
