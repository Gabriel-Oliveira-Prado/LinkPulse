using System.Security.Cryptography;
namespace LinkPulse.Server.Services;

public static class GeradorCodigo
{
    private const string Caracteres = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    public static string Gerar(int tamanho = 7)
    {
        var resultado = new char[tamanho];
        var bytes = new byte[tamanho];
        RandomNumberGenerator.Fill(bytes);

        for (int i = 0; i < tamanho; i++)
            resultado[i] = Caracteres[bytes[i] % Caracteres.Length];

        return new string(resultado);
    }
}