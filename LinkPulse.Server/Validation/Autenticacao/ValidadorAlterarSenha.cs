using FluentValidation;
using LinkPulse.Server.Dtos;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorAlterarSenha : AbstractValidator<AlterarSenhaDTO>
{
    public ValidadorAlterarSenha()
    {
        RuleFor(dados => dados.SenhaAtual).NotEmpty().MaximumLength(128);
        RuleFor(dados => dados.NovaSenha)
            .NotEmpty()
            .MinimumLength(12)
            .MaximumLength(128)
            .NotEqual(dados => dados.SenhaAtual)
            .WithMessage("A nova senha deve ser diferente da senha atual.");
    }
}