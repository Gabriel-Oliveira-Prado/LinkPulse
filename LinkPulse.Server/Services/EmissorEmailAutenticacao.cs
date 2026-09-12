using LinkPulse.Server.Configuration;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Templates;
using Microsoft.Extensions.Options;
using Resend;
using System.Net;
namespace LinkPulse.Server.Services;

public class EmissorEmailAutenticacao
{
    private readonly IResend? _resend;
    private readonly ConfiguracaoEmail _configuracao;

    public EmissorEmailAutenticacao(IOptions<ConfiguracaoEmail> configuracao)
    {
        _configuracao = configuracao.Value;
    }
    public EmissorEmailAutenticacao(
        IResend resend,
        IOptions<ConfiguracaoEmail> configuracao) : this(configuracao)
    {
        _resend = resend;
    }
    public virtual bool Configurado =>
        _resend is not null && ValidacaoConfiguracaoEmail.EstaCompleta(_configuracao);

    public virtual async Task EnviarRedefinicao(
        EmailRedefinicaoSenhaDTO dados,
        CancellationToken cancellationToken)
    {
        if (!Configurado)
            throw new InvalidOperationException("O envio de e-mail não está configurado.");

        cancellationToken.ThrowIfCancellationRequested();
        var mensagem = CriarMensagemRedefinicao(_configuracao, dados);

        await _resend!.EmailSendAsync(mensagem);
        cancellationToken.ThrowIfCancellationRequested();
    }

    internal static EmailMessage CriarMensagemRedefinicao(
        ConfiguracaoEmail configuracao,
        EmailRedefinicaoSenhaDTO dados)
    {
        if (!ValidacaoConfiguracaoEmail.EstaCompleta(configuracao))
            throw new InvalidOperationException("A configuração de e-mail está incompleta.");

        int minutosRedefinicao = Math.Clamp(
            configuracao.MinutosValidadeRedefinicaoSenha,
            10,
            120);
        string urlRedefinicao =
            $"{configuracao.UrlPublica!.TrimEnd('/')}/#resetToken={Uri.EscapeDataString(dados.Token)}";
        string urlRedefinicaoSegura = WebUtility.HtmlEncode(urlRedefinicao);
        var mensagem = new EmailMessage
        {
            From = configuracao.Remetente!,
            Subject = configuracao.AssuntoRedefinicaoSenha!,
            HtmlBody = TemplateEmailRedefinicaoSenha.Renderizar(
                urlRedefinicaoSegura,
                minutosRedefinicao)
        };
        mensagem.To.Add(dados.Email);

        return mensagem;
    }
}
