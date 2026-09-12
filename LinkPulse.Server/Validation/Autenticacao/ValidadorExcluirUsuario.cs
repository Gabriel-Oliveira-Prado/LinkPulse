using FluentValidation;
using LinkPulse.Server.Dtos;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorExcluirUsuario : AbstractValidator<ExcluirUsuarioDTO>
{
    public ValidadorExcluirUsuario()
    {
        RuleFor(dados => dados.Senha).NotEmpty().MaximumLength(128);
        RuleFor(dados => dados.Confirmar)
            .Equal(true)
            .WithMessage("Confirme a exclusão permanente da conta.");
    }
}