<div align="center">

# ⚡ LinkPulse

**Encurtador de links profissional com analytics em tempo real**

[![.NET 10](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React 19](https://img.shields.io/badge/React_19-20232A?style=for-the-badge&logo=react&logoColor=61DAFB)](https://react.dev/)
[![Redis](https://img.shields.io/badge/Redis-DC382D?style=for-the-badge&logo=redis&logoColor=white)](https://redis.io/)
[![Aspire](https://img.shields.io/badge/.NET_Aspire-7B2FBE?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspire)
[![xUnit](https://img.shields.io/badge/Tests-xUnit-F5A623?style=for-the-badge)](LinkPulse.Tests/)
[![MIT](https://img.shields.io/badge/License-MIT-22C55E?style=for-the-badge)](LICENSE)

</div>

---

## O que é o LinkPulse?

LinkPulse é um **encurtador de links full-stack de produção** — não um tutorial, um projeto real. Cada pedaço da stack foi escolhido por uma razão técnica: .NET Aspire para orquestração com zero configuração, Redis com TTL inteligente para redirects abaixo de 5 ms, e uma fila `Channel<T>` que desacopla o redirect da escrita no banco para que o usuário nunca espere por I/O de banco de dados.

---

## Screenshots

### Tela inicial — criar link

![Home](docs/screenshots/home.png)

> Cria um link curto com slug automático (Base62, 7 chars) ou customizado. Opções avançadas: slug personalizado e data de expiração.

---

### Dashboard — gerenciar links

![Dashboard](docs/screenshots/dashboard.png)

> Lista paginada de todos os links com contagem de cliques, status (ativo/expirado/inativo) e ações rápidas.

---

### Análise de cliques

![Analytics](docs/screenshots/stats.png)

> Histórico de 30 dias, top referrers e breakdown por tipo de dispositivo (Mobile / Desktop / Tablet).

---

### Página de link não encontrado

![Not Found](docs/screenshots/link-not-found.png)

> Página 404 customizada para links inexistentes, inativos ou expirados — com HTML estilizado em vez de JSON.

> **Nota:** `home.png`, `dashboard.png` e `stats.png` são geradas rodando o app localmente. Execute `dotnet run` no `LinkPulse.AppHost` e depois `node docs/screenshots/capture.mjs` para preenchê-las. A imagem `link-not-found.png` já vem incluída no repositório, pois é uma página HTML estática renderizada pelo próprio backend.

---

## Arquitetura

```
┌──────────────────────────────────────────────────────────────┐
│                     .NET Aspire AppHost                       │
│          (orquestra tudo com um único `dotnet run`)           │
└────────────────────────┬─────────────────────────────────────┘
                         │ sobe
           ┌─────────────┼──────────────┐
           ▼             ▼              ▼
    ┌────────────┐  ┌──────────┐  ┌─────────┐
    │  React 19  │  │ ASP.NET  │  │  Redis  │
    │  Vite 8    │  │ Core 10  │  │  Cache  │
    │  :5173     │  │  :5000   │  │  :6379  │
    └────────────┘  └────┬─────┘  └─────────┘
                         │
               ┌─────────┼──────────┐
               ▼         ▼          ▼
          ┌─────────┐ ┌──────┐ ┌──────────────┐
          │ SQLite  │ │ OTEL │ │   Background  │
          │   DB    │ │ Logs │ │   ClickQueue  │
          └─────────┘ └──────┘ └──────────────┘
```

O Aspire AppHost declara Redis e o servidor como recursos nomeados. O Service Discovery resolve `redis://cache` automaticamente — **nenhuma string de conexão hardcoded** no código da aplicação.

---

## Fluxo de redirecionamento

```
GET /r/{slug}
      │
      ▼
┌────────────┐   HIT   ┌──────────────────┐
│   Redis    │ ──────▶ │  302 Redirect ⚡  │
│ slug:{...} │         │    (< 5 ms)       │
└────────────┘         └──────────────────┘
      │ MISS
      ▼
┌────────────┐
│   SQLite   │──┬─────────────────────────────────────┐
└────────────┘  │                                     │
                ▼                                     ▼
      ┌──────────────────┐              ┌─────────────────────┐
      │  Grava no Redis  │              │  Channel<Click>     │
      │  TTL inteligente │              │  (fire-and-forget)  │
      └──────────────────┘              └──────────┬──────────┘
                                                   │ background
      ┌──────────────────┐              ┌──────────▼──────────┐
      │   302 Redirect   │              │  ClickProcessor     │
      │    (< 20 ms)     │              │  salva no SQLite    │
      └──────────────────┘              └─────────────────────┘
```

O usuário recebe o redirect **antes** do clique ser salvo no banco. O `BackgroundService` drena a fila de forma independente, com `CancellationToken` para **Graceful Shutdown** — nenhum clique é perdido ao reiniciar o servidor.

---

## O que já está implementado

| Categoria | Feature | Detalhe |
|---|---|---|
| **Core** | Encurtamento | Slug automático Base62 (7 chars) ou customizado |
| **Core** | Redirecionamento | HTTP 302, < 5 ms com cache quente |
| **Core** | Expiração | Data/hora por link, invalida automaticamente |
| **Core** | Ativar / Desativar | Pausa links sem apagar histórico |
| **Core** | Analytics | 30 dias de cliques, top referrers, breakdown por dispositivo |
| **Core** | Dashboard | Lista paginada (máx. 50/página), filtros, ações rápidas |
| **Performance** | Cache Redis | Cache-aside com TTL que respeita expiração do link |
| **Performance** | Fila assíncrona | `Channel<Click>` + `BackgroundService` desacopla redirect do banco |
| **Performance** | Paginação | `PagedResult<T>` em todos os endpoints de listagem |
| **Robustez** | Rate Limiting | ASP.NET Core nativo: 10 req/min (criação), 30 req/min (gerenciamento) por IP |
| **Robustez** | Retry + Circuit Breaker | `AddStandardResilienceHandler` do Aspire em todos os `HttpClient` |
| **Robustez** | Graceful Shutdown | `CancellationToken` drena a fila antes de encerrar |
| **Robustez** | Health Checks | `/health` (readiness) + `/alive` (liveness) + OpenTelemetry |
| **Segurança** | Proteção SSRF | Bloqueia IPs privados, localhost, IPv6 site-local, DNS rebinding |
| **Segurança** | Security Headers | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` via NetEscapades |
| **Segurança** | CORS | Restrito à origem do frontend por configuração |
| **Qualidade** | FluentValidation | Validação Fail-Fast em todos os DTOs antes de tocar no banco |
| **Qualidade** | ProblemDetails | Erros padronizados RFC 7807 em todas as respostas de erro |
| **Qualidade** | Testes unitários | xUnit: DeviceDetector, SlugGenerator, UrlSecurityValidator |
| **Qualidade** | Testes de integração | `WebApplicationFactory` + `InMemoryDatabase`, sem Docker |
| **Dev** | .NET Aspire | Orquestração local com Service Discovery e dashboard de observabilidade |

---

## O que ainda não está implementado

| Feature | Observação |
|---|---|
| Autenticação (API Key / JWT) | O projeto é pessoal/single-tenant. Qualquer um com acesso à API pode criar, editar ou apagar links. Pré-requisito para deploy público |
| Versionamento de API (`/api/v1/`) | Rotas ainda estão em `/api/*`. Necessário antes de qualquer breaking change |
| Swagger / OpenAPI | Sem documentação interativa ainda. Referência de endpoints disponível neste README |
| Ambientes separados (staging / prod) | Um único `appsettings.json`. Configs de produção devem vir de variáveis de ambiente |
| Domínio customizado por link | Requer reverse proxy (Nginx/Caddy) + modelo multi-tenant |
| PostgreSQL | SQLite atende o volume atual. Migração só requer trocar o provider EF Core |
| CI/CD (GitHub Actions) | Deploy ainda é manual |

---

## Requisitos

| Ferramenta | Versão |
|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.0+ |
| [Node.js](https://nodejs.org/) | 20+ |
| [Docker](https://www.docker.com/) | Qualquer (para o Redis via Aspire) |
| .NET Aspire workload | `dotnet workload install aspire` |

---

## Instalação e execução

### 1. Clone

```bash
git clone https://github.com/Gabriel-Oliveira-Prado/LinkPulse.git
cd LinkPulse
```

### 2. Instale dependências do frontend

```bash
cd frontend
npm install
```

### 3. Suba tudo com o Aspire

```bash
cd ../LinkPulse.AppHost
dotnet run
```

O Aspire sobe tudo automaticamente — Redis via Docker e o dashboard de observabilidade:

| Serviço | URL |
|---|---|
| Frontend React | http://localhost:5173 |
| API .NET | http://localhost:5000 |
| Aspire Dashboard | http://localhost:15888 |

---

## Configuração

| Variável / chave | Onde | Descrição |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `appsettings.json` / env var | String de conexão do SQLite |
| `AllowedFrontendOrigins` | `appsettings.json` | Origens permitidas no CORS |

O EF Core aplica as migrations automaticamente na inicialização — nenhum comando manual necessário.

---

## Referência da API

Base URL: `http://localhost:5000`

### `POST /api/links` — Criar link

```json
// Request
{
  "originalUrl": "https://www.example.com/pagina-longa",
  "customSlug": "meu-link",           // opcional
  "expiresAt": "2025-12-31T23:59:59Z" // opcional
}

// 201 Created
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "slug": "meu-link",
  "originalUrl": "https://www.example.com/pagina-longa",
  "createdAt": "2025-01-15T10:30:00Z",
  "expiresAt": "2025-12-31T23:59:59Z",
  "isActive": true,
  "totalClicks": 0
}
```

| Status | Quando |
|---|---|
| `400` | URL inválida ou slug com caracteres proibidos |
| `409` | Slug customizado já em uso |
| `429` | Rate limit excedido (10 req/min) |

---

### `GET /api/links` — Listar com paginação

```
GET /api/links?page=1&pageSize=10

// 200 OK
{
  "items": [...],
  "totalCount": 37,
  "page": 1,
  "pageSize": 10,
  "totalPages": 4
}
```

`pageSize` máximo: `50`.

---

### `GET /api/links/{slug}/stats` — Analytics

```json
// 200 OK
{
  "slug": "meu-link",
  "totalClicks": 142,
  "clicksByDay": [
    { "date": "2025-01-01", "count": 12 },
    { "date": "2025-01-02", "count": 8 }
  ],
  "topReferrers": [
    { "referrer": "https://twitter.com", "count": 47 },
    { "referrer": "Direto / Desconhecido", "count": 35 }
  ],
  "deviceBreakdown": [
    { "deviceType": "Mobile", "count": 89 },
    { "deviceType": "Desktop", "count": 53 }
  ]
}
```

---

### `PATCH /api/links/{slug}/toggle` — Ativar / Desativar

Sem body. Inverte `isActive` e invalida o cache Redis imediatamente. Retorna `200 OK` com o link atualizado.

---

### `PATCH /api/links/{slug}/expiration` — Atualizar expiração

```json
{ "expiresAt": "2026-06-30T23:59:59Z" }  // null remove a expiração
```

Data no passado → `400`. Slug inexistente → `404`.

---

### `DELETE /api/links/{slug}` — Excluir link

Remove permanentemente o link e todo seu histórico de cliques. Retorna `204 No Content`.

---

### `DELETE /api/links/clear-all?confirm=true` — Limpar tudo

Operação destrutiva. Requer `?confirm=true`. Esvazia o banco e o cache Redis. Retorna `204 No Content`.

---

### `GET /r/{slug}` — Redirecionar

| Status | Quando |
|---|---|
| `302 Found` | Link ativo e válido → redireciona para `originalUrl` |
| `404 Not Found` | Slug inexistente, link inativo ou expirado |

---

## Rate Limiting

Implementado com a API nativa do ASP.NET Core (Fixed Window por IP). Em Development o limite é 1000 req/min para facilitar testes.

| Política | Endpoints | Limite | Janela |
|---|---|---|---|
| `LinkCreationPolicy` | `POST /api/links` | 10 req/min por IP | 1 minuto |
| `ApiManagementPolicy` | Demais rotas `/api/*` | 30 req/min por IP | 1 minuto |

Resposta ao exceder: `429 Too Many Requests` com body `ProblemDetails`.

---

## Health Checks

| Endpoint | Tipo | Para usar em |
|---|---|---|
| `GET /health` | **Readiness** | Kubernetes `readinessProbe` — app pronta para tráfego |
| `GET /alive` | **Liveness** | Kubernetes `livenessProbe` — processo vivo |

Ambos retornam `200 OK`. O `/health` filtra traces do OpenTelemetry para não poluir os dashboards de observabilidade.

---

## Testes

### Unitários

```bash
cd LinkPulse.Tests
dotnet test --filter "Category!=Integration"
```

| Suite | O que cobre |
|---|---|
| `DeviceDetectorTests` | Classificação Mobile / Desktop / Tablet por User-Agent |
| `SlugGeneratorTests` | Unicidade, tamanho (7 chars) e charset Base62 |
| `UrlSecurityValidatorTests` | Bloqueio de IPs privados, localhost, URLs malformadas, SSRF |

### Integração

```bash
dotnet test --filter "Category=Integration"
```

Sobem a API completa **em memória, sem Docker**. A `LinkPulseWebFactory` substitui:
- SQLite → `InMemoryDatabase` isolado por suite (sem contaminação entre testes paralelos)
- Redis → removido (endpoints fazem fallback gracioso com `redis == null`)

Cobre todos os endpoints: criação, listagem paginada, analytics, toggle, expiração, deleção, redirecionamento e health checks.

---

## Estrutura do projeto

```
LinkPulse/
├── LinkPulse.AppHost/              # Orquestrador .NET Aspire
│   └── AppHost.cs                  # Declara Redis, servidor e frontend como recursos nomeados
│
├── LinkPulse.Server/               # ASP.NET Core 10 Minimal API
│   ├── Endpoints/
│   │   ├── LinkEndpoints.cs        # Todos os endpoints /api/links e /r/{slug}
│   │   └── ErrorPages.cs           # HTML customizado para 404 não-API
│   ├── Services/
│   │   ├── ClickQueue.cs           # Channel<Click> + ClickProcessorBackgroundService
│   │   ├── DeviceDetector.cs       # Classificação Mobile/Desktop/Tablet por User-Agent
│   │   ├── SlugGenerator.cs        # Base62, 7 chars, colisão-safe
│   │   └── UrlSecurityValidator.cs # Anti-SSRF: IPs privados, localhost, IPv6, DNS rebinding
│   ├── Data/
│   │   └── LinkPulseDbContext.cs   # EF Core + SQLite, migrations automáticas no startup
│   ├── Models/                     # Link.cs, Click.cs
│   ├── Dtos/                       # LinkDtos.cs — DTOs + FluentValidation validators
│   ├── Extensions.cs               # Health checks, OpenTelemetry, Service Discovery, Retry
│   ├── Program.cs                  # Pipeline completo com todos os middlewares
│   └── appsettings.json
│
├── LinkPulse.Tests/                # xUnit
│   ├── DeviceDetectorTests.cs
│   ├── SlugGeneratorTests.cs
│   └── UrlSecurityValidatorTests.cs
│
├── frontend/                       # React 19 + Vite 8
│   └── src/
│       ├── components/             # Button, Input, Card, Badge, Skeleton, PulseLoader, Logo
│       ├── lib/
│       │   ├── api.js              # fetchWithTimeout (10s AbortController) + erros centralizados
│       │   └── swal.js             # Wrapper SweetAlert2 para toasts
│       └── pages/
│           ├── Home.jsx            # Criar link + lista de recentes
│           ├── Dashboard.jsx       # Lista paginada + ações em massa
│           └── LinkStats.jsx       # Gráfico 30 dias + referrers + dispositivos
│
└── docs/screenshots/               # Capturas de tela das 4 telas do app
```

---

## Roadmap

| Feature | Status |
|---|---|
| Cache Redis com TTL inteligente | ✅ Implementado |
| Fila assíncrona + Graceful Shutdown | ✅ Implementado |
| Rate Limiting nativo ASP.NET Core | ✅ Implementado |
| FluentValidation (Fail-Fast) | ✅ Implementado |
| Proteção SSRF | ✅ Implementado |
| Security Headers (NetEscapades) | ✅ Implementado |
| Health Checks + OpenTelemetry | ✅ Implementado |
| Retry + Circuit Breaker (Aspire) | ✅ Implementado |
| Paginação | ✅ Implementado |
| Testes unitários (xUnit) | ✅ Implementado |
| Testes de integração (WebApplicationFactory) | ✅ Implementado |

---

## Licença

MIT — veja [LICENSE](LICENSE) para detalhes.

---

<div align="center">
  Feito por <a href="https://github.com/Gabriel-Oliveira-Prado">Gabriel-Oliveira-Prado</a>
</div>
