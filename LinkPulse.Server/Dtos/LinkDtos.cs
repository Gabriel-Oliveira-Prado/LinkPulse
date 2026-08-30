using FluentValidation;
using LinkPulse.Server.Services;
using System.Text.Json.Serialization;

namespace LinkPulse.Server.Dtos;

public record CriarLinkRequest(
    [property: JsonPropertyName("originalUrl")] string UrlOriginal,
    [property: JsonPropertyName("customSlug")] string? CodigoPersonalizado = null,
    [property: JsonPropertyName("expiresAt")] DateTimeOffset? ExpiraEm = null,
    [property: JsonPropertyName("folder")] string? Pasta = null,
    [property: JsonPropertyName("tags")] IReadOnlyList<string>? Etiquetas = null,
    [property: JsonPropertyName("customDomain")] string? DominioPersonalizado = null
);

public record AtualizarExpiracaoRequest(
    [property: JsonPropertyName("expiresAt")] DateTimeOffset? ExpiraEm);

public record AtualizarMetadadosLinkRequest(
    [property: JsonPropertyName("folder")] string? Pasta,
    [property: JsonPropertyName("tags")] IReadOnlyList<string>? Etiquetas,
    [property: JsonPropertyName("customDomain")] string? DominioPersonalizado = null);

public class CriarLinkRequestValidator : AbstractValidator<CriarLinkRequest>
{
    public CriarLinkRequestValidator()
    {
        RuleFor(requisicao => requisicao.UrlOriginal)
            .NotEmpty().WithMessage("A URL original é obrigatória.")
            .MaximumLength(2048).WithMessage("A URL não pode exceder 2048 caracteres.")
            .Must(url => UrlSecurityValidator.ValidateUrl(url).IsValid)
            .WithMessage((_, url) => UrlSecurityValidator.ValidateUrl(url).ErrorMessage ?? "URL inválida.");

        When(requisicao => !string.IsNullOrWhiteSpace(requisicao.CodigoPersonalizado), () =>
        {
            RuleFor(requisicao => requisicao.CodigoPersonalizado!)
                .Must(UrlSecurityValidator.IsValidSlug)
                .WithMessage("O código personalizado deve conter entre 3 e 20 caracteres (letras, números, hífen ou sublinhado).");
        });

        When(requisicao => requisicao.ExpiraEm.HasValue, () =>
        {
            RuleFor(requisicao => requisicao.ExpiraEm!.Value)
                .GreaterThan(DateTimeOffset.UtcNow)
                .WithMessage("A data de expiração deve ser no futuro.");
        });

        RuleFor(requisicao => requisicao.Pasta)
            .MaximumLength(80).WithMessage("A pasta deve ter no máximo 80 caracteres.")
            .When(requisicao => !string.IsNullOrWhiteSpace(requisicao.Pasta));
        RuleFor(requisicao => requisicao.DominioPersonalizado)
            .MaximumLength(253).WithMessage("O domínio deve ter no máximo 253 caracteres.")
            .When(requisicao => !string.IsNullOrWhiteSpace(requisicao.DominioPersonalizado));

        RuleFor(requisicao => requisicao.Etiquetas)
            .Must(etiquetas => etiquetas is null || etiquetas.Count <= 8)
            .WithMessage("Use no máximo 8 etiquetas.");
        RuleForEach(requisicao => requisicao.Etiquetas)
            .NotEmpty().MaximumLength(30)
            .Matches(@"^[\p{L}\p{N}._-]+$")
            .WithMessage("Cada etiqueta deve usar apenas letras, números, ponto, hífen ou sublinhado.");
    }
}

public sealed class AtualizarMetadadosLinkRequestValidator : AbstractValidator<AtualizarMetadadosLinkRequest>
{
    public AtualizarMetadadosLinkRequestValidator()
    {
        RuleFor(requisicao => requisicao.Pasta)
            .MaximumLength(80).WithMessage("A pasta deve ter no máximo 80 caracteres.")
            .When(requisicao => !string.IsNullOrWhiteSpace(requisicao.Pasta));
        RuleFor(requisicao => requisicao.DominioPersonalizado)
            .MaximumLength(253).WithMessage("O domínio deve ter no máximo 253 caracteres.")
            .When(requisicao => !string.IsNullOrWhiteSpace(requisicao.DominioPersonalizado));
        RuleFor(requisicao => requisicao.Etiquetas)
            .Must(etiquetas => etiquetas is null || etiquetas.Count <= 8)
            .WithMessage("Use no máximo 8 etiquetas.");
        RuleForEach(requisicao => requisicao.Etiquetas)
            .NotEmpty().MaximumLength(30)
            .Matches(@"^[\p{L}\p{N}._-]+$")
            .WithMessage("Cada etiqueta deve usar apenas letras, números, ponto, hífen ou sublinhado.");
    }
}

