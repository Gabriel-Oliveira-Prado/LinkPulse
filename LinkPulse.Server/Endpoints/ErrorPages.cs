using System.Net;

namespace LinkPulse.Server.Endpoints;

/// <summary>
/// Páginas de erro HTML server-rendered, usadas quando alguém acessa um link
/// curto inválido/expirado ou qualquer rota que não existe. Ficam fora do
/// bundle React de propósito: precisam responder mesmo que o front nunca
/// tenha carregado (é exatamente o cenário de um link quebrado compartilhado).
/// </summary>
public static class ErrorPages
{
    private const string BaseStyles = """
        @import url('https://fonts.googleapis.com/css2?family=Fraunces:ital,opsz,wght@0,9..144,600;1,9..144,600&family=IBM+Plex+Sans:wght@400;500;600;700&family=JetBrains+Mono:wght@400;600&display=swap');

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
            gap: 8px;
            margin-bottom: 28px;
        }

        .brand span {
            font-family: 'Fraunces', Georgia, serif;
            font-style: italic;
            font-weight: 600;
            font-size: 1.3rem;
            color: var(--color-text-primary);
            letter-spacing: -0.01em;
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

    private const string PulseSvg = """
        <div class="brand">
            <svg width="44" height="20" viewBox="0 0 48 20" fill="none" aria-hidden="true">
                <path d="M0 10 H12 L16 2 L22 18 L26 10 H36" stroke="#1E3A5F" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" />
                <circle cx="36" cy="10" r="3" fill="#1E3A5F" />
            </svg>
            <span>LinkPulse</span>
        </div>
        """;

    private static string Wrap(string title, string body) => $$"""
        <!DOCTYPE html>
        <html lang="pt-BR">
        <head>
            <meta charset="UTF-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            <meta name="robots" content="noindex" />
            <title>{{title}} · LinkPulse</title>
            <style>{{BaseStyles}}</style>
        </head>
        <body>
            <div class="card">
                {{PulseSvg}}
                {{body}}
            </div>
        </body>
        </html>
        """;

    public static string LinkNotFound(string slug) => Wrap("Link não encontrado", $"""
        <span class="code">ERRO 404</span>
        <h1>Este link não existe</h1>
        <p>O endereço <span class="slug">/r/{WebUtility.HtmlEncode(slug)}</span> não foi encontrado.
        Ele pode ter sido digitado errado, removido ou nunca existiu.</p>
        <a class="button" href="/">Ir para o LinkPulse</a>
        """);

    public static string LinkExpiredOrInactive(string slug) => Wrap("Link indisponível", $"""
        <span class="code">ERRO 404</span>
        <h1>Este link não está mais disponível</h1>
        <p>O endereço <span class="slug">/r/{WebUtility.HtmlEncode(slug)}</span> expirou ou foi
        desativado pelo criador. Se você é o dono deste link, pode reativá-lo no painel.</p>
        <a class="button" href="/">Ir para o LinkPulse</a>
        """);

    public static string GenericNotFound(string path) => Wrap("Página não encontrada", $"""
        <span class="code">ERRO 404</span>
        <h1>Página não encontrada</h1>
        <p>Não existe nada em <span class="slug">{WebUtility.HtmlEncode(path)}</span>.
        Confira o endereço ou volte para a página inicial.</p>
        <a class="button" href="/">Ir para o LinkPulse</a>
        """);
}