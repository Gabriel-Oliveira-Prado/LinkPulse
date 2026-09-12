namespace LinkPulse.Server.Dtos;

public sealed class InformacoesPrivacidadeDTO
{
    public string NomeControlador { get; set; }
    public string UrlContato { get; set; }
    public string VersaoPolitica { get; set; }
    public bool ContaOpcional { get; set; }
    public int LimiteLinksVisitante { get; set; }
    public bool AnalyticsAtivo { get; set; }
    public int DiasRetencaoAnalytics { get; set; }
    public int DiasRetencaoAnalyticsVisitante { get; set; }
    public string RetencaoAnalyticsConta { get; set; }
    public bool SinaisPrivacidadeRespeitados { get; set; }
    public string FinalidadeAnalytics { get; set; }
    public string[] DadosAnalyticsArmazenados { get; set; }
    public string[] DadosAnalyticsNaoArmazenados { get; set; }
    public string[] Controles { get; set; }
    public InformacoesPrivacidadeDTO(
        string nomeControlador,
        string urlContato,
        string versaoPolitica,
        bool contaOpcional,
        int limiteLinksVisitante,
        bool analyticsAtivo,
        int diasRetencaoAnalytics,
        int diasRetencaoAnalyticsVisitante,
        string retencaoAnalyticsConta,
        bool sinaisPrivacidadeRespeitados,
        string finalidadeAnalytics,
        string[] dadosAnalyticsArmazenados,
        string[] dadosAnalyticsNaoArmazenados,
        string[] controles)
    {
        NomeControlador = nomeControlador;
        UrlContato = urlContato;
        VersaoPolitica = versaoPolitica;
        ContaOpcional = contaOpcional;
        LimiteLinksVisitante = limiteLinksVisitante;
        AnalyticsAtivo = analyticsAtivo;
        DiasRetencaoAnalytics = diasRetencaoAnalytics;
        DiasRetencaoAnalyticsVisitante = diasRetencaoAnalyticsVisitante;
        RetencaoAnalyticsConta = retencaoAnalyticsConta;
        SinaisPrivacidadeRespeitados = sinaisPrivacidadeRespeitados;
        FinalidadeAnalytics = finalidadeAnalytics;
        DadosAnalyticsArmazenados = dadosAnalyticsArmazenados;
        DadosAnalyticsNaoArmazenados = dadosAnalyticsNaoArmazenados;
        Controles = controles;
    }
}