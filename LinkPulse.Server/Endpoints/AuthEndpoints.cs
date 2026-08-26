using FluentValidation;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;

namespace LinkPulse.Server.Endpoints;

public static class AuthEndpoints
{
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

        group.MapPost("/session", async Task<IResult> (
            HttpContext context,
            LinkPulseDbContext db,
            CancellationToken cancellationToken) =>
        {
            string? ownerId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (context.User.Identity?.IsAuthenticated != true || ownerId is null)
            {
                ownerId = CreateOwnerId();
                await SignInAsync(context, ownerId);
            }

            // Preserva links criados antes da introdução das sessões anônimas.
            await db.Links
                .Where(link => link.OwnerId == AnonymousSessionDefaults.LegacyOwnerId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(link => link.OwnerId, ownerId),
                    cancellationToken);

            return Results.NoContent();
        })
        .AllowAnonymous()
        .RequireRateLimiting("SessionPolicy")
        .WithName("v1_CreateAnonymousSession")
        .WithSummary("Cria automaticamente uma sessão visitante para o navegador");

        group.MapGet("/session", (ClaimsPrincipal user) => Results.Ok(new
        {
            authenticated = true,
            isGuest = !user.HasClaim(claim => claim.Type == AnonymousSessionDefaults.AccountIdClaim),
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

            if (user.HasClaim(claim => claim.Type == AnonymousSessionDefaults.AccountIdClaim))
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

            var account = new Account
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Username = username,
                NormalizedUsername = normalizedUsername,
                PasswordHash = string.Empty,
                CreatedAt = DateTimeOffset.UtcNow
            };
            account.PasswordHash = passwordHasher.HashPassword(account, request.Password);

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
            return Results.Created("/api/v1/auth/session", new { account.Username });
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
                return InvalidCredentials();

            var passwordResult = passwordHasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                request.Password);
            if (passwordResult == PasswordVerificationResult.Failed)
                return InvalidCredentials();

            string currentOwnerId = AnonymousSessionDefaults.GetOwnerId(user);
            bool isGuest = !user.HasClaim(
                claim => claim.Type == AnonymousSessionDefaults.AccountIdClaim);

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            if (isGuest && currentOwnerId != account.OwnerId)
            {
                await db.Links
                    .Where(link => link.OwnerId == currentOwnerId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(link => link.OwnerId, account.OwnerId),
                        cancellationToken);
            }

            if (passwordResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                account.PasswordHash = passwordHasher.HashPassword(account, request.Password);
                await db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            await SignInAsync(context, account.OwnerId, account);
            return Results.NoContent();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_LoginAccount")
        .WithSummary("Entra em uma conta opcional e preserva links da sessão visitante");

        group.MapPost("/logout", async (HttpContext context) =>
        {
            await SignInAsync(context, CreateOwnerId());
            return Results.NoContent();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .WithName("v1_LogoutAccount")
        .WithSummary("Sai da conta e continua usando o LinkPulse como visitante");

        return routes;
    }

    private static string CreateOwnerId() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    private static string NormalizeUsername(string username) =>
        username.Trim().ToUpperInvariant();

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
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            claims,
            AnonymousSessionDefaults.AuthenticationScheme));

        await context.SignInAsync(
            AnonymousSessionDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                AllowRefresh = true,
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(365)
            });
    }

    private static IResult InvalidCredentials() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Não foi possível entrar",
        detail: "Nome de usuário ou senha incorretos.");

    private static IResult Conflict(string detail) => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Não foi possível criar a conta",
        detail: detail);

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteErrorCode: 19 };
}
