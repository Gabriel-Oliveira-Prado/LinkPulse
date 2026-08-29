using LinkPulse.Server.Models;
using Microsoft.AspNetCore.Identity;

namespace LinkPulse.Server.Security;

public sealed class AccountCredentialTimingService
{
    private readonly Account _dummyAccount;
    private readonly string _dummyPasswordHash;
    private readonly IPasswordHasher<Account> _passwordHasher;

    public AccountCredentialTimingService(IPasswordHasher<Account> passwordHasher)
    {
        _passwordHasher = passwordHasher;
        _dummyAccount = new Account
        {
            Id = Guid.Empty,
            OwnerId = new string('0', 64),
            Username = "timing-placeholder",
            NormalizedUsername = "TIMING-PLACEHOLDER",
            PasswordHash = string.Empty,
            RecoveryCodeHash = string.Empty,
            SecurityStamp = new string('0', 64)
        };
        _dummyPasswordHash = passwordHasher.HashPassword(_dummyAccount, "timing-placeholder-password");
    }

    public void VerifyUnknownPassword(string password) =>
        _passwordHasher.VerifyHashedPassword(_dummyAccount, _dummyPasswordHash, password);
}
