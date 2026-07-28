using FluentValidation;
using LinkPulse.Server.Services;

namespace LinkPulse.Server.Dtos;

public record CreateLinkRequest(
    string OriginalUrl,
    string? CustomSlug = null,
    DateTimeOffset? ExpiresAt = null
);

public record UpdateExpirationRequest(DateTimeOffset? ExpiresAt);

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
    }
}

public record LinkDto(
    Guid Id,
    string Slug,
    string OriginalUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    bool IsActive,
    int TotalClicks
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

public record LinkStatsDto(
    string Slug,
    string OriginalUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    bool IsActive,
    int TotalClicks,
    IReadOnlyList<ClickByDayDto> ClicksByDay,
    IReadOnlyList<ReferrerDto> TopReferrers,
    IReadOnlyList<DeviceBreakdownDto> DeviceBreakdown
);