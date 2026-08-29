using FluentValidation;
using LinkPulse.Server.Services;

namespace LinkPulse.Server.Dtos;

public record CreateLinkRequest(
    string OriginalUrl,
    string? CustomSlug = null,
    DateTimeOffset? ExpiresAt = null,
    string? Folder = null,
    IReadOnlyList<string>? Tags = null,
    string? CustomDomain = null
);

public record UpdateExpirationRequest(DateTimeOffset? ExpiresAt);
public record UpdateLinkMetadataRequest(string? Folder, IReadOnlyList<string>? Tags, string? CustomDomain = null);

public class CreateLinkRequestValidator : AbstractValidator<CreateLinkRequest>
{
    public CreateLinkRequestValidator()
    {
        RuleFor(x => x.OriginalUrl)
            .NotEmpty().WithMessage("A URL original é obrigatória.")
            .MaximumLength(2048).WithMessage("A URL não pode exceder 2048 caracteres.")
            .Must(url => UrlSecurityValidator.ValidateUrl(url).IsValid)
            .WithMessage((_, url) => UrlSecurityValidator.ValidateUrl(url).ErrorMessage ?? "URL inválida.");

        When(x => !string.IsNullOrWhiteSpace(x.CustomSlug), () =>
        {
            RuleFor(x => x.CustomSlug!)
                .Must(UrlSecurityValidator.IsValidSlug)
                .WithMessage("O slug customizado deve conter entre 3 e 20 caracteres (letras, números, hífen ou underline).");
        });

        When(x => x.ExpiresAt.HasValue, () =>
        {
            RuleFor(x => x.ExpiresAt!.Value)
                .GreaterThan(DateTimeOffset.UtcNow)
                .WithMessage("A data de expiração deve ser no futuro.");
        });

        RuleFor(x => x.Folder)
            .MaximumLength(80).WithMessage("A pasta deve ter no máximo 80 caracteres.")
            .When(x => !string.IsNullOrWhiteSpace(x.Folder));
        RuleFor(x => x.CustomDomain)
            .MaximumLength(253).WithMessage("O domínio deve ter no máximo 253 caracteres.")
            .When(x => !string.IsNullOrWhiteSpace(x.CustomDomain));

        RuleFor(x => x.Tags)
            .Must(tags => tags is null || tags.Count <= 8)
            .WithMessage("Use no máximo 8 tags.");
        RuleForEach(x => x.Tags)
            .NotEmpty().MaximumLength(30)
            .Matches(@"^[\p{L}\p{N}._-]+$")
            .WithMessage("Cada tag deve usar apenas letras, números, ponto, hífen ou sublinhado.");
    }
}

public sealed class UpdateLinkMetadataRequestValidator : AbstractValidator<UpdateLinkMetadataRequest>
{
    public UpdateLinkMetadataRequestValidator()
    {
        RuleFor(x => x.Folder)
            .MaximumLength(80).WithMessage("A pasta deve ter no máximo 80 caracteres.")
            .When(x => !string.IsNullOrWhiteSpace(x.Folder));
        RuleFor(x => x.CustomDomain)
            .MaximumLength(253).WithMessage("O domínio deve ter no máximo 253 caracteres.")
            .When(x => !string.IsNullOrWhiteSpace(x.CustomDomain));
        RuleFor(x => x.Tags)
            .Must(tags => tags is null || tags.Count <= 8)
            .WithMessage("Use no máximo 8 tags.");
        RuleForEach(x => x.Tags)
            .NotEmpty().MaximumLength(30)
            .Matches(@"^[\p{L}\p{N}._-]+$")
            .WithMessage("Cada tag deve usar apenas letras, números, ponto, hífen ou sublinhado.");
    }
}

public record LinkDto(
    Guid Id,
    string Slug,
    string OriginalUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    bool IsActive,
    int TotalClicks,
    string? Folder,
    IReadOnlyList<string> Tags,
    string? CustomDomain
);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);

public record ClickByDayDto(string Date, int Count);
public record ReferrerDto(string Referrer, int Count);
public record DeviceBreakdownDto(string DeviceType, int Count);
public record AccessSourceBreakdownDto(string Source, int Count);

public record LinkStatsDto(
    string Slug,
    string OriginalUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    bool IsActive,
    int TotalClicks,
    int PeriodDays,
    bool AllAvailableHistory,
    DateTimeOffset AvailableFrom,
    int AnalyticsRetentionDays,
    bool AnalyticsRetentionUnlimited,
    int PeriodClicks,
    int PreviousPeriodClicks,
    double? ChangePercentage,
    string? Folder,
    IReadOnlyList<string> Tags,
    string? CustomDomain,
    IReadOnlyList<ClickByDayDto> ClicksByDay,
    IReadOnlyList<ReferrerDto> TopReferrers,
    IReadOnlyList<DeviceBreakdownDto> DeviceBreakdown,
    IReadOnlyList<AccessSourceBreakdownDto> AccessSourceBreakdown,
    IReadOnlyList<DeviceBreakdownDto> QrDeviceBreakdown
);
