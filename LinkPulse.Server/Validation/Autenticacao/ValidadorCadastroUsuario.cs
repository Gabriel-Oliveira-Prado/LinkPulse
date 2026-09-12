using FluentValidation;
using LinkPulse.Server.Dtos;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorCadastroUsuario : AbstractValidator<CadastroUsuarioDTO>
{
    public ValidadorCadastroUsuario()
    {
        RuleFor(dados => dados.Email)
            .NotEmpty().WithMessage("Informe seu e-mail.")
            .MaximumLength(254).WithMessage("O e-mail deve ter no máximo 254 caracteres.")
            .EmailAddress().WithMessage("Informe um e-mail válido.");

        RuleFor(dados => dados.Senha)
            .NotEmpty().WithMessage("Informe uma senha.")
            .MinimumLength(12).WithMessage("A senha deve ter pelo menos 12 caracteres.")
            .MaximumLength(128).WithMessage("A senha deve ter no máximo 128 caracteres.");
    }
}