using FluentValidation;
using System.Text.Json.Serialization;

namespace LinkPulse.Server.Dtos;

public sealed record CadastroUsuarioRequest(
    string Email,
    [property: JsonPropertyName("password")] string Senha);

public sealed record LoginRequest(
    string Email,
    [property: JsonPropertyName("password")] string Senha);

public sealed record EsqueciSenhaRequest(string Email);

public sealed record RedefinirSenhaRequest(
    string Token,
    [property: JsonPropertyName("newPassword")] string NovaSenha);

public sealed record RecuperarUsuarioRequest(
    string Email,
    [property: JsonPropertyName("recoveryCode")] string CodigoRecuperacao,
    [property: JsonPropertyName("newPassword")] string NovaSenha);

public sealed record AlterarSenhaRequest(
    [property: JsonPropertyName("currentPassword")] string SenhaAtual,
    [property: JsonPropertyName("newPassword")] string NovaSenha);

public sealed record ExcluirUsuarioRequest(
    [property: JsonPropertyName("password")] string Senha,
    [property: JsonPropertyName("confirm")] bool Confirmar);

public sealed class CadastroUsuarioRequestValidator : AbstractValidator<CadastroUsuarioRequest>
{
    public CadastroUsuarioRequestValidator()
    {
        RuleFor(requisicao => requisicao.Email)
            .NotEmpty().WithMessage("Informe seu e-mail.")
            .MaximumLength(254).WithMessage("O e-mail deve ter no máximo 254 caracteres.")
            .EmailAddress().WithMessage("Informe um e-mail válido.");

        RuleFor(requisicao => requisicao.Senha)
            .NotEmpty().WithMessage("Informe uma senha.")
            .MinimumLength(12).WithMessage("A senha deve ter pelo menos 12 caracteres.")
            .MaximumLength(128).WithMessage("A senha deve ter no máximo 128 caracteres.");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(requisicao => requisicao.Email).NotEmpty().MaximumLength(254);
        RuleFor(requisicao => requisicao.Senha).NotEmpty().MaximumLength(128);
    }
}

public sealed class EsqueciSenhaRequestValidator : AbstractValidator<EsqueciSenhaRequest>
{
    public EsqueciSenhaRequestValidator()
    {
        RuleFor(requisicao => requisicao.Email)
            .NotEmpty().MaximumLength(254).EmailAddress();
    }
}

public sealed class RedefinirSenhaRequestValidator : AbstractValidator<RedefinirSenhaRequest>
{
    public RedefinirSenhaRequestValidator()
    {
        RuleFor(requisicao => requisicao.Token).NotEmpty().MaximumLength(4096);
        RuleFor(requisicao => requisicao.NovaSenha)
            .NotEmpty().MinimumLength(12).MaximumLength(128);
    }
}

public sealed class RecuperarUsuarioRequestValidator : AbstractValidator<RecuperarUsuarioRequest>
{
    public RecuperarUsuarioRequestValidator()
    {
        RuleFor(requisicao => requisicao.Email).NotEmpty().MaximumLength(254);
        RuleFor(requisicao => requisicao.CodigoRecuperacao).NotEmpty().MaximumLength(64);
        RuleFor(requisicao => requisicao.NovaSenha)
            .NotEmpty().MinimumLength(12).MaximumLength(128);
    }
}

public sealed class AlterarSenhaRequestValidator : AbstractValidator<AlterarSenhaRequest>
{
    public AlterarSenhaRequestValidator()
    {
        RuleFor(requisicao => requisicao.SenhaAtual).NotEmpty().MaximumLength(128);
        RuleFor(requisicao => requisicao.NovaSenha)
            .NotEmpty().MinimumLength(12).MaximumLength(128)
            .NotEqual(requisicao => requisicao.SenhaAtual)
            .WithMessage("A nova senha deve ser diferente da senha atual.");
    }
}

public sealed class ExcluirUsuarioRequestValidator : AbstractValidator<ExcluirUsuarioRequest>
{
    public ExcluirUsuarioRequestValidator()
    {
        RuleFor(requisicao => requisicao.Senha).NotEmpty().MaximumLength(128);
        RuleFor(requisicao => requisicao.Confirmar)
            .Equal(true).WithMessage("Confirme a exclusão permanente da conta.");
    }
}
