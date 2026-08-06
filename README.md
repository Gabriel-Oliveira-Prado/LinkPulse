<div align="center">

<img src="docs/screenshots/logo.png" alt="LinkPulse Logo" width="120" />

# LinkPulse

**Encurtador de links com análise de cliques em tempo real**

[![.NET](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React](https://img.shields.io/badge/React_19-20232A?style=for-the-badge&logo=react&logoColor=61DAFB)](https://react.dev/)
[![Redis](https://img.shields.io/badge/Redis-DC382D?style=for-the-badge&logo=redis&logoColor=white)](https://redis.io/)
[![.NET Aspire](https://img.shields.io/badge/.NET_Aspire-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspire)

[![License: MIT](https://img.shields.io/badge/License-MIT-22C55E?style=for-the-badge)](LICENSE)
[![xUnit Tests](https://img.shields.io/badge/Tests-xUnit-F5A623?style=for-the-badge)](LinkPulse.Tests/)
[![Swagger](https://img.shields.io/badge/Docs-Swagger_UI-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)](http://localhost:5000/swagger)

</div>

---

## Índice

- [Visão Geral](#visão-geral)
- [Funcionalidades](#funcionalidades)
- [Arquitetura](#arquitetura)
- [Fluxo de Redirecionamento](#fluxo-de-redirecionamento)
- [Requisitos](#requisitos)
- [Instalação e Execução](#instalação-e-execução)
- [Ambientes](#ambientes)
- [Autenticação (API Key)](#autenticação-api-key)
- [Referência da API v1](#referência-da-api-v1)
- [Rate Limiting](#rate-limiting)
- [Health Checks](#health-checks)
- [Testes](#testes)
- [Estrutura do Projeto](#estrutura-do-projeto)
- [Roadmap](#roadmap)

---

## Visão Geral

LinkPulse é um **encurtador de links full-stack** construído com .NET Aspire, ASP.NET Core 10 Minimal API e React 19. Cada redirecionamento é processado em menos de 5 ms (via cache Redis), e cada clique é registrado de forma assíncrona — sem nunca bloquear o usuário que está sendo redirecionado.

<div align="center">
  <img src="docs/screenshots/home.png" alt="Tela inicial — criar link" width="700" />
  <p><em>Tela inicial — crie um link curto em segundos</em></p>
</div>

---

## Funcionalidades

### Core

| Feature | Detalhe |
|---|---|
| **Encurtamento** | Slug automático (7 chars, Base62) ou customizado |
| **Redirecionamento** | HTTP 302, resolve em < 5 ms com cache quente |
| **Expiração** | Data/hora configurável por link; invalida automaticamente |
| **Ativar / Desativar** | Pausa e retoma links sem apagar o histórico |
| **Analytics** | Cliques dos últimos 30 dias, top referrers, breakdown por dispositivo |
| **Dashboard** | Lista paginada com filtros, métricas e ações rápidas |

### Robustez & Performance

| Feature | Implementação |
|---|---|
| **Cache Redis** | Cache-aside com TTL inteligente (respeita expiração do link) |
| **Fila assíncrona** | `Channel<Click>` + `BackgroundService` — redirect nunca espera escrita no banco |
| **Rate Limiting** | Nativo ASP.NET Core: 10 req/min (criação) e 30 req/min (gerenciamento) por IP |
| **Retry + Circuit Breaker** | `AddStandardResilienceHandler` do Aspire em todos os `HttpClient` |
| **Graceful Shutdown** | `CancellationToken` no `BackgroundService` drena a fila antes de encerrar |
| **Health Checks** | `/health` (readiness) e `/alive` (liveness) com OpenTelemetry |
| **Proteção SSRF** | Bloqueia IPs privados, localhost, IPv6 site-local e DNS rebinding |

### Segurança

| Feature | Implementação |
|---|---|
| **Autenticação** | API Key via header `X-Api-Key` |
| **Headers HTTP** | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` via NetEscapades |
| **CORS** | Restrito à origem do frontend por configuração |
| **Validação** | FluentValidation em todos os DTOs (Fail-Fast) |
| **Erros padronizados** | `ProblemDetails` (RFC 7807) em todas as respostas de erro |

---

## Arquitetura

```
┌─────────────────────────────────────────────────────────────┐
│                    .NET Aspire AppHost                       │
│         (orquestra todos os serviços com um comando)         │
└───────────────────────┬─────────────────────────────────────┘
                        │ sobe
          ┌─────────────┼─────────────┐
          ▼             ▼             ▼
   ┌─────────────┐ ┌─────────┐ ┌──────────┐
   │  React 19   │ │ ASP.NET │ │  Redis   │
   │  Vite 8     │ │ Core 10 │ │  Cache   │
   │  :5173      │ │  :5000  │ │  :6379   │
   └─────────────┘ └────┬────┘ └──────────┘
                        │
              ┌─────────┼─────────┐
              ▼         ▼         ▼
         ┌─────────┐ ┌──────┐ ┌──────────────┐
         │ SQLite  │ │ OTEL │ │  Background  │
         │   DB    │ │ Logs │ │  ClickQueue  │
         └─────────┘ └──────┘ └──────────────┘
```

O Aspire AppHost declara Redis e o servidor como recursos nomeados. O Service Discovery resolve `redis://cache` automaticamente — nenhuma string de conexão hardcoded no código da aplicação.

---

## Fluxo de Redirecionamento

```
Usuário acessa /r/{slug}
        │
        ▼
┌──────────────────┐    HIT     ┌─────────────────────┐
│   Redis Cache    │ ─────────▶ │  Redirect 302  ⚡   │
│   slug:{slug}    │            │  (< 5 ms)            │
└──────────────────┘            └─────────────────────┘
        │ MISS
        ▼
┌──────────────────┐
│   SQLite (DB)    │
│  busca por slug  │
└────────┬─────────┘
         │ encontrado
         ├──────────────────────────────────────────┐
         ▼                                          ▼
┌──────────────────┐                    ┌──────────────────────┐
│  Grava no Redis  │                    │  Enfileira Click     │
│  TTL inteligente │                    │  Channel<Click>      │
└──────────────────┘                    │  (fire-and-forget)   │
                                        └──────────┬───────────┘
         ▼                                         │ em background
┌──────────────────┐                    ┌──────────▼───────────┐
│  Redirect 302    │                    │  ClickProcessor      │
│  (< 20 ms)       │                    │  salva no SQLite     │
└──────────────────┘                    └──────────────────────┘
```

O usuário recebe o redirect **antes** que o clique seja salvo no banco — o `BackgroundService` processa a fila de forma independente.

---

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/)
- [Docker](https://www.docker.com/) (para o Redis via Aspire)
- [.NET Aspire workload](https://learn.microsoft.com/dotnet/aspire/fundamentals/setup-tooling): `dotnet workload install aspire`

---

## Instalação e Execução

### 1. Clone o repositório

```bash
git clone https://github.com/Gabriel-Oliveira-Prado/LinkPulse.git
cd LinkPulse
```

### 2. Configure a API Key (desenvolvimento local)

```bash
cd LinkPulse.Server
dotnet user-secrets set "ApiKey:ValidKeys:0" "minha-chave-dev"
```

### 3. Instale as dependências do frontend

```bash
cd ../frontend
npm install
```

### 4. Suba tudo com o Aspire

```bash
cd ../LinkPulse.AppHost
dotnet run
```

O Aspire abre automaticamente o **dashboard** de observabilidade e sobe:

| Serviço | URL padrão |
|---|---|
| Frontend React | http://localhost:5173 |
| API .NET | http://localhost:5000 |
| Swagger UI | http://localhost:5000/swagger |
| Aspire Dashboard | http://localhost:15888 |

<div align="center">
  <img src="docs/screenshots/dashboard.png" alt="Dashboard de links" width="700" />
  <p><em>Dashboard — gerencie todos os seus links em um lugar</em></p>
</div>

---

## Ambientes

O LinkPulse usa a convenção nativa do ASP.NET Core com três ambientes isolados:

| Ambiente | `ASPNETCORE_ENVIRONMENT` | Banco | Swagger | Logs |
|---|---|---|---|---|
| **Development** | `Development` | `linkpulse-dev.db` (local) | ✅ Ativo | `Debug` |
| **Staging** | `Staging` | `/data/linkpulse-staging.db` | ✅ Ativo | `Information` |
| **Production** | `Production` | `/data/linkpulse.db` | ❌ Desativado | `Warning` |

### Como trocar de ambiente

```bash
# Linux / macOS
export ASPNETCORE_ENVIRONMENT=Staging

# Windows (PowerShell)
$env:ASPNETCORE_ENVIRONMENT = "Staging"

# Docker / container
-e ASPNETCORE_ENVIRONMENT=Production
```

### Variáveis de ambiente obrigatórias em produção

```bash
# Banco de dados
ConnectionStrings__DefaultConnection="Data Source=/data/linkpulse.db"

# API Key (suporta múltiplas para rotação sem downtime)
ApiKey__ValidKeys__0="chave-principal-producao"
ApiKey__ValidKeys__1="chave-backup-rotacao"

# CORS
AllowedFrontendOrigins="https://linkpulse.app"

# OpenTelemetry (opcional)
OTEL_EXPORTER_OTLP_ENDPOINT="http://otel-collector:4317"
```

> **Dica de segurança:** nunca versione chaves reais nos arquivos `appsettings.*.json`. Use `dotnet user-secrets` em desenvolvimento e variáveis de ambiente (ou um cofre de segredos) nos demais ambientes.

---

## Autenticação (API Key)

Todas as rotas `/api/v1/*` requerem o header `X-Api-Key`. Rotas públicas (redirecionamento, health checks) não precisam de autenticação.

### Exemplo de requisição autenticada

```bash
curl -X POST http://localhost:5000/api/v1/links \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: minha-chave-dev" \
  -d '{ "originalUrl": "https://www.example.com" }'
```

### Respostas de autenticação

| Situação | Status | Mensagem |
|---|---|---|
| Header ausente | `401 Unauthorized` | "O header 'X-Api-Key' é obrigatório" |
| Chave inválida | `403 Forbidden` | "A API Key fornecida é inválida" |

### Rotação de chaves (zero downtime)

Configure duas chaves simultâneas em produção. Troque a chave nos clientes e depois remova a antiga:

```bash
ApiKey__ValidKeys__0="chave-ativa"
ApiKey__ValidKeys__1="chave-nova-em-rollout"
```

---

## Referência da API v1

Base URL: `http://localhost:5000/api/v1`  
Autenticação: `X-Api-Key: {sua-chave}` em todos os endpoints abaixo.

> A documentação interativa completa está disponível em `/swagger` nos ambientes Development e Staging.

---

### `POST /api/v1/links` — Criar link

Cria um novo link curto.

**Request body:**
```json
{
  "originalUrl": "https://www.example.com/pagina-muito-longa",
  "customSlug": "meu-link",        // opcional — gerado automaticamente se omitido
  "expiresAt": "2025-12-31T23:59:59Z"  // opcional
}
```

**Resposta `201 Created`:**
```json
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

**Erros:**

| Status | Quando |
|---|---|
| `400` | URL inválida, campo ausente ou slug com caracteres inválidos |
| `409` | Slug customizado já em uso |
| `429` | Rate limit excedido (10 req/min) |

---

### `GET /api/v1/links` — Listar links

Lista todos os links com paginação.

**Query params:**

| Parâmetro | Padrão | Máximo | Descrição |
|---|---|---|---|
| `page` | `1` | — | Página atual |
| `pageSize` | `10` | `50` | Itens por página |

**Resposta `200 OK`:**
```json
{
  "items": [
    {
      "id": "3fa85f64-...",
      "slug": "meu-link",
      "originalUrl": "https://www.example.com",
      "createdAt": "2025-01-15T10:30:00Z",
      "expiresAt": null,
      "isActive": true,
      "totalClicks": 142
    }
  ],
  "totalCount": 37,
  "page": 1,
  "pageSize": 10,
  "totalPages": 4
}
```

---

### `GET /api/v1/links/{slug}/stats` — Analíticas

Retorna métricas detalhadas do link.

**Resposta `200 OK`:**
```json
{
  "slug": "meu-link",
  "originalUrl": "https://www.example.com",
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

<div align="center">
  <img src="docs/screenshots/link-stats.png" alt="Tela de analíticas" width="700" />
  <p><em>Analíticas — cliques por dia, referrers e dispositivos</em></p>
</div>

---

### `PATCH /api/v1/links/{slug}/toggle` — Ativar / Desativar

Inverte o status `IsActive` do link. Invalida o cache Redis imediatamente.

**Sem body.** Retorna `200 OK` com o link atualizado.

---

### `PATCH /api/v1/links/{slug}/expiration` — Atualizar expiração

Atualiza (ou remove) a data de expiração e reativa o link.

**Request body:**
```json
{
  "expiresAt": "2026-06-30T23:59:59Z"  // null para remover a expiração
}
```

**Erros:**

| Status | Quando |
|---|---|
| `400` | Data no passado |
| `404` | Slug não encontrado |

---

### `DELETE /api/v1/links/{slug}` — Excluir link

Remove permanentemente o link e todo seu histórico de cliques.

**Resposta `204 No Content`.**

---

### `DELETE /api/v1/links/clear-all?confirm=true` — Limpar tudo

Remove todos os links e cliques. **Requer** o query param `?confirm=true`.

**Resposta `204 No Content`.**

---

### `GET /r/{slug}` — Redirecionamento (público)

Não requer API Key. Redireciona para a URL original com HTTP 302.

| Status | Quando |
|---|---|
| `302` | Link ativo e válido |
| `404` | Slug não encontrado, link inativo ou expirado |

---

## Rate Limiting

O rate limiting é implementado com a API nativa do ASP.NET Core (Fixed Window por IP):

| Política | Endpoints | Limite | Janela |
|---|---|---|---|
| `LinkCreationPolicy` | `POST /api/v1/links` | 10 req | 1 minuto |
| `ApiManagementPolicy` | Demais rotas `/api/v1/*` | 30 req | 1 minuto |

Ao exceder o limite, a API retorna `429 Too Many Requests` com um body `ProblemDetails`.

---

## Health Checks

Dois endpoints de saúde expostos sem autenticação:

| Endpoint | Tipo | Uso |
|---|---|---|
| `GET /health` | **Readiness** | Kubernetes `readinessProbe` — verifica se a aplicação está pronta para receber tráfego |
| `GET /alive` | **Liveness** | Kubernetes `livenessProbe` — verifica se o processo está vivo |

Ambos retornam `200 OK` quando saudáveis. O `/health` exclui traces do OpenTelemetry para não poluir os dashboards de observabilidade.

---

## Testes

O projeto conta com dois tipos de testes:

### Testes Unitários

Cobrem os serviços isolados sem dependências externas:

```bash
cd LinkPulse.Tests
dotnet test --filter "Category!=Integration"
```

| Suite | O que testa |
|---|---|
| `DeviceDetectorTests` | Classificação de dispositivos por User-Agent |
| `SlugGeneratorTests` | Unicidade, tamanho e charset do slug gerado |
| `UrlSecurityValidatorTests` | Bloqueio de IPs privados, localhost, URLs malformadas |

### Testes de Integração

Sobem a API completa em memória (sem Docker, sem banco real) e testam todos os endpoints:

```bash
cd LinkPulse.Tests
dotnet test --filter "Category=Integration"
```

A `LinkPulseWebFactory` substitui:
- SQLite → `InMemoryDatabase` isolado por teste
- Redis → removido (os endpoints fazem fallback gracioso)
- API Key → chave fixa `test-api-key-integration`

Cada teste roda com banco isolado — testes paralelos não compartilham estado.

---

## Estrutura do Projeto

```
LinkPulse/
├── LinkPulse.AppHost/          # Orquestrador .NET Aspire
│   └── AppHost.cs              # Declara Redis, servidor e frontend como recursos
│
├── LinkPulse.Server/           # ASP.NET Core 10 Minimal API
│   ├── Endpoints/
│   │   ├── LinkEndpoints.cs    # Rotas legadas /api/* (retrocompatibilidade)
│   │   └── LinkEndpointsV1.cs  # Rotas versionadas /api/v1/*
│   ├── Middleware/
│   │   └── ApiKeyMiddleware.cs # Autenticação via X-Api-Key
│   ├── OpenApi/
│   │   └── OpenApiExtensions.cs # Configuração Swagger/OpenAPI
│   ├── Services/
│   │   ├── ClickQueue.cs        # Channel<Click> + BackgroundService
│   │   ├── DeviceDetector.cs    # Classificação de dispositivos
│   │   ├── SlugGenerator.cs     # Geração de slugs Base62
│   │   └── UrlSecurityValidator.cs # Validação SSRF e normalização
│   ├── Data/
│   │   └── LinkPulseDbContext.cs
│   ├── Models/
│   │   ├── Link.cs
│   │   └── Click.cs
│   ├── Dtos/
│   │   └── LinkDtos.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   ├── appsettings.Staging.json
│   └── appsettings.Production.json
│
├── LinkPulse.Tests/            # xUnit
│   ├── DeviceDetectorTests.cs
│   ├── SlugGeneratorTests.cs
│   ├── UrlSecurityValidatorTests.cs
│   └── Integration/
│       ├── LinkPulseWebFactory.cs      # WebApplicationFactory configurada
│       └── LinkApiIntegrationTests.cs  # Testes E2E da API
│
├── frontend/                   # React 19 + Vite 8
│   └── src/
│       ├── lib/api.js          # fetchWithTimeout + tratamento de erros
│       └── pages/
│           ├── Home.jsx
│           ├── Dashboard.jsx
│           └── LinkStats.jsx
│
├── Extensions.cs               # Health checks, OpenTelemetry, Service Discovery
└── README.md
```

---

## Roadmap

| Feature | Status |
|---|---|
| Redirecionamento com cache Redis | ✅ Implementado |
| Fila assíncrona de cliques | ✅ Implementado |
| Rate Limiting nativo | ✅ Implementado |
| FluentValidation (Fail-Fast) | ✅ Implementado |
| Proteção SSRF | ✅ Implementado |
| Security Headers | ✅ Implementado |
| Health Checks + OpenTelemetry | ✅ Implementado |
| Retry + Circuit Breaker (Aspire) | ✅ Implementado |
| Graceful Shutdown | ✅ Implementado |
| Paginação | ✅ Implementado |
| Testes unitários | ✅ Implementado |
| **Versionamento de API (`/api/v1/`)** | ✅ Implementado |
| **Autenticação (API Key)** | ✅ Implementado |
| **Swagger / OpenAPI** | ✅ Implementado |
| **Testes de integração** | ✅ Implementado |
| **Ambientes isolados** | ✅ Implementado |
| Autenticação de usuário (JWT) | 🔲 Planejado |
| SDK cliente (NuGet package) | 🔲 Planejado |
| Testes de carga (k6) | 🔲 Planejado |
| PostgreSQL como alternativa ao SQLite | 🔲 Planejado |
| Deploy automatizado (CI/CD) | 🔲 Planejado |

---

## Licença

Distribuído sob a licença **MIT**. Veja [LICENSE](LICENSE) para detalhes.

---

<div align="center">
  Feito com ❤️ por <a href="https://github.com/Gabriel-Oliveira-Prado">Gabriel Oliveira</a>
</div>
