using FluentValidation;
using LinkPulse.Server.Dtos;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorRedefinirSenha : AbstractValidator<RedefinirSenhaDTO>
{
    public ValidadorRedefinirSenha()
    {
        RuleFor(dados => dados.Token).NotEmpty().MaximumLength(4096);
        RuleFor(dados => dados.NovaSenha).NotEmpty().MinimumLength(12).MaximumLength(128);
    }
}