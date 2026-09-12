namespace LinkPulse.Server.Dtos;

public sealed class CliquesPorDiaDTO
{
    public string Data { get; set; }
    public int Quantidade { get; set; }
    public CliquesPorDiaDTO(string data, int quantidade)
    {
        Data = data;
        Quantidade = quantidade;
    }
}