public record LinkEncurtadoDto(
    Guid Id,
    [property: JsonPropertyName("slug")] string Codigo,
    [property: JsonPropertyName("originalUrl")] string UrlOriginal,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CriadoEm,
    [property: JsonPropertyName("expiresAt")] DateTimeOffset? ExpiraEm,
    [property: JsonPropertyName("isActive")] bool Ativo,
    [property: JsonPropertyName("totalClicks")] int TotalCliques,
    [property: JsonPropertyName("folder")] string? Pasta,
    [property: JsonPropertyName("tags")] IReadOnlyList<string> Etiquetas,
    [property: JsonPropertyName("customDomain")] string? DominioPersonalizado
);

public record ResultadoPaginado<T>(
    [property: JsonPropertyName("items")] IReadOnlyList<T> Itens,
    [property: JsonPropertyName("totalCount")] int TotalItens,
    [property: JsonPropertyName("page")] int Pagina,
    [property: JsonPropertyName("pageSize")] int TamanhoPagina,
    [property: JsonPropertyName("totalPages")] int TotalPaginas
);

public record CliquesPorDiaDto(
    [property: JsonPropertyName("date")] string Data,
    [property: JsonPropertyName("count")] int Quantidade);

public record ReferenciadorDto(
    [property: JsonPropertyName("referrer")] string Referenciador,
    [property: JsonPropertyName("count")] int Quantidade);

public record DistribuicaoDispositivoDto(
    [property: JsonPropertyName("deviceType")] string TipoDispositivo,
    [property: JsonPropertyName("count")] int Quantidade);

public record DistribuicaoOrigemAcessoDto(
    [property: JsonPropertyName("source")] string Origem,
    [property: JsonPropertyName("count")] int Quantidade);

public record EstatisticasLinkDto(
    [property: JsonPropertyName("slug")] string Codigo,
    [property: JsonPropertyName("originalUrl")] string UrlOriginal,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CriadoEm,
    [property: JsonPropertyName("expiresAt")] DateTimeOffset? ExpiraEm,
    [property: JsonPropertyName("isActive")] bool Ativo,
    [property: JsonPropertyName("totalClicks")] int TotalCliques,
    [property: JsonPropertyName("periodDays")] int DiasPeriodo,
    [property: JsonPropertyName("allAvailableHistory")] bool TodoHistoricoDisponivel,
    [property: JsonPropertyName("availableFrom")] DateTimeOffset DisponivelDesde,
    [property: JsonPropertyName("analyticsRetentionDays")] int DiasRetencaoAnalytics,
    [property: JsonPropertyName("analyticsRetentionUnlimited")] bool RetencaoAnalyticsIlimitada,
    [property: JsonPropertyName("periodClicks")] int CliquesPeriodo,
    [property: JsonPropertyName("previousPeriodClicks")] int CliquesPeriodoAnterior,
    [property: JsonPropertyName("changePercentage")] double? PercentualVariacao,
    [property: JsonPropertyName("folder")] string? Pasta,
    [property: JsonPropertyName("tags")] IReadOnlyList<string> Etiquetas,
    [property: JsonPropertyName("customDomain")] string? DominioPersonalizado,
    [property: JsonPropertyName("clicksByDay")] IReadOnlyList<CliquesPorDiaDto> CliquesPorDia,
    [property: JsonPropertyName("topReferrers")] IReadOnlyList<ReferenciadorDto> PrincipaisReferenciadores,
    [property: JsonPropertyName("deviceBreakdown")] IReadOnlyList<DistribuicaoDispositivoDto> DistribuicaoDispositivos,
    [property: JsonPropertyName("accessSourceBreakdown")] IReadOnlyList<DistribuicaoOrigemAcessoDto> DistribuicaoOrigensAcesso,
    [property: JsonPropertyName("qrDeviceBreakdown")] IReadOnlyList<DistribuicaoDispositivoDto> DistribuicaoDispositivosQr
);
