<div align="center">

# LinkPulse

**Encurtador de links com analytics em tempo real**

[![.NET 10](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React 19](https://img.shields.io/badge/React_19-20232A?style=for-the-badge&logo=react&logoColor=61DAFB)](https://react.dev/)
[![Redis](https://img.shields.io/badge/Redis-DC382D?style=for-the-badge&logo=redis&logoColor=white)](https://redis.io/)
[![.NET Aspire](https://img.shields.io/badge/.NET_Aspire-7B2FBE?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspire)
[![xUnit](https://img.shields.io/badge/Testes-xUnit-F5A623?style=for-the-badge)](LinkPulse.Tests/)
[![MIT](https://img.shields.io/badge/Licença-MIT-22C55E?style=for-the-badge)](LICENSE.txt)

</div>

---

## O que é

LinkPulse é um encurtador de links pessoal com um objetivo direto: gerar links curtos e entender o que acontece com eles depois — quantos cliques, quando, de onde e em que dispositivo. Cada número na tela vem de um clique real, registrado de forma assíncrona para não atrasar nenhum redirecionamento.

Não é um tutorial nem um CRUD. A stack foi escolhida por razões técnicas concretas: .NET Aspire para orquestração com zero configuração, Redis com TTL inteligente para redirects abaixo de 5 ms, e uma fila `Channel<T>` que desacopla o redirect da escrita no banco — o usuário nunca espera por I/O de banco de dados.

---

## Funcionalidades

- Encurtamento com **slug automático** (Base62, 7 chars, colisão-safe) ou **slug customizado**
- **Expiração opcional** por data/hora, com reativação posterior sem perder o histórico
- **Ativar / desativar** um link sem apagar seus cliques
- **Analytics por link**: cliques nos últimos 30 dias, top 5 referrers, breakdown por dispositivo (Desktop / Mobile / Tablet / Bot)
- **Dashboard** com lista paginada, busca por slug ou URL, filtro por status e ações em massa
- **Página 404 estilizada** para links inexistentes, inativos ou expirados — resposta HTML em vez de JSON bruto

---

## Stack

| Camada | Tecnologia |
|---|---|
| Orquestração | .NET Aspire 13.2 |
| Backend | ASP.NET Core 10 Minimal API |
| Banco de dados | SQLite + Entity Framework Core |
| Cache | Redis via StackExchange.Redis (Aspire Service Discovery) |
| Validação | FluentValidation |
| Segurança HTTP | NetEscapades.AspNetCore.SecurityHeaders + Rate Limiting nativo |
| Observabilidade | OpenTelemetry (traces, métricas, health checks) |
| Frontend | React 19 + Vite 8 |
| Gráficos | Recharts |
| Diálogos | SweetAlert2 |

---

## Arquitetura

```
┌──────────────────────────────────────────────────────────┐
│                   LinkPulse.AppHost                       │
│           (orquestrador .NET Aspire)                      │
└────────────┬──────────────────┬──────────────┬───────────┘
             │                  │              │
             ▼                  ▼              ▼
    ┌─────────────────┐  ┌────────────┐  ┌─────────┐
    │  React 19       │  │ ASP.NET    │  │  Redis  │
    │  Vite 8         │  │ Core 10    │  │  Cache  │
    │  :5173          │  │ :5000      │  │  :6379  │
    └─────────────────┘  └─────┬──────┘  └─────────┘
                               │
                 ┌─────────────┼──────────────┐
                 ▼             ▼              ▼
           ┌──────────┐  ┌────────┐  ┌──────────────┐
           │  SQLite  │  │  OTEL  │  │  Background  │
           │    DB    │  │  Logs  │  │  ClickQueue  │
           └──────────┘  └────────┘  └──────────────┘
```

O Aspire AppHost declara Redis e o servidor como recursos nomeados. O Service Discovery resolve `redis://cache` automaticamente — nenhuma string de conexão hardcoded no código da aplicação.

Em desenvolvimento, o Vite roda separado e usa proxy (`/api`, `/r`) para o `LinkPulse.Server`. Em produção, o build do React é publicado na pasta `wwwroot` do servidor — um único processo serve API e frontend.

---

## Fluxo de redirecionamento

```
GET /r/{slug}
      │
      ▼
┌────────────┐   HIT   ┌─────────────────────┐
│   Redis    │ ──────▶ │   302 Redirect  ⚡   │
│ slug:{...} │         │      (< 5 ms)        │
└────────────┘         └─────────────────────┘
      │ MISS
      ▼
┌────────────┐
│   SQLite   │──┬──────────────────────────────────────┐
└────────────┘  │                                      │
                ▼                                      ▼
      ┌──────────────────┐               ┌─────────────────────┐
      │  Grava no Redis  │               │   Channel<Click>    │
      │  TTL inteligente │               │   (fire-and-forget) │
      └──────────────────┘               └──────────┬──────────┘
                                                    │ background
      ┌──────────────────┐               ┌──────────▼──────────┐
      │   302 Redirect   │               │   ClickProcessor    │
      │     (< 20 ms)    │               │   salva no SQLite   │
      └──────────────────┘               └─────────────────────┘
```

O usuário recebe o redirect antes do clique ser salvo no banco. O `BackgroundService` drena a fila de forma independente com `CancellationToken` — nenhum clique é perdido ao reiniciar o servidor.

---

## O que já está implementado

| Categoria | Feature | Detalhe |
|---|---|---|
| **Core** | Encurtamento | Slug automático Base62 (7 chars) ou customizado |
| **Core** | Redirecionamento | HTTP 302, < 5 ms com cache quente |
| **Core** | Expiração | Data/hora por link, invalida automaticamente |
| **Core** | Ativar / Desativar | Pausa links sem apagar histórico |
| **Core** | Analytics | 30 dias de cliques, top referrers, breakdown por dispositivo |
| **Core** | Dashboard | Lista paginada (máx. 50/página), busca, filtros e ações rápidas |
| **Performance** | Cache Redis | Cache-aside com TTL que respeita a expiração do link |
| **Performance** | Fila assíncrona | `Channel<Click>` + `BackgroundService` desacopla redirect do banco |
| **Performance** | Paginação | `PagedResult<T>` em todos os endpoints de listagem |
| **Robustez** | Rate Limiting | ASP.NET Core nativo: 10 req/min (criação), 30 req/min (gerenciamento) por IP |
| **Robustez** | Retry + Circuit Breaker | `AddStandardResilienceHandler` do Aspire em todos os `HttpClient` |
| **Robustez** | Graceful Shutdown | `CancellationToken` drena a fila antes de encerrar |
| **Robustez** | Health Checks | `/health` (readiness) + `/alive` (liveness) com OpenTelemetry |
| **Segurança** | Proteção SSRF | Bloqueia IPs privados, localhost, IPv6 site-local, DNS rebinding |
| **Segurança** | Security Headers | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` via NetEscapades |
| **Segurança** | CORS | Restrito à origem do frontend configurada em `AllowedFrontendOrigins` |
| **Qualidade** | FluentValidation | Validação Fail-Fast em todos os DTOs antes de tocar no banco |
| **Qualidade** | ProblemDetails | Erros padronizados RFC 7807 em todas as respostas de erro |
| **Qualidade** | Testes unitários | xUnit: `DeviceDetectorTests`, `SlugGeneratorTests`, `UrlSecurityValidatorTests` |
| **Dev** | .NET Aspire | Orquestração local com Service Discovery e dashboard de observabilidade |

---

## O que ainda não está implementado

| Feature | Observação |
|---|---|
| Autenticação (API Key / JWT) | Projeto single-tenant. Qualquer um com acesso à API pode criar, editar ou apagar links. Pré-requisito obrigatório para deploy público |
| Versionamento de API (`/api/v1/`) | Rotas estão em `/api/*`. Necessário antes de qualquer breaking change |
| Swagger / OpenAPI | Sem documentação interativa. Referência completa de endpoints neste README |
| Ambientes separados (staging / prod) | Um único `appsettings.json`. Configs de produção devem vir de variáveis de ambiente |
| Testes de integração | Cobertura existe nos unitários; testes E2E com `WebApplicationFactory` ainda não foram adicionados |
| PostgreSQL | SQLite atende o volume atual. Migração exige apenas trocar o provider EF Core |
| CI/CD (GitHub Actions) | Deploy ainda é manual |

---

## Requisitos

| Ferramenta | Versão mínima |
|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.0 |
| [Node.js](https://nodejs.org/) | 20.19 ou 22.12 |
| [Docker Desktop](https://www.docker.com/) | Qualquer — o Aspire sobe o Redis automaticamente |
| .NET Aspire workload | `dotnet workload install aspire` |

---

## Como rodar

```bash
# 1. Clonar
git clone https://github.com/Gabriel-Oliveira-Prado/LinkPulse.git
cd LinkPulse

# 2. Dependências do frontend
cd frontend && npm install && cd ..

# 3. Subir tudo com o Aspire (backend + Redis + frontend)
dotnet run --project LinkPulse.AppHost
```

O Aspire abre o dashboard de observabilidade automaticamente e exibe as URLs de cada serviço:

| Serviço | URL padrão |
|---|---|
| Frontend React | http://localhost:5173 |
| API .NET | http://localhost:5000 |
| Aspire Dashboard | http://localhost:15888 |

O frontend também pode ser rodado separadamente com `npm run dev` dentro de `frontend/` — nesse caso o `LinkPulse.Server` precisa estar rodando à parte para o proxy do Vite funcionar.

O EF Core aplica as migrations automaticamente na inicialização. O arquivo `linkpulse.db` é criado na primeira execução — nenhum comando manual necessário.

---

## Configuração

| Chave | Onde | Descrição |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `appsettings.json` / env var | Caminho do arquivo SQLite |
| `AllowedFrontendOrigins` | `appsettings.json` | Origens permitidas no CORS (sem `*` em produção) |

---

## Referência da API

Base URL: `http://localhost:5000`

### Tabela de endpoints

| Método | Rota | Descrição | Rate limit |
|---|---|---|---|
| `POST` | `/api/links` | Cria um link curto | 10 req/min por IP |
| `GET` | `/api/links` | Lista links paginados (`?page=&pageSize=`) | 30 req/min por IP |
| `GET` | `/api/links/{slug}/stats` | Analytics do link | 30 req/min por IP |
| `PATCH` | `/api/links/{slug}/toggle` | Ativa ou desativa o link | 30 req/min por IP |
| `PATCH` | `/api/links/{slug}/expiration` | Atualiza ou remove a data de expiração | 30 req/min por IP |
| `DELETE` | `/api/links/{slug}` | Exclui o link e seu histórico permanentemente | 30 req/min por IP |
| `DELETE` | `/api/links/clear-all?confirm=true` | Remove todos os links ⚠️ | 30 req/min por IP |
| `GET` | `/r/{slug}` | Redireciona para a URL original | — |
| `GET` | `/health` | Readiness check | — |
| `GET` | `/alive` | Liveness check | — |

---

### `POST /api/links`

```json
// Request
{
  "originalUrl": "https://www.example.com/pagina-muito-longa",
  "customSlug": "meu-link",            // opcional
  "expiresAt": "2025-12-31T23:59:59Z"  // opcional
}

// 201 Created
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "slug": "meu-link",
  "originalUrl": "https://www.example.com/pagina-muito-longa",
  "createdAt": "2025-01-15T10:30:00Z",
  "expiresAt": "2025-12-31T23:59:59Z",
  "isActive": true,
  "totalClicks": 0
}
```

| Status | Quando |
|---|---|
| `400` | URL inválida, esquema não-HTTP/HTTPS, campo ausente |
| `409` | Slug customizado já em uso |
| `429` | Rate limit excedido |

---

### `GET /api/links`

```
GET /api/links?page=1&pageSize=10

// 200 OK
{
  "items": [ ... ],
  "totalCount": 37,
  "page": 1,
  "pageSize": 10,
  "totalPages": 4
}
```

`pageSize` máximo: `50`.

---

### `GET /api/links/{slug}/stats`

```json
// 200 OK
{
  "slug": "meu-link",
  "originalUrl": "https://www.example.com/pagina-muito-longa",
  "createdAt": "2025-01-15T10:30:00Z",
  "expiresAt": null,
  "isActive": true,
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

### `PATCH /api/links/{slug}/toggle`

Sem body. Inverte `isActive` e invalida o cache Redis imediatamente. Retorna `200 OK` com o link atualizado.

---

### `PATCH /api/links/{slug}/expiration`

```json
{ "expiresAt": "2026-06-30T23:59:59Z" }
```

`null` remove a expiração. Data no passado → `400`. Slug inexistente → `404`.

---

### `DELETE /api/links/{slug}`

Remove permanentemente o link e todo seu histórico de cliques. Retorna `204 No Content`.

---

### `DELETE /api/links/clear-all?confirm=true`

Remove todos os links e cliques. Requer `?confirm=true` na query string. Retorna `204 No Content`.

> ⚠️ Sem autenticação nem rate limiting adicional. Não exponha publicamente sem proteger este endpoint.

---

### `GET /r/{slug}`

| Status | Quando |
|---|---|
| `302 Found` | Link ativo e válido → redireciona para `originalUrl` |
| `404 Not Found` | Slug inexistente, link inativo ou expirado → página HTML estilizada |

---

## Health Checks

| Endpoint | Tipo | Uso |
|---|---|---|
| `GET /health` | Readiness | Kubernetes `readinessProbe` — app pronta para receber tráfego |
| `GET /alive` | Liveness | Kubernetes `livenessProbe` — processo respondendo |

Ambos retornam `200 OK`. O `/health` é excluído dos traces do OpenTelemetry para não poluir os dashboards.

---

## Segurança

- **Anti-SSRF**: URLs com esquema diferente de `http`/`https`, apontando para `localhost`, IPs privados (10.x, 172.16–31.x, 192.168.x), loopback ou IPv6 site-local são rejeitadas na criação, incluindo verificação de DNS rebinding
- **Rate limiting** nativo do ASP.NET Core (Fixed Window por IP) em todos os endpoints de gerenciamento
- **CORS restrito** à origem configurada em `AllowedFrontendOrigins` — sem `*` em produção
- **Security headers** via NetEscapades: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`
- **Validação de entrada** centralizada via FluentValidation em todos os DTOs — rejeita a requisição antes de qualquer operação no banco
- Nenhuma credencial commitada — `*.db` e `appsettings.Production.json` estão no `.gitignore`

---

## Testes

```bash
cd LinkPulse.Tests
dotnet test
```

| Suite | O que cobre |
|---|---|
| `DeviceDetectorTests` | Classificação Mobile / Desktop / Tablet / Bot por User-Agent |
| `SlugGeneratorTests` | Unicidade, tamanho (7 chars) e charset Base62 do slug gerado |
| `UrlSecurityValidatorTests` | Bloqueio de IPs privados, localhost, IPv6, URLs malformadas, SSRF |

---

## Estrutura do projeto

```
LinkPulse/
├── LinkPulse.AppHost/
│   └── AppHost.cs                   # Declara Redis, servidor e frontend como recursos nomeados
│
├── LinkPulse.Server/
│   ├── Endpoints/
│   │   ├── LinkEndpoints.cs         # Todos os endpoints /api/links e /r/{slug}
│   │   └── ErrorPages.cs            # Página 404 HTML para links inexistentes/inativos/expirados
│   ├── Services/
│   │   ├── ClickQueue.cs            # Channel<Click> + ClickProcessorBackgroundService
│   │   ├── DeviceDetector.cs        # Classifica dispositivos por User-Agent
│   │   ├── SlugGenerator.cs         # Base62, 7 chars, colisão-safe
│   │   └── UrlSecurityValidator.cs  # Anti-SSRF: valida e normaliza URLs
│   ├── Data/
│   │   └── LinkPulseDbContext.cs    # EF Core + SQLite, migrations automáticas no startup
│   ├── Models/                      # Link.cs, Click.cs
│   ├── Dtos/                        # LinkDtos.cs com DTOs e validators FluentValidation
│   ├── Extensions.cs                # Health checks, OpenTelemetry, Retry, Service Discovery
│   ├── Program.cs                   # Pipeline completo
│   └── appsettings.json
│
├── LinkPulse.Tests/
│   ├── DeviceDetectorTests.cs
│   ├── SlugGeneratorTests.cs
│   └── UrlSecurityValidatorTests.cs
│
└── frontend/
    └── src/
        ├── components/              # Button, Input, Card, Badge, Skeleton, PulseLoader, Logo
        ├── lib/
        │   ├── api.js               # fetchWithTimeout (AbortController 10s) + erros centralizados
        │   └── swal.js              # Wrapper SweetAlert2
        └── pages/
            ├── Home.jsx             # Criar link + lista dos últimos criados
            ├── Dashboard.jsx        # Lista paginada com filtros e ações
            └── LinkStats.jsx        # Gráfico de área 30 dias + referrers + donut de dispositivos
```

---

## Licença

MIT — veja [LICENSE](LICENSE.txt) para detalhes.

---

<div align="center">
  Feito por <a href="https://github.com/Gabriel-Oliveira-Prado">Gabriel-Oliveira-Prado</a>
</div>
