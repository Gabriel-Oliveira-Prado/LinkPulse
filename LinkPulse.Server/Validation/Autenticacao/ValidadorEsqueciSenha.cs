using FluentValidation;
using LinkPulse.Server.Dtos;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorEsqueciSenha : AbstractValidator<EsqueciSenhaDTO>
{
    public ValidadorEsqueciSenha()
    {
        RuleFor(dados => dados.Email)
            .NotEmpty()
            .MaximumLength(254)
            .EmailAddress();
    }
}