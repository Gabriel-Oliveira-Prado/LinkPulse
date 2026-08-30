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
            email = user.Identity?.Name
        }))
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .WithName("v1_GetSession")
        .WithSummary("Valida a sessão e informa se ela pertence a uma conta");

        group.MapPost("/register", async Task<IResult> (
            CadastroUsuarioRequest request,
            IValidator<CadastroUsuarioRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Usuario> passwordHasher,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            if (IsAccount(user))
                return Conflict("Esta sessão já está vinculada a uma conta.");

            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            string email = request.Email.Trim();
            string normalizedEmail = NormalizeEmail(email);

            if (await db.Usuarios.AnyAsync(
                    account => account.EmailNormalizado == normalizedEmail,
                    cancellationToken))
            {
                return Conflict("Este e-mail já está cadastrado.");
            }

            string recoveryCode = CreateRecoveryCode();
            var account = new Usuario
            {
                Id = Guid.NewGuid(),
                IdProprietario = ownerId,
                Email = email,
                EmailNormalizado = normalizedEmail,
                HashSenha = string.Empty,
                HashCodigoRecuperacao = string.Empty,
                SeloSeguranca = CreateRandomToken(),
                CriadoEm = DateTimeOffset.UtcNow
            };
            account.HashSenha = passwordHasher.HashPassword(account, request.Senha);
            account.HashCodigoRecuperacao = passwordHasher.HashPassword(
                account,
                NormalizeRecoveryCode(recoveryCode));

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            db.Usuarios.Add(account);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                await db.LinksEncurtados
                    .Where(link => link.IdProprietario == ownerId && link.IdUsuario == null)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(link => link.IdUsuario, account.Id),
                        cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                await transaction.RollbackAsync(cancellationToken);
                return Conflict("Este e-mail já está cadastrado.");
            }

            await SignInAsync(context, account.IdProprietario, account);
            return Results.Created("/api/v1/auth/session", new { account.Email, recoveryCode });
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_RegisterAccount")
        .WithSummary("Transforma a sessão visitante em uma conta opcional");

        group.MapPost("/login", async Task<IResult> (
            LoginRequest request,
            IValidator<LoginRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Usuario> passwordHasher,
            AuthCredentialTimingService timingService,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return InvalidCredentials();

            string normalizedEmail = NormalizeEmail(request.Email);
            var account = await db.Usuarios.FirstOrDefaultAsync(
                candidate => candidate.EmailNormalizado == normalizedEmail,
                cancellationToken);

            if (account is null)
            {
                timingService.VerificarSenhaDesconhecida(request.Senha);
                return InvalidCredentials();
            }

            var now = DateTimeOffset.UtcNow;
            if (account.BloqueadoAte is { } lockoutEnd && lockoutEnd > now)
            {
                context.Response.Headers.RetryAfter = Math.Ceiling((lockoutEnd - now).TotalSeconds).ToString();
                return AccountLocked();
            }

            var passwordResult = passwordHasher.VerifyHashedPassword(
                account,
                account.HashSenha,
                request.Senha);
            if (passwordResult == PasswordVerificationResult.Failed)
            {
                account.TentativasFalhasLogin++;
                if (account.TentativasFalhasLogin >= MaximumFailedLoginAttempts)
                {
                    account.TentativasFalhasLogin = 0;
                    account.BloqueadoAte = now.Add(LockoutDuration);
                }

                await db.SaveChangesAsync(cancellationToken);
                return account.BloqueadoAte > now ? AccountLocked() : InvalidCredentials();
            }

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await MergeGuestLinksAsync(user, account, db, cancellationToken);

            account.TentativasFalhasLogin = 0;
            account.BloqueadoAte = null;
            if (passwordResult == PasswordVerificationResult.SuccessRehashNeeded)
                account.HashSenha = passwordHasher.HashPassword(account, request.Senha);

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            await SignInAsync(context, account.IdProprietario, account);
            return Results.NoContent();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_LoginAccount")
        .WithSummary("Entra em uma conta opcional e preserva links da sessão visitante");

        group.MapPost("/forgot-password", async Task<IResult> (
            EsqueciSenhaRequest request,
            IValidator<EsqueciSenhaRequest> validator,
            LinkPulseDbContext db,
            AuthCredentialTimingService timingService,
            PasswordResetTokenService tokenService,
            IAuthEmailSender emailSender,
            ILogger<PasswordResetTokenService> logger,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            if (!emailSender.IsConfigured)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Recuperação por e-mail indisponível",
                    detail: "Configure o provedor de e-mail ou use seu código de recuperação.");
            }

            string normalizedEmail = NormalizeEmail(request.Email);
            var account = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(
                candidate => candidate.EmailNormalizado == normalizedEmail,
                cancellationToken);

            if (account is null)
            {
                timingService.VerificarSenhaDesconhecida(request.Email);
                return PasswordResetRequested();
            }

            string token = tokenService.Create(account);
            try
            {
                await emailSender.SendPasswordResetAsync(account.Email, token, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(
                    exception,
                    "Falha ao enviar a redefinição de senha da conta {AccountId}.",
                    account.Id);
            }

            return PasswordResetRequested();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_RequestPasswordReset")
        .WithSummary("Envia um link temporário para redefinir a senha");

        group.MapPost("/reset-password", async Task<IResult> (
            RedefinirSenhaRequest request,
            IValidator<RedefinirSenhaRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Usuario> passwordHasher,
            PasswordResetTokenService tokenService,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            if (!tokenService.TryRead(request.Token, out Guid accountId, out string securityStamp))
                return InvalidPasswordResetToken();

            var account = await db.Usuarios.FirstOrDefaultAsync(
                candidate => candidate.Id == accountId,
                cancellationToken);
            if (account is null ||
                !PasswordResetTokenService.SeloSegurancaConfere(account.SeloSeguranca, securityStamp))
            {
                return InvalidPasswordResetToken();
            }

            string replacementRecoveryCode = CreateRecoveryCode();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await MergeGuestLinksAsync(user, account, db, cancellationToken);

            account.HashSenha = passwordHasher.HashPassword(account, request.NovaSenha);
            account.HashCodigoRecuperacao = passwordHasher.HashPassword(
                account,
                NormalizeRecoveryCode(replacementRecoveryCode));
            account.SeloSeguranca = CreateRandomToken();
            account.TentativasFalhasLogin = 0;
            account.BloqueadoAte = null;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await SignInAsync(context, account.IdProprietario, account);
            return Results.Ok(new { account.Email, recoveryCode = replacementRecoveryCode });
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_ResetPassword")
        .WithSummary("Redefine a senha usando um link temporário de uso único");

        group.MapPost("/recover", async Task<IResult> (
            RecuperarUsuarioRequest request,
            IValidator<RecuperarUsuarioRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Usuario> passwordHasher,
            AuthCredentialTimingService timingService,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return InvalidRecovery();

            string normalizedEmail = NormalizeEmail(request.Email);
            string normalizedRecoveryCode = NormalizeRecoveryCode(request.CodigoRecuperacao);
            var account = await db.Usuarios.FirstOrDefaultAsync(
                candidate => candidate.EmailNormalizado == normalizedEmail,
                cancellationToken);

            if (account is null)
            {
                timingService.VerificarSenhaDesconhecida(normalizedRecoveryCode);
                return InvalidRecovery();
            }

            var recoveryResult = passwordHasher.VerifyHashedPassword(
                account,
                account.HashCodigoRecuperacao,
                normalizedRecoveryCode);
            if (recoveryResult == PasswordVerificationResult.Failed)
                return InvalidRecovery();

            string replacementRecoveryCode = CreateRecoveryCode();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await MergeGuestLinksAsync(user, account, db, cancellationToken);

            account.HashSenha = passwordHasher.HashPassword(account, request.NovaSenha);
            account.HashCodigoRecuperacao = passwordHasher.HashPassword(
                account,
                NormalizeRecoveryCode(replacementRecoveryCode));
            account.SeloSeguranca = CreateRandomToken();
            account.TentativasFalhasLogin = 0;
            account.BloqueadoAte = null;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await SignInAsync(context, account.IdProprietario, account);
            return Results.Ok(new { account.Email, recoveryCode = replacementRecoveryCode });
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .RequireRateLimiting("AccountPolicy")
        .WithName("v1_RecoverAccount")
        .WithSummary("Redefine a senha usando o código de recuperação e rotaciona o código");

        group.MapPost("/change-password", async Task<IResult> (
            AlterarSenhaRequest request,
            IValidator<AlterarSenhaRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Usuario> passwordHasher,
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
                account.HashSenha,
                request.SenhaAtual);
            if (passwordResult == PasswordVerificationResult.Failed)
                return InvalidCredentials();

            account.HashSenha = passwordHasher.HashPassword(account, request.NovaSenha);
            account.SeloSeguranca = CreateRandomToken();
            await db.SaveChangesAsync(cancellationToken);
            await SignInAsync(context, account.IdProprietario, account);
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

            account.SeloSeguranca = CreateRandomToken();
            await db.SaveChangesAsync(cancellationToken);
            await SignInAsync(context, CreateRandomToken());
            return Results.NoContent();
        })
        .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy)
        .WithName("v1_RevokeAccountSessions")
        .WithSummary("Invalida todas as sessões da conta e continua como visitante");

        group.MapDelete("/account", async Task<IResult> (
            [FromBody] ExcluirUsuarioRequest request,
            IValidator<ExcluirUsuarioRequest> validator,
            ClaimsPrincipal user,
            HttpContext context,
            LinkPulseDbContext db,
            IPasswordHasher<Usuario> passwordHasher,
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
                account.HashSenha,
                request.Senha);
            if (passwordResult == PasswordVerificationResult.Failed)
                return InvalidCredentials();

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Cliques
                .Where(click => click.LinkEncurtado.IdProprietario == account.IdProprietario)
                .ExecuteDeleteAsync(cancellationToken);
            await db.LinksEncurtados
                .Where(link => link.IdProprietario == account.IdProprietario)
                .ExecuteDeleteAsync(cancellationToken);
            db.Usuarios.Remove(account);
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

    private static string NormalizeEmail(string email) =>
        email.Trim().Normalize().ToUpperInvariant();

    private static async Task MergeGuestLinksAsync(
        ClaimsPrincipal user,
        Usuario destinationAccount,
        LinkPulseDbContext db,
        CancellationToken cancellationToken)
    {
        if (IsAccount(user))
            return;

        string currentOwnerId = AnonymousSessionDefaults.GetOwnerId(user);
        if (db.Database.IsNpgsql())
        {
            /* A troca de proprietário cruza a fronteira da RLS somente nesta transação. */
            await db.Database.ExecuteSqlRawAsync(
                """
                SELECT
                    set_config('linkpulse.escopo', 'interno', true),
                    set_config('linkpulse.id_proprietario', '', true);
                """,
                cancellationToken);
        }

        await db.LinksEncurtados
            .Where(link => link.IdProprietario == currentOwnerId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(link => link.IdProprietario, destinationAccount.IdProprietario)
                    .SetProperty(link => link.IdUsuario, destinationAccount.Id),
                cancellationToken);
    }

    private static async Task<Usuario?> FindCurrentAccountAsync(
        ClaimsPrincipal user,
        LinkPulseDbContext db,
        CancellationToken cancellationToken)
    {
        string? accountIdValue = user.FindFirstValue(AnonymousSessionDefaults.AccountIdClaim);
        if (!Guid.TryParse(accountIdValue, out Guid accountId))
            return null;

        return await db.Usuarios.FirstOrDefaultAsync(
            account => account.Id == accountId,
            cancellationToken);
    }

    private static async Task SignInAsync(
        HttpContext context,
        string ownerId,
        Usuario? account = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, ownerId) };
        if (account is not null)
        {
            claims.Add(new Claim(ClaimTypes.Name, account.Email));
            claims.Add(new Claim(AnonymousSessionDefaults.AccountIdClaim, account.Id.ToString()));
            claims.Add(new Claim(AnonymousSessionDefaults.SecurityStampClaim, account.SeloSeguranca));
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
        detail: "E-mail ou senha incorretos.");

    private static IResult InvalidRecovery() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Não foi possível recuperar a conta",
        detail: "E-mail ou código de recuperação incorretos.");

    private static IResult InvalidPasswordResetToken() => Results.Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Link de redefinição inválido",
        detail: "Solicite um novo link. Este link expirou, já foi utilizado ou não é válido.");

    private static IResult PasswordResetRequested() => Results.Accepted(value: new
    {
        message = "Se houver uma conta com este e-mail, você receberá um link para redefinir a senha."
    });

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
