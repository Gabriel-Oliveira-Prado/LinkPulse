using FluentValidation;

namespace LinkPulse.Server.Dtos;

public sealed record RegisterAccountRequest(string Username, string Password);
public sealed record LoginAccountRequest(string Username, string Password);

public sealed class RegisterAccountRequestValidator : AbstractValidator<RegisterAccountRequest>
{
    public RegisterAccountRequestValidator()
    {
        RuleFor(request => request.Username)
            .NotEmpty().WithMessage("Informe um nome de usuário.")
            .Length(3, 50).WithMessage("O nome de usuário deve ter entre 3 e 50 caracteres.")
            .Matches(@"^[\p{L}\p{N}._-]+$")
            .WithMessage("Use apenas letras, números, ponto, hífen ou sublinhado no nome de usuário.");

        RuleFor(request => request.Password)
            .NotEmpty().WithMessage("Informe uma senha.")
            .MinimumLength(12).WithMessage("A senha deve ter pelo menos 12 caracteres.")
            .MaximumLength(128).WithMessage("A senha deve ter no máximo 128 caracteres.");
    }
}

public sealed class LoginAccountRequestValidator : AbstractValidator<LoginAccountRequest>
{
    public LoginAccountRequestValidator()
    {
        RuleFor(request => request.Username).NotEmpty();
        RuleFor(request => request.Password).NotEmpty().MaximumLength(128);
    }
}
