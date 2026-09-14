using System.Net;

namespace LinkPulse.Server.Endpoints;

/* Estas páginas ficam fora do bundle React para responder mesmo quando o frontend não carrega. */
public static class PaginasErro
{
    private static readonly string LogoSvg = CarregarLogo();

    private const string BaseStyles = """

        :root {
            --color-bg: #F0F2F5;
            --color-surface: #FFFFFF;
            --color-accent: #1E3A5F;
            --color-text-primary: #1A2333;
            --color-text-secondary: #5B6472;
            --color-text-muted: #8B93A1;
            --color-border: #DCE0E6;
        }

        * { box-sizing: border-box; margin: 0; padding: 0; }

        html, body {
            height: 100%;
        }

        body {
            font-family: 'IBM Plex Sans', system-ui, -apple-system, sans-serif;
            background-color: var(--color-bg);
            background-image:
                linear-gradient(var(--color-border) 1px, transparent 1px),
                linear-gradient(90deg, var(--color-border) 1px, transparent 1px);
            background-size: 32px 32px;
            background-position: -1px -1px;
            color: var(--color-text-primary);
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 24px;
        }

        .card {
            background-color: var(--color-surface);
            border: 1px solid var(--color-border);
            border-left: 3px solid var(--color-accent);
            border-radius: 8px;
            box-shadow: 0 1px 3px rgba(16, 24, 40, 0.07);
            max-width: 480px;
            width: 100%;
            padding: 40px;
            text-align: center;
        }

        .brand {
            display: inline-flex;
            align-items: center;
            gap: 9px;
            margin-bottom: 28px;
        }

        .brand svg {
            display: block;
            width: 35px;
            height: 35px;
            flex: 0 0 auto;
        }

        .brand span {
            font-weight: 600;
            font-size: 1.28rem;
            line-height: 1;
            color: var(--color-accent);
            letter-spacing: -0.035em;
        }

        .code {
            font-family: 'JetBrains Mono', monospace;
            font-size: 0.78rem;
            color: var(--color-text-muted);
            letter-spacing: 0.04em;
            margin-bottom: 8px;
            display: block;
        }

        h1 {
            font-size: 1.4rem;
            font-weight: 700;
            margin-bottom: 12px;
            color: var(--color-text-primary);
        }

        p {
            color: var(--color-text-secondary);
            font-size: 0.95rem;
            line-height: 1.5;
            margin-bottom: 28px;
        }

        .slug {
            overflow-wrap: anywhere;
            font-family: 'JetBrains Mono', monospace;
            background: var(--color-bg);
            border: 1px solid var(--color-border);
            border-radius: 6px;
            padding: 2px 8px;
            color: var(--color-accent);
        }

        a.button {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            background-color: var(--color-accent);
            color: #FFFFFF;
            text-decoration: none;
            font-weight: 600;
            font-size: 0.9rem;
            padding: 10px 20px;
            border-radius: 8px;
        }

        a.button:hover {
            background-color: #16293F;
        }
        """;

    private static string CarregarLogo()
    {
        using var recurso = typeof(PaginasErro).Assembly.GetManifestResourceStream("LinkPulse.Logo.svg")!;
        using var leitor = new StreamReader(recurso);
        return leitor.ReadToEnd();
    }

    public static string ObterUrlInicial(IConfiguration configuracao) =>
        Uri.TryCreate(configuracao["Frontend:Url"], UriKind.Absolute, out var url) &&
        url.Scheme is "http" or "https"
            ? url.AbsoluteUri
            : "/";

    private static string Montar(string titulo, string conteudo, string urlInicial) => $$"""
        <!DOCTYPE html>
        <html lang="pt-BR">
        <head>
            <meta charset="UTF-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            <meta name="robots" content="noindex" />
            <title>{{titulo}} · LinkPulse</title>
            <style>{{BaseStyles}}</style>
        </head>
        <body>
            <main class="card">
                <div class="brand">
                    <span aria-hidden="true">{{LogoSvg}}</span>
                    <span>LinkPulse</span>
                </div>
                {{conteudo}}
                <a class="button" href="{{WebUtility.HtmlEncode(urlInicial)}}">Ir para o LinkPulse</a>
            </main>
        </body>
        </html>
        """;

    public static string LinkNaoEncontrado(string codigo, string urlInicial = "/") => Montar("Link não encontrado", $"""
        <span class="code">ERRO 404</span>
        <h1>Este link não existe</h1>
        <p>O endereço <span class="slug">/r/{WebUtility.HtmlEncode(codigo)}</span> não foi encontrado.
        Ele pode ter sido digitado errado, removido ou nunca existiu.</p>
        """, urlInicial);

    public static string LinkExpiradoOuInativo(string codigo, string urlInicial = "/") => Montar("Link indisponível", $"""
        <span class="code">ERRO 404</span>
        <h1>Este link não está mais disponível</h1>
        <p>O endereço <span class="slug">/r/{WebUtility.HtmlEncode(codigo)}</span> expirou ou foi
        desativado pelo criador. Se você é o dono deste link, pode reativá-lo no painel.</p>
        """, urlInicial);

    public static string PaginaNaoEncontrada(string caminho, string urlInicial = "/") => Montar("Página não encontrada", $"""
        <span class="code">ERRO 404</span>
        <h1>Página não encontrada</h1>
        <p>Não existe nada em <span class="slug">{WebUtility.HtmlEncode(caminho)}</span>.
        Confira o endereço ou volte para a página inicial.</p>
        """, urlInicial);
}
