using FluentValidation;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;
using System.Security.Cryptography;

namespace LinkPulse.Server.Endpoints;

public static class AuthEndpoints
{
    private const int MaximumFailedLoginAttempts = 5;
    private static readonly TimeSpan AccountSessionDuration = TimeSpan.FromDays(30);
    private static readonly TimeSpan GuestSessionDuration = TimeSpan.FromDays(365);
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/auth")
            .WithTags("Authentication")
            .AddEndpointFilter<AntiforgeryEndpointFilter>();

        group.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { token = tokens.RequestToken });
        })
        .AllowAnonymous()
        .WithName("v1_GetCsrfToken")
        .WithSummary("Emite um token CSRF para a sessão do navegador");

        group.MapPost("/session", async (HttpContext context) =>
        {
            string? ownerId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (context.User.Identity?.IsAuthenticated != true || ownerId is null)
                await SignInAsync(context, CreateRandomToken());

            return Results.NoContent();
        })
        .AllowAnonymous()
        .RequireRateLimiting("SessionPolicy")
        .WithName("v1_CreateAnonymousSession")
        .WithSummary("Cria automaticamente uma sessão visitante para o navegador");

        group.MapGet("/session", (ClaimsPrincipal user) => Results.Ok(new
        {
            authenticated = true,
            isGuest = !IsAccount(user),
            username = user.Identity?.Name
        }))
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .WithName("v1_GetSession")
        .WithSummary("Valida a sessão e informa se ela pertence a uma conta");

        group.MapPost("/register", async Task<IResult> (
            RegisterAccountRequest request,
            IValidator<RegisterAccountRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Account> passwordHasher,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            if (IsAccount(user))
                return Conflict("Esta sessão já está vinculada a uma conta.");

            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            string username = request.Username.Trim();
            string normalizedUsername = NormalizeUsername(username);

            if (await db.Accounts.AnyAsync(
                    account => account.NormalizedUsername == normalizedUsername,
                    cancellationToken))
            {
                return Conflict("Este nome de usuário já está em uso.");
            }

            string recoveryCode = CreateRecoveryCode();
            var account = new Account
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Username = username,
                NormalizedUsername = normalizedUsername,
                PasswordHash = string.Empty,
                RecoveryCodeHash = string.Empty,
                SecurityStamp = CreateRandomToken(),
                CreatedAt = DateTimeOffset.UtcNow
            };
            account.PasswordHash = passwordHasher.HashPassword(account, request.Password);
            account.RecoveryCodeHash = passwordHasher.HashPassword(
                account,
                NormalizeRecoveryCode(recoveryCode));

            db.Accounts.Add(account);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("Este nome de usuário já está em uso.");
            }

            await SignInAsync(context, account.OwnerId, account);
            return Results.Created("/api/v1/auth/session", new { account.Username, recoveryCode });
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_RegisterAccount")
        .WithSummary("Transforma a sessão visitante em uma conta opcional");

        group.MapPost("/login", async Task<IResult> (
            LoginAccountRequest request,
            IValidator<LoginAccountRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Account> passwordHasher,
            AccountCredentialTimingService timingService,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return InvalidCredentials();

            string normalizedUsername = NormalizeUsername(request.Username);
            var account = await db.Accounts.FirstOrDefaultAsync(
                candidate => candidate.NormalizedUsername == normalizedUsername,
                cancellationToken);

            if (account is null)
            {
                timingService.VerifyUnknownPassword(request.Password);
                return InvalidCredentials();
            }

            var now = DateTimeOffset.UtcNow;
            if (account.LockoutEnd is { } lockoutEnd && lockoutEnd > now)
            {
                context.Response.Headers.RetryAfter = Math.Ceiling((lockoutEnd - now).TotalSeconds).ToString();
                return AccountLocked();
            }

            var passwordResult = passwordHasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                request.Password);
            if (passwordResult == PasswordVerificationResult.Failed)
            {
                account.FailedLoginAttempts++;
                if (account.FailedLoginAttempts >= MaximumFailedLoginAttempts)
                {
                    account.FailedLoginAttempts = 0;
                    account.LockoutEnd = now.Add(LockoutDuration);
                }

                await db.SaveChangesAsync(cancellationToken);
                return account.LockoutEnd > now ? AccountLocked() : InvalidCredentials();
            }

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await MergeGuestLinksAsync(user, account.OwnerId, db, cancellationToken);

            account.FailedLoginAttempts = 0;
            account.LockoutEnd = null;
            if (passwordResult == PasswordVerificationResult.SuccessRehashNeeded)
                account.PasswordHash = passwordHasher.HashPassword(account, request.Password);

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            await SignInAsync(context, account.OwnerId, account);
            return Results.NoContent();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_LoginAccount")
        .WithSummary("Entra em uma conta opcional e preserva links da sessão visitante");

        group.MapPost("/recover", async Task<IResult> (
            RecoverAccountRequest request,
            IValidator<RecoverAccountRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Account> passwordHasher,
            AccountCredentialTimingService timingService,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return InvalidRecovery();

            string normalizedUsername = NormalizeUsername(request.Username);
            string normalizedRecoveryCode = NormalizeRecoveryCode(request.RecoveryCode);
            var account = await db.Accounts.FirstOrDefaultAsync(
                candidate => candidate.NormalizedUsername == normalizedUsername,
                cancellationToken);

            if (account is null)
            {
                timingService.VerifyUnknownPassword(normalizedRecoveryCode);
                return InvalidRecovery();
            }

            var recoveryResult = passwordHasher.VerifyHashedPassword(
                account,
                account.RecoveryCodeHash,
                normalizedRecoveryCode);
            if (recoveryResult == PasswordVerificationResult.Failed)
                return InvalidRecovery();

            string replacementRecoveryCode = CreateRecoveryCode();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await MergeGuestLinksAsync(user, account.OwnerId, db, cancellationToken);

            account.PasswordHash = passwordHasher.HashPassword(account, request.NewPassword);
            account.RecoveryCodeHash = passwordHasher.HashPassword(
                account,
                NormalizeRecoveryCode(replacementRecoveryCode));
            account.SecurityStamp = CreateRandomToken();
            account.FailedLoginAttempts = 0;
            account.LockoutEnd = null;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await SignInAsync(context, account.OwnerId, account);
            return Results.Ok(new { account.Username, recoveryCode = replacementRecoveryCode });
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_RecoverAccount")
        .WithSummary("Redefine a senha usando o código de recuperação e rotaciona o código");

        group.MapPost("/change-password", async Task<IResult> (
            ChangePasswordRequest request,
            IValidator<ChangePasswordRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Account> passwordHasher,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var account = await FindCurrentAccountAsync(user, db, cancellationToken);
            if (account is null)
                return Results.Unauthorized();

            var passwordResult = passwordHasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                request.CurrentPassword);
            if (passwordResult == PasswordVerificationResult.Failed)
                return InvalidCredentials();

            account.PasswordHash = passwordHasher.HashPassword(account, request.NewPassword);
            account.SecurityStamp = CreateRandomToken();
            await db.SaveChangesAsync(cancellationToken);
            await SignInAsync(context, account.OwnerId, account);
            return Results.NoContent();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_ChangePassword")
        .WithSummary("Altera a senha e invalida as demais sessões da conta");

        group.MapPost("/revoke-sessions", async Task<IResult> (
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            CancellationToken cancellationToken) =>
        {
            var account = await FindCurrentAccountAsync(user, db, cancellationToken);
            if (account is null)
                return Results.Unauthorized();

            account.SecurityStamp = CreateRandomToken();
            await db.SaveChangesAsync(cancellationToken);
            await SignInAsync(context, CreateRandomToken());
            return Results.NoContent();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .WithName("v1_RevokeAccountSessions")
        .WithSummary("Invalida todas as sessões da conta e continua como visitante");

        group.MapDelete("/account", async Task<IResult> (
            [FromBody] DeleteAccountRequest request,
            IValidator<DeleteAccountRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Account> passwordHasher,
            LinkCache cache,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var account = await FindCurrentAccountAsync(user, db, cancellationToken);
            if (account is null)
                return Results.Unauthorized();

            var passwordResult = passwordHasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                request.Password);
            if (passwordResult == PasswordVerificationResult.Failed)
                return InvalidCredentials();

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Clicks
                .Where(click => click.Link.OwnerId == account.OwnerId)
                .ExecuteDeleteAsync(cancellationToken);
            await db.Links
                .Where(link => link.OwnerId == account.OwnerId)
                .ExecuteDeleteAsync(cancellationToken);
            db.Accounts.Remove(account);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await cache.ClearAsync();
            await SignInAsync(context, CreateRandomToken());
            return Results.NoContent();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_DeleteAccount")
        .WithSummary("Exclui permanentemente a conta, seus links e analytics");

        group.MapPost("/logout", async (HttpContext context) =>
        {
            await SignInAsync(context, CreateRandomToken());
            return Results.NoContent();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .WithName("v1_LogoutAccount")
        .WithSummary("Sai da conta e continua usando o LinkPulse como visitante");

        return routes;
    }

    private static bool IsAccount(ClaimsPrincipal user) =>
        user.HasClaim(claim => claim.Type == AnonymousSessionDefaults.AccountIdClaim);

    private static string CreateRandomToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    private static string CreateRecoveryCode()
    {
        string value = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        return string.Join('-', Enumerable.Range(0, 4).Select(index => value.Substring(index * 6, 6)));
    }

    private static string NormalizeRecoveryCode(string recoveryCode) =>
        recoveryCode.Replace("-", string.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant();

    private static string NormalizeUsername(string username) =>
        username.Trim().Normalize().ToUpperInvariant();

    private static async Task MergeGuestLinksAsync(
        ClaimsPrincipal user,
        string destinationOwnerId,
        LinkPulseDbContext db,
        CancellationToken cancellationToken)
    {
        if (IsAccount(user))
            return;

        string currentOwnerId = AnonymousSessionDefaults.GetOwnerId(user);
        if (currentOwnerId == destinationOwnerId)
            return;

        await db.Links
            .Where(link => link.OwnerId == currentOwnerId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(link => link.OwnerId, destinationOwnerId),
                cancellationToken);
    }

    private static async Task<Account?> FindCurrentAccountAsync(
        ClaimsPrincipal user,
        LinkPulseDbContext db,
        CancellationToken cancellationToken)
    {
        string? accountIdValue = user.FindFirstValue(AnonymousSessionDefaults.AccountIdClaim);
        if (!Guid.TryParse(accountIdValue, out Guid accountId))
            return null;

        return await db.Accounts.FirstOrDefaultAsync(
            account => account.Id == accountId,
            cancellationToken);
    }

    private static async Task SignInAsync(
        HttpContext context,
        string ownerId,
        Account? account = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, ownerId) };
        if (account is not null)
        {
            claims.Add(new Claim(ClaimTypes.Name, account.Username));
            claims.Add(new Claim(AnonymousSessionDefaults.AccountIdClaim, account.Id.ToString()));
            claims.Add(new Claim(AnonymousSessionDefaults.SecurityStampClaim, account.SecurityStamp));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            claims,
            AnonymousSessionDefaults.AuthenticationScheme));
        TimeSpan lifetime = account is null ? GuestSessionDuration : AccountSessionDuration;

        await context.SignInAsync(
            AnonymousSessionDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                AllowRefresh = true,
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.Add(lifetime)
            });
    }

    private static IResult InvalidCredentials() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Não foi possível entrar",
        detail: "Nome de usuário ou senha incorretos.");

    private static IResult InvalidRecovery() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Não foi possível recuperar a conta",
        detail: "Nome de usuário ou código de recuperação incorretos.");

    private static IResult AccountLocked() => Results.Problem(
        statusCode: StatusCodes.Status429TooManyRequests,
        title: "Conta temporariamente bloqueada",
        detail: "Aguarde 15 minutos antes de tentar entrar novamente ou use seu código de recuperação.");

    private static IResult Conflict(string detail) => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Não foi possível criar a conta",
        detail: detail);

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteErrorCode: 19 }
        or PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
