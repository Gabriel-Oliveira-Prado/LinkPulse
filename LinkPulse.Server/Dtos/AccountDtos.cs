using FluentValidation;

namespace LinkPulse.Server.Dtos;

public sealed record RegisterAccountRequest(string Username, string Password);
public sealed record LoginAccountRequest(string Username, string Password);
public sealed record RecoverAccountRequest(string Username, string RecoveryCode, string NewPassword);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record DeleteAccountRequest(string Password, bool Confirm);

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

public sealed class RecoverAccountRequestValidator : AbstractValidator<RecoverAccountRequest>
{
    public RecoverAccountRequestValidator()
    {
        RuleFor(request => request.Username).NotEmpty();
        RuleFor(request => request.RecoveryCode).NotEmpty().MaximumLength(64);
        RuleFor(request => request.NewPassword)
            .NotEmpty().MinimumLength(12).MaximumLength(128);
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(request => request.CurrentPassword).NotEmpty().MaximumLength(128);
        RuleFor(request => request.NewPassword)
            .NotEmpty().MinimumLength(12).MaximumLength(128)
            .NotEqual(request => request.CurrentPassword)
            .WithMessage("A nova senha deve ser diferente da senha atual.");
    }
}

public sealed class DeleteAccountRequestValidator : AbstractValidator<DeleteAccountRequest>
{
    public DeleteAccountRequestValidator()
    {
        RuleFor(request => request.Password).NotEmpty().MaximumLength(128);
        RuleFor(request => request.Confirm)
            .Equal(true).WithMessage("Confirme a exclusão permanente da conta.");
    }
}
