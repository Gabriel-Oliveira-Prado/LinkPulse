using FluentValidation;
using LinkPulse.Server.Dtos;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorLogin : AbstractValidator<LoginDTO>
{
    public ValidadorLogin()
    {
        RuleFor(dados => dados.Email).NotEmpty().MaximumLength(254);
        RuleFor(dados => dados.Senha).NotEmpty().MaximumLength(128);
    }
}