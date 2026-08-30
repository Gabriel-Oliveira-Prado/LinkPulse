using LinkPulse.Server.Models;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace LinkPulse.Server.Security;

public sealed class PasswordResetTokenService
{
    private readonly ITimeLimitedDataProtector _protector;
    private readonly TimeSpan _lifetime;

    public PasswordResetTokenService(
        IDataProtectionProvider dataProtectionProvider,
        IOptions<EmailDeliveryOptions> options)
    {
        _protector = dataProtectionProvider
            .CreateProtector("LinkPulse.PasswordReset.v1")
            .ToTimeLimitedDataProtector();
        _lifetime = TimeSpan.FromMinutes(Math.Clamp(options.Value.PasswordResetMinutes, 10, 120));
    }

    public string Create(Usuario usuario) =>
        _protector.Protect($"{usuario.Id:N}|{usuario.SeloSeguranca}", _lifetime);

    public bool TryRead(string token, out Guid accountId, out string securityStamp)
    {
        accountId = Guid.Empty;
        securityStamp = string.Empty;

        try
        {
            string payload = _protector.Unprotect(token, out _);
            string[] parts = payload.Split('|', 2, StringSplitOptions.None);
            if (parts.Length != 2 || !Guid.TryParseExact(parts[0], "N", out accountId))
                return false;

            securityStamp = parts[1];
            return !string.IsNullOrWhiteSpace(securityStamp);
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static bool SeloSegurancaConfere(string esperado, string recebido)
    {
        byte[] bytesEsperados = Encoding.UTF8.GetBytes(esperado);
        byte[] bytesRecebidos = Encoding.UTF8.GetBytes(recebido);
        return bytesEsperados.Length == bytesRecebidos.Length &&
               CryptographicOperations.FixedTimeEquals(bytesEsperados, bytesRecebidos);
    }
}
