using FluentValidation;
using LinkPulse.Server.Dtos;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorAtualizarMetadadosLink : AbstractValidator<AtualizarMetadadosLinkDTO>
{
    public ValidadorAtualizarMetadadosLink()
    {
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