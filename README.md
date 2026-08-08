<div align="center">

# ⚡ LinkPulse

**Encurtador de links profissional com analytics em tempo real**

[![.NET 10](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React 19](https://img.shields.io/badge/React_19-20232A?style=for-the-badge&logo=react&logoColor=61DAFB)](https://react.dev/)
[![Redis](https://img.shields.io/badge/Redis-DC382D?style=for-the-badge&logo=redis&logoColor=white)](https://redis.io/)
[![Aspire](https://img.shields.io/badge/.NET_Aspire-7B2FBE?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspire)
[![xUnit](https://img.shields.io/badge/Tests-xUnit-F5A623?style=for-the-badge)](LinkPulse.Tests/)
[![Swagger](https://img.shields.io/badge/Docs-Swagger-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)](http://localhost:5000/swagger)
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

![Analytics](docs/screenshots/link-stats.png)

> Histórico de 30 dias, top referrers e breakdown por tipo de dispositivo (Mobile / Desktop / Tablet).

---

### Página de link não encontrado

![Not Found](docs/screenshots/link-not-found.png)

> Página 404 customizada para links inexistentes, inativos ou expirados — com HTML estilizado em vez de JSON.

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
| **Segurança** | API Key | Header `X-Api-Key` obrigatório em todas as rotas `/api/v1/*` |
| **Segurança** | Proteção SSRF | Bloqueia IPs privados, localhost, IPv6 site-local, DNS rebinding |
| **Segurança** | Security Headers | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` via NetEscapades |
| **Segurança** | CORS | Restrito à origem do frontend por configuração |
| **Qualidade** | FluentValidation | Validação Fail-Fast em todos os DTOs antes de tocar no banco |
| **Qualidade** | ProblemDetails | Erros padronizados RFC 7807 em todas as respostas de erro |
| **Qualidade** | Testes unitários | xUnit: DeviceDetector, SlugGenerator, UrlSecurityValidator |
| **Qualidade** | Testes de integração | `WebApplicationFactory` + `InMemoryDatabase`, sem Docker |
| **Dev** | Swagger / OpenAPI | Docs interativos com autenticação em `/swagger` (dev + staging) |
| **Dev** | Versionamento de API | Rotas sob `/api/v1/`, legadas em `/api/` para retrocompatibilidade |
| **Dev** | Ambientes isolados | `Development`, `Staging`, `Production` com configs separadas |
| **Dev** | .NET Aspire | Orquestração local com Service Discovery e dashboard de observabilidade |

---

## O que ainda não está implementado

| Feature | Por que não está aqui |
|---|---|
| Autenticação de usuário (JWT/OAuth) | O projeto é pessoal/single-tenant. Adicionar multi-usuário requer modelo de dados diferente |
| SDK cliente (NuGet/NPM) | Aguarda a API v1 estabilizar por completo |
| Testes de carga (k6) | Planejado para validar o throughput do cache Redis antes do primeiro deploy |
| PostgreSQL | SQLite serve para o volume atual. Migração é possível sem alterar o código (só o provider EF Core) |
| CI/CD (GitHub Actions) | Não configurado ainda — deploy é manual |
| Domínio customizado por link | Requer reverse proxy (Nginx/Caddy) + lógica de multi-tenant |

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

### 2. Configure a API Key (desenvolvimento)

```bash
cd LinkPulse.Server
dotnet user-secrets set "ApiKey:ValidKeys:0" "minha-chave-dev"
```

### 3. Instale dependências do frontend

```bash
cd ../frontend
npm install
```

### 4. Suba tudo com o Aspire

```bash
cd ../LinkPulse.AppHost
dotnet run
```

O Aspire sobe tudo automaticamente e abre o dashboard de observabilidade:

| Serviço | URL |
|---|---|
| Frontend React | http://localhost:5173 |
| API .NET | http://localhost:5000 |
| Swagger UI | http://localhost:5000/swagger |
| Aspire Dashboard | http://localhost:15888 |

---

## Ambientes

| Ambiente | `ASPNETCORE_ENVIRONMENT` | Banco | Swagger | Rate Limit | Logs |
|---|---|---|---|---|---|
| **Development** | `Development` | `linkpulse.db` (local) | ✅ | 1000 req/min (relaxado) | `Debug` |
| **Staging** | `Staging` | `/data/linkpulse-staging.db` | ✅ | 10 / 30 req/min | `Information` |
| **Production** | `Production` | `/data/linkpulse.db` | ❌ | 10 / 30 req/min | `Warning` |

```bash
# Linux / macOS
export ASPNETCORE_ENVIRONMENT=Staging

# Windows (PowerShell)
$env:ASPNETCORE_ENVIRONMENT = "Staging"

# Docker
-e ASPNETCORE_ENVIRONMENT=Production
```

### Variáveis obrigatórias em produção

```bash
ConnectionStrings__DefaultConnection="Data Source=/data/linkpulse.db"
ApiKey__ValidKeys__0="chave-principal"
ApiKey__ValidKeys__1="chave-rotacao"     # rotação sem downtime
AllowedFrontendOrigins="https://linkpulse.app"
OTEL_EXPORTER_OTLP_ENDPOINT="http://otel-collector:4317"  # opcional
```

> **Segurança:** nunca versione chaves em `appsettings.*.json`. Use `dotnet user-secrets` em dev e variáveis de ambiente nos demais ambientes.

---

## Autenticação

Todas as rotas `/api/v1/*` exigem o header `X-Api-Key`. Rotas públicas (`/r/{slug}`, `/health`, `/alive`) não precisam de chave.

```bash
curl -X POST http://localhost:5000/api/v1/links \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: minha-chave-dev" \
  -d '{ "originalUrl": "https://www.example.com" }'
```

| Situação | Status | Mensagem |
|---|---|---|
| Header ausente | `401` | O header `X-Api-Key` é obrigatório |
| Chave inválida | `403` | A API Key fornecida é inválida |

---

## Referência da API v1

Base URL: `http://localhost:5000/api/v1` — todos os endpoints abaixo requerem `X-Api-Key`.

> Documentação interativa completa disponível em `/swagger` nos ambientes Development e Staging.

### `POST /api/v1/links` — Criar link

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

### `GET /api/v1/links` — Listar com paginação

```
GET /api/v1/links?page=1&pageSize=10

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

### `GET /api/v1/links/{slug}/stats` — Analytics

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

### `PATCH /api/v1/links/{slug}/toggle` — Ativar / Desativar

Sem body. Inverte `isActive` e invalida o cache Redis imediatamente. Retorna `200 OK` com o link atualizado.

---

### `PATCH /api/v1/links/{slug}/expiration` — Atualizar expiração

```json
{ "expiresAt": "2026-06-30T23:59:59Z" }  // null remove a expiração
```

Data no passado → `400`. Slug inexistente → `404`.

---

### `DELETE /api/v1/links/{slug}` — Excluir link

Remove permanentemente o link e todo seu histórico de cliques. Retorna `204 No Content`.

---

### `DELETE /api/v1/links/clear-all?confirm=true` — Limpar tudo

Operação destrutiva. Requer `?confirm=true`. Esvazia o banco e o cache Redis. Retorna `204 No Content`.

---

### `GET /r/{slug}` — Redirecionar (público, sem API Key)

| Status | Quando |
|---|---|
| `302 Found` | Link ativo e válido → redireciona para `originalUrl` |
| `404 Not Found` | Slug inexistente, link inativo ou expirado |

---

## Rate Limiting

Implementado com a API nativa do ASP.NET Core (Fixed Window por IP). Em Development o limite é 1000 req/min para facilitar testes.

| Política | Endpoints | Limite (prod) | Janela |
|---|---|---|---|
| `LinkCreationPolicy` | `POST /api/v1/links` | 10 req | 1 minuto |
| `ApiManagementPolicy` | Demais rotas `/api/v1/*` | 30 req | 1 minuto |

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
- API Key → chave fixa `test-api-key-integration`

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
│   │   ├── LinkEndpoints.cs        # Rotas /api/* (mantidas para retrocompatibilidade)
│   │   ├── LinkEndpointsV1.cs      # Rotas versionadas /api/v1/*
│   │   └── ErrorPages.cs           # HTML customizado para 404 não-API
│   ├── Middleware/
│   │   └── ApiKeyMiddleware.cs     # Autenticação X-Api-Key + ApiKeyOptions
│   ├── OpenApi/
│   │   └── OpenApiExtensions.cs    # Swagger com segurança X-Api-Key + servers por ambiente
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
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   ├── appsettings.Staging.json
│   └── appsettings.Production.json
│
├── LinkPulse.Tests/                # xUnit
│   ├── DeviceDetectorTests.cs
│   ├── SlugGeneratorTests.cs
│   ├── UrlSecurityValidatorTests.cs
│   └── Integration/
│       ├── LinkPulseWebFactory.cs          # WebApplicationFactory com InMemory + sem Redis
│       └── LinkApiIntegrationTests.cs      # 12 testes E2E cobrindo todos os endpoints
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
| API Key (autenticação) | ✅ Implementado |
| Versionamento `/api/v1/` | ✅ Implementado |
| Swagger / OpenAPI | ✅ Implementado |
| Testes unitários (xUnit) | ✅ Implementado |
| Testes de integração (WebApplicationFactory) | ✅ Implementado |
| Ambientes isolados (dev / staging / prod) | ✅ Implementado |
| Autenticação de usuário (JWT / multi-tenant) | 🔲 Planejado |
| SDK cliente NuGet | 🔲 Planejado |
| Testes de carga (k6) | 🔲 Planejado |
| PostgreSQL (provider alternativo) | 🔲 Planejado |
| CI/CD (GitHub Actions) | 🔲 Planejado |

---

## Licença

MIT — veja [LICENSE](LICENSE) para detalhes.

---

<div align="center">
  Feito por <a href="https://github.com/Gabriel-Oliveira-Prado">Gabriel Oliveira</a>
</div>
