using FluentValidation;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Services;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorCriarLink : AbstractValidator<CriarLinkDTO>
{
    public ValidadorCriarLink(TimeProvider relogio)
    {
        RuleFor(dados => dados.UrlOriginal)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A URL original é obrigatória.")
            .MaximumLength(2048).WithMessage("A URL não pode exceder 2048 caracteres.")
            .Must(url => ValidadorSegurancaUrl.ValidarUrl(url).Valida)
            .WithMessage((_, url) =>
                ValidadorSegurancaUrl.ValidarUrl(url).MensagemErro ?? "URL inválida.");

        When(dados => !string.IsNullOrWhiteSpace(dados.CodigoPersonalizado), () =>
        {
            RuleFor(dados => dados.CodigoPersonalizado!)
                .Must(ValidadorSegurancaUrl.CodigoValido)
                .WithMessage(
                    "O código personalizado deve conter entre 3 e 20 caracteres " +
                    "(letras, números, hífen ou sublinhado).");
        });

        When(dados => dados.ExpiraEm.HasValue, () =>
        {
            RuleFor(dados => dados.ExpiraEm!.Value)
                .Must(data => data > relogio.GetUtcNow())
                .WithMessage("A data de expiração deve ser no futuro.");
        });

        RuleFor(dados => dados.Pasta)
            .MaximumLength(80).WithMessage("A pasta deve ter no máximo 80 caracteres.")
            .When(dados => !string.IsNullOrWhiteSpace(dados.Pasta));

        RuleFor(dados => dados.DominioPersonalizado)
            .MaximumLength(253).WithMessage("O domínio deve ter no máximo 253 caracteres.")
            .When(dados => !string.IsNullOrWhiteSpace(dados.DominioPersonalizado));

        RuleFor(dados => dados.Etiquetas)
            .Must(etiquetas => etiquetas is null || etiquetas.Count <= 8)
            .WithMessage("Use no máximo 8 etiquetas.");

        RuleForEach(dados => dados.Etiquetas)
            .NotEmpty()
            .MaximumLength(30)
            .Matches(@"^[\p{L}\p{N}._-]+$")
            .WithMessage(
                "Cada etiqueta deve usar apenas letras, números, ponto, hífen ou sublinhado.");
    }
}