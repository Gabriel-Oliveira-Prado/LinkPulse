using System.Linq.Expressions;
using FluentValidation;
using LinkPulse.Server.Services;

namespace LinkPulse.Server.Validation;

internal static class RegrasMetadadosLink
{
    public static void AdicionarRegrasMetadados<T>(
        this AbstractValidator<T> validador,
        Expression<Func<T, string?>> pasta,
        Expression<Func<T, string?>> dominio,
        Expression<Func<T, IEnumerable<string>?>> etiquetas)
    {
        validador.RuleFor(pasta)
            .Must(valor => string.IsNullOrWhiteSpace(valor) || valor.Length <= 80)
            .WithMessage("A pasta deve ter no máximo 80 caracteres.");

        validador.RuleFor(dominio)
            .Cascade(CascadeMode.Stop)
            .Must(valor => string.IsNullOrWhiteSpace(valor) || valor.Length <= 253)
            .WithMessage("O domínio deve ter no máximo 253 caracteres.")
            .Must(OrganizacaoLinks.DominioValido)
            .WithMessage(
                "Informe somente o domínio do link curto, como go.seusite.com, " +
                "sem https://, barras ou caminhos.");

        validador.RuleFor(etiquetas)
            .Must(valores => valores is null || valores.Count() <= 8)
            .WithMessage("Use no máximo 8 etiquetas.");

        validador.RuleForEach(etiquetas)
            .NotEmpty()
            .MaximumLength(30)
            .Matches(@"^[\p{L}\p{N}._-]+$")
            .WithMessage(
                "Cada etiqueta deve usar apenas letras, números, ponto, hífen ou sublinhado.");
    }
}
