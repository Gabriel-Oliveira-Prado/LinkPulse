using FluentValidation;
using LinkPulse.Server.Dtos;
namespace LinkPulse.Server.Validation;

public sealed class ValidadorAtualizarMetadadosLink : AbstractValidator<AtualizarMetadadosLinkDTO>
{
    public ValidadorAtualizarMetadadosLink()
    {
        this.AdicionarRegrasMetadados(
            dados => dados.Pasta,
            dados => dados.DominioPersonalizado,
            dados => dados.Etiquetas);
    }
}
