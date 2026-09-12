namespace LinkPulse.Server.Dtos;

public sealed class EstatisticasLinkDTO
{
    public string Codigo { get; set; }
    public string UrlOriginal { get; set; }
    public DateTimeOffset CriadoEm { get; set; }
    public DateTimeOffset? ExpiraEm { get; set; }
    public bool Ativo { get; set; }
    public int TotalCliques { get; set; }
    public int DiasPeriodo { get; set; }
    public bool TodoHistoricoDisponivel { get; set; }
    public DateTimeOffset DisponivelDesde { get; set; }
    public int CliquesPeriodo { get; set; }
    public int CliquesPeriodoAnterior { get; set; }
    public double? PercentualVariacao { get; set; }
    public string? Pasta { get; set; }
    public string[] Etiquetas { get; set; }
    public string? DominioPersonalizado { get; set; }
    public List<CliquesPorDiaDTO> CliquesPorDia { get; set; }
    public List<ReferenciadorDTO> PrincipaisReferenciadores { get; set; }
    public List<DistribuicaoDispositivoDTO> DistribuicaoDispositivos { get; set; }
    public List<DistribuicaoOrigemAcessoDTO> DistribuicaoOrigensAcesso { get; set; }
    public List<DistribuicaoDispositivoDTO> DistribuicaoDispositivosQr { get; set; }
    internal EstatisticasLinkDTO(
        LinkEncurtadoDTO link,
        int diasPeriodo,
        bool todoHistoricoDisponivel,
        DateTimeOffset disponivelDesde,
        int cliquesPeriodo,
        int cliquesPeriodoAnterior,
        double? percentualVariacao,
        List<CliquesPorDiaDTO> cliquesPorDia,
        List<ReferenciadorDTO> principaisReferenciadores,
        List<DistribuicaoDispositivoDTO> distribuicaoDispositivos,
        List<DistribuicaoOrigemAcessoDTO> distribuicaoOrigensAcesso,
        List<DistribuicaoDispositivoDTO> distribuicaoDispositivosQr)
        : this(
            link.Codigo,
            link.UrlOriginal,
            link.CriadoEm,
            link.ExpiraEm,
            link.Ativo,
            link.TotalCliques,
            diasPeriodo,
            todoHistoricoDisponivel,
            disponivelDesde,
            cliquesPeriodo,
            cliquesPeriodoAnterior,
            percentualVariacao,
            link.Pasta,
            link.Etiquetas,
            link.DominioPersonalizado,
            cliquesPorDia,
            principaisReferenciadores,
            distribuicaoDispositivos,
            distribuicaoOrigensAcesso,
            distribuicaoDispositivosQr)
    {
    }
    public EstatisticasLinkDTO(
        string codigo,
        string urlOriginal,
        DateTimeOffset criadoEm,
        DateTimeOffset? expiraEm,
        bool ativo,
        int totalCliques,
        int diasPeriodo,
        bool todoHistoricoDisponivel,
        DateTimeOffset disponivelDesde,
        int cliquesPeriodo,
        int cliquesPeriodoAnterior,
        double? percentualVariacao,
        string? pasta,
        string[] etiquetas,
        string? dominioPersonalizado,
        List<CliquesPorDiaDTO> cliquesPorDia,
        List<ReferenciadorDTO> principaisReferenciadores,
        List<DistribuicaoDispositivoDTO> distribuicaoDispositivos,
        List<DistribuicaoOrigemAcessoDTO> distribuicaoOrigensAcesso,
        List<DistribuicaoDispositivoDTO> distribuicaoDispositivosQr)
    {
        Codigo = codigo;
        UrlOriginal = urlOriginal;
        CriadoEm = criadoEm;
        ExpiraEm = expiraEm;
        Ativo = ativo;
        TotalCliques = totalCliques;
        DiasPeriodo = diasPeriodo;
        TodoHistoricoDisponivel = todoHistoricoDisponivel;
        DisponivelDesde = disponivelDesde;
        CliquesPeriodo = cliquesPeriodo;
        CliquesPeriodoAnterior = cliquesPeriodoAnterior;
        PercentualVariacao = percentualVariacao;
        Pasta = pasta;
        Etiquetas = etiquetas;
        DominioPersonalizado = dominioPersonalizado;
        CliquesPorDia = cliquesPorDia;
        PrincipaisReferenciadores = principaisReferenciadores;
        DistribuicaoDispositivos = distribuicaoDispositivos;
        DistribuicaoOrigensAcesso = distribuicaoOrigensAcesso;
        DistribuicaoDispositivosQr = distribuicaoDispositivosQr;
    }
}
