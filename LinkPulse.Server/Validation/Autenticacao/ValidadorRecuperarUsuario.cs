using FluentValidation;
using LinkPulse.Server.Dtos;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorRecuperarUsuario : AbstractValidator<RecuperarUsuarioDTO>
{
    public ValidadorRecuperarUsuario()
    {
        RuleFor(dados => dados.Email).NotEmpty().MaximumLength(254);
        RuleFor(dados => dados.CodigoRecuperacao).NotEmpty().MaximumLength(64);
        RuleFor(dados => dados.NovaSenha).NotEmpty().MinimumLength(12).MaximumLength(128);
    }
}