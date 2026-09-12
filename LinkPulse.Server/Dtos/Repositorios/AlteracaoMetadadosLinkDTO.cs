namespace LinkPulse.Server.Dtos;

public sealed class AlteracaoMetadadosLinkDTO
{
    public string Codigo { get; set; }
    public string? Pasta { get; set; }
    public string Etiquetas { get; set; }
    public string? Dominio { get; set; }
    public AlteracaoMetadadosLinkDTO(
        string codigo,
        string? pasta,
        string etiquetas,
        string? dominio)
    {
        Codigo = codigo;
        Pasta = pasta;
        Etiquetas = etiquetas;
        Dominio = dominio;
    }
}