using System.Text.Json;

namespace LinkPulse.Server.Data;

internal static class ConversorJson
{
    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web);

    public static T? Converter<T>(string? conteudo) => string.IsNullOrWhiteSpace(conteudo)
        ? default
        : JsonSerializer.Deserialize<T>(conteudo, Opcoes);
}
