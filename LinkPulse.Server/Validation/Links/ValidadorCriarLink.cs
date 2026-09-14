using FluentValidation;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Services;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorCriarLink : AbstractValidator<CriarLinkDTO>
{
    public ValidadorCriarLink(TimeProvider relogio)
    {
        RuleFor(dados => dados.UrlOriginal)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A URL original é obrigatória.")
            .MaximumLength(2048).WithMessage("A URL não pode exceder 2048 caracteres.")
            .Custom((url, contexto) =>
            {
                var (valida, mensagem) = ValidadorSegurancaUrl.ValidarUrl(url);
                if (!valida)
                    contexto.AddFailure(mensagem ?? "URL inválida.");
            });

        When(dados => !string.IsNullOrWhiteSpace(dados.CodigoPersonalizado), () =>
        {
            RuleFor(dados => dados.CodigoPersonalizado!)
                .Must(ValidadorSegurancaUrl.CodigoValido)
                .WithMessage(
                    "O código personalizado deve conter entre 3 e 20 caracteres " +
                    "(letras, números, hífen ou sublinhado).");
        });

        When(dados => dados.ExpiraEm.HasValue, () =>
        {
            RuleFor(dados => dados.ExpiraEm!.Value)
                .Must(data => data > relogio.GetUtcNow())
                .WithMessage("A data de expiração deve ser no futuro.");
        });

        this.AdicionarRegrasMetadados(
            dados => dados.Pasta,
            dados => dados.DominioPersonalizado,
            dados => dados.Etiquetas);
    }
}
