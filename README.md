<div align="center">

# LinkPulse

Encurtador de URLs com analytics em tempo real, construído com **.NET Aspire**, **Redis** e **React**.

![.NET 10](https://img.shields.io/badge/.NET-10-1E3A5F?style=flat-square)
![Aspire](https://img.shields.io/badge/.NET%20Aspire-13.2-1E3A5F?style=flat-square)
![React](https://img.shields.io/badge/React-19-1E3A5F?style=flat-square)
![Redis](https://img.shields.io/badge/Redis-cache--aside-1E3A5F?style=flat-square)
![SQLite](https://img.shields.io/badge/SQLite-EF%20Core-1E3A5F?style=flat-square)

</div>

---

## O que é

Um encurtador de links pessoal com um objetivo simples: gerar links curtos e
entender de verdade o que acontece com eles depois — quantos cliques, quando,
de onde e em que tipo de dispositivo. Sem contadores decorativos: cada número
na tela vem de um clique real, registrado de forma assíncrona para não
atrasar o redirecionamento de ninguém.

## Screenshots

<table>
<tr>
<td width="50%">

**Novo link**
<br/>
<img src="docs/screenshots/home.png" alt="Tela inicial com o formulário de criação de link" width="100%" />

</td>
<td width="50%">

**Meus links**
<br/>
<img src="docs/screenshots/dashboard.png" alt="Dashboard com a lista de links, filtros e ações" width="100%" />

</td>
</tr>
<tr>
<td width="50%">

**Analíticas**
<br/>
<img src="docs/screenshots/stats.png" alt="Tela de analíticas com gráfico de cliques por dia" width="100%" />

</td>
<td width="50%">

**Link inexistente / expirado**
<br/>
<img src="docs/screenshots/link-not-found.png" alt="Página de erro 404 estilizada" width="100%" />

</td>
</tr>
</table>

> As três primeiras imagens são geradas rodando o app de verdade — veja
> [`docs/screenshots/capture.mjs`](docs/screenshots/capture.mjs). Rode o script uma vez
> localmente (`dotnet run` no AppHost + `node docs/screenshots/capture.mjs`) para
> preenchê-las; a última (`link-not-found.png`) já vem pronta, pois é uma
> página HTML estática renderizada pelo próprio backend.

## Funcionalidades

- **Encurtamento com slug customizado** ou gerado automaticamente (7 caracteres, criptograficamente aleatório)
- **Expiração opcional** por data/hora, com reativação posterior
- **Ativar/desativar** um link sem apagar seu histórico de cliques
- **Analíticas por link**: cliques nos últimos 30 dias, top 5 referrers, breakdown por tipo de dispositivo (desktop/mobile/tablet/bot)
- **Busca e filtros** no painel (por slug, URL, status, data de criação)
- **Página de erro dedicada** quando um link não existe, expirou ou foi desativado — em vez de um 404 genérico do navegador
- **Cache-aside com Redis** no redirecionamento, para não bater no banco a cada clique
- **Registro de cliques assíncrono** (fila em memória + `BackgroundService`), para o redirecionamento nunca esperar uma escrita no banco

## Arquitetura

```
┌─────────────────────────────────────────────────────────────┐
│                      LinkPulse.AppHost                        │
│              (orquestrador .NET Aspire)                       │
└───────────┬─────────────────────┬─────────────────┬───────────┘
            │                     │                 │
            ▼                     ▼                 ▼
   ┌─────────────────┐   ┌─────────────────┐  ┌─────────────┐
   │ webfrontend      │   │ LinkPulse.Server │  │   Redis     │
   │ React + Vite     │──▶│ Minimal API      │─▶│ cache-aside │
   │ (porta dev)      │   │ .NET 10          │  └─────────────┘
   └─────────────────┘   └────────┬─────────┘
                                   ▼
                          ┌─────────────────┐
                          │  SQLite + EF Core │
                          └─────────────────┘
```

- Em **desenvolvimento**, o Vite roda separado e usa proxy (`/api`, `/r`) para o
  `LinkPulse.Server`, com a URL resolvida via service discovery do Aspire.
- Em **produção**, o `AppHost` publica o build do React dentro da pasta
  `wwwroot` do `LinkPulse.Server` (`PublishWithContainerFiles`) — um único
  processo serve API e frontend.

### Fluxo de um redirecionamento (`GET /r/{slug}`)

1. Consulta o Redis por `slug:{slug}`
2. **Hit** → redireciona na hora (302)
3. **Miss** → consulta o SQLite; se o link existir, estiver ativo e não
   expirado, grava no Redis (TTL de 24h) e redireciona; caso contrário,
   devolve a página de erro estilizada
4. O clique (referrer, user-agent, dispositivo detectado) é publicado em uma
   fila em memória (`Channel<T>`) e persistido em segundo plano — o
   redirecionamento não espera essa escrita

## Stack

| Camada | Tecnologia |
|---|---|
| Orquestração | .NET Aspire 13.2 |
| Backend | ASP.NET Core 10 Minimal API |
| Banco de dados | SQLite + Entity Framework Core |
| Cache | Redis (StackExchange.Redis via Aspire) |
| Validação | FluentValidation |
| Segurança HTTP | NetEscapades.AspNetCore.SecurityHeaders + Rate Limiting nativo |
| Observabilidade | OpenTelemetry (traces, métricas, health checks) |
| Frontend | React 19 + Vite 8 |
| Gráficos | Recharts |
| Diálogos/alertas | SweetAlert2 |

## Como rodar localmente

### Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org) 20.19+ ou 22.12+
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (o Aspire sobe o Redis como container automaticamente)

### Passos

```bash
# 1. Clonar o repositório
git clone https://github.com/Gabriel-Oliveira-Prado/LinkPulse.git
cd LinkPulse

# 2. Rodar via Aspire (backend + Redis + frontend, tudo orquestrado)
dotnet run --project LinkPulse.AppHost
```

Isso abre o **Aspire Dashboard** no navegador, onde você encontra os links e
logs de cada serviço (`server`, `cache`, `webfrontend`). O frontend também
pode ser rodado separadamente, se preferir:

```bash
cd frontend
npm install
npm run dev
```

> Nesse caso, o `LinkPulse.Server` precisa estar rodando à parte para o proxy
> do Vite (`/api`, `/r`) funcionar — veja `frontend/vite.config.js`.

### Banco de dados

O EF Core aplica as migrations automaticamente na inicialização
(`db.Database.Migrate()`). Não é necessário rodar nada manualmente — o
arquivo `linkpulse.db` (SQLite) é criado na primeira execução.

### Configuração

| Variável / chave | Onde | Descrição |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `appsettings.json` / user-secrets / env var | String de conexão do SQLite. Em produção, defina via `ConnectionStrings__DefaultConnection` |
| `AllowedFrontendOrigins` | `appsettings.json` | Origens permitidas no CORS, separadas por vírgula |

Nenhum segredo sensível é necessário para rodar o projeto localmente — apenas
a string de conexão do SQLite, que aponta para um arquivo local.

## Referência da API

| Método | Rota | Descrição |
|---|---|---|
| `POST` | `/api/links` | Cria um link curto (rate limit: 10/min por IP) |
| `GET` | `/api/links` | Lista links paginados (`?page=&pageSize=`) |
| `GET` | `/api/links/{slug}/stats` | Analíticas do link (cliques/dia, referrers, dispositivos) |
| `PATCH` | `/api/links/{slug}/toggle` | Ativa ou desativa o link |
| `PATCH` | `/api/links/{slug}/expiration` | Atualiza ou remove a data de expiração |
| `DELETE` | `/api/links/{slug}` | Exclui o link e seu histórico permanentemente |
| `DELETE` | `/api/links/clear-all` | Apaga todo o histórico (⚠️ ver nota de segurança abaixo) |
| `GET` | `/r/{slug}` | Redireciona para a URL original e registra o clique |

## Segurança

- **Proteção contra links maliciosos**: URLs com esquema diferente de
  `http`/`https`, apontando para `localhost` ou para IPs privados/loopback
  (incluindo verificação de DNS rebinding) são rejeitadas na criação
- **Rate limiting** nativo do ASP.NET Core na criação de links
- **CORS restrito** à origem configurada em `AllowedFrontendOrigins`
  (sem `*` em produção)
- **Security headers**: `X-Content-Type-Options`, `X-Frame-Options`,
  `Referrer-Policy`
- **Validação de entrada** centralizada via FluentValidation em todos os DTOs
- Nenhuma credencial ou string de conexão sensível commitada — `*.db` e
  `appsettings.Production.json` estão no `.gitignore`
- ⚠️ **Nota:** o endpoint `DELETE /api/links/clear-all` não tem rate limiting
  nem autenticação — adequado para uso pessoal/local, mas **não deve ser
  exposto publicamente sem adicionar autenticação antes**.

## Limitações conhecidas

- Não há autenticação — qualquer pessoa com acesso à API pode criar, editar
  ou apagar links. Adequado para uso pessoal; um pré-requisito para deploy
  público seria adicionar autenticação (ex.: chave de API ou login).
- O cache do Redis guarda apenas `slug → URL`; um link pode continuar
  redirecionando por até 24h (TTL do cache) após expirar naturalmente, caso
  ninguém tenha alterado seu status manualmente nesse meio-tempo.
- Sem testes automatizados (unitários ou de integração) ainda.

---

<div align="center">

Construído por [Gabriel Oliveira Prado](https://github.com/Gabriel-Oliveira-Prado)

</div>
