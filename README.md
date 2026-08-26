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
- **Uso imediato sem cadastro**: uma sessão visitante é criada automaticamente; contas são opcionais para recuperar links em outros navegadores

---

## Stack

| Camada | Tecnologia |
|---|---|
| Orquestração | .NET Aspire 13.4 |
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

O usuário recebe o redirect antes do clique ser salvo no banco. A fila é limitada a 10 mil itens para proteger a memória, persiste cliques em lotes de até 100 e é drenada durante um shutdown normal. Em encerramentos abruptos, os itens ainda em memória podem ser perdidos.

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
| **Performance** | Fila assíncrona | `Channel<Click>` limitado + persistência em lotes desacopla redirect do banco |
| **Performance** | Paginação | `PagedResult<T>` em todos os endpoints de listagem |
| **Robustez** | Rate Limiting | ASP.NET Core nativo: 10 req/min (criação), 30 req/min (gerenciamento) por IP |
| **Robustez** | Retry + Circuit Breaker | `AddStandardResilienceHandler` do Aspire em todos os `HttpClient` |
| **Robustez** | Graceful Shutdown | Completa e drena a fila durante o encerramento normal |
| **Robustez** | Health Checks | `/health` verifica banco e Redis; `/alive` verifica o processo |
| **Segurança** | Validação de destino | Aceita apenas HTTP/HTTPS e bloqueia localhost e redes privadas conhecidas |
| **Segurança** | Visitante + conta opcional | Cookie HttpOnly, isolamento por proprietário, senhas protegidas e proteção CSRF |
| **Segurança** | Security Headers | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` via NetEscapades |
| **Segurança** | CORS | Restrito à origem do frontend configurada em `AllowedFrontendOrigins` |
| **Qualidade** | FluentValidation | Validação Fail-Fast em todos os DTOs antes de tocar no banco |
| **Qualidade** | ProblemDetails | Erros padronizados RFC 7807 em todas as respostas de erro |
| **Qualidade** | Testes unitários | xUnit: `DeviceDetectorTests`, `SlugGeneratorTests`, `UrlSecurityValidatorTests` |
| **Qualidade** | CI | GitHub Actions executa build, testes, lint e auditoria de dependências |
| **Dev** | .NET Aspire | Orquestração local com Service Discovery e dashboard de observabilidade |

---

## Próximos passos

| Feature | Observação |
|---|---|
| Login externo e recuperação | Contas locais opcionais já funcionam; OIDC/OAuth e recuperação de senha são os próximos passos para uma implantação pública |
| PostgreSQL + RLS | O servidor já isola por `OwnerId`; PostgreSQL é o próximo passo para reforçar isso com políticas nativas por linha |
| Fila durável | A fila em memória prioriza baixa latência, mas não garante cliques durante falhas abruptas |
| Testes com Redis real | A suíte de integração usa fallback sem Redis; falta validar cache e failover em container |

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
| Frontend React | http://localhost:5180 |
| Aspire Dashboard | http://localhost:18888 |

A API não publica uma porta fixa própria no AppHost. O frontend acessa o servidor pela rede interna do Aspire e encaminha `/api` e `/r`.

O frontend também pode ser rodado separadamente com `npm run dev` dentro de `frontend/` — nesse caso o `LinkPulse.Server` precisa estar rodando à parte para o proxy do Vite funcionar.

O EF Core aplica as migrations automaticamente na inicialização. O arquivo `linkpulse.db` é criado na primeira execução — nenhum comando manual necessário.

---

## Configuração

| Chave | Onde | Descrição |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `appsettings.json` / env var | Caminho do arquivo SQLite |
| `AllowedFrontendOrigins` | `appsettings.json` | Origens permitidas no CORS (sem `*` em produção) |

Não há API Key, usuário ou senha obrigatórios. O servidor emite uma sessão visitante automaticamente. Quem quiser sincronizar e recuperar seus links em outro navegador pode criar uma conta opcional.

---

## Referência da API

Base URL pelo frontend do Aspire: `http://localhost:5180/api/v1`

### Tabela de endpoints

| Método | Rota | Descrição | Rate limit |
|---|---|---|---|
| `GET` | `/api/v1/auth/csrf` | Emite token CSRF para o navegador | — |
| `POST` | `/api/v1/auth/session` | Cria a sessão anônima automaticamente | 10 req/min por IP em produção |
| `GET` | `/api/v1/auth/session` | Valida a sessão atual | — |
| `POST` | `/api/v1/auth/register` | Transforma a sessão visitante em conta e preserva seus links | 5 req/min por IP |
| `POST` | `/api/v1/auth/login` | Entra na conta e incorpora links criados como visitante | 5 req/min por IP |
| `POST` | `/api/v1/auth/logout` | Sai da conta e cria uma nova sessão visitante | — |
| `POST` | `/api/v1/links` | Cria um link curto | 10 req/min por IP |
| `GET` | `/api/v1/links` | Lista links paginados (`?page=&pageSize=`) | 30 req/min por IP |
| `GET` | `/api/v1/links/{slug}/stats` | Analytics do link | 30 req/min por IP |
| `PATCH` | `/api/v1/links/{slug}/toggle` | Ativa ou desativa o link | 30 req/min por IP |
| `PATCH` | `/api/v1/links/{slug}/expiration` | Atualiza ou remove a data de expiração | 30 req/min por IP |
| `DELETE` | `/api/v1/links/{slug}` | Exclui o link e seu histórico permanentemente | 30 req/min por IP |
| `DELETE` | `/api/v1/links/clear-all?confirm=true` | Remove todos os links ⚠️ | 30 req/min por IP |
| `GET` | `/r/{slug}` | Redireciona para a URL original | — |
| `GET` | `/health` | Readiness check | — |
| `GET` | `/alive` | Liveness check | — |

---

### `POST /api/v1/links`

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

### `GET /api/v1/links`

```
GET /api/v1/links?page=1&pageSize=10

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

### `GET /api/v1/links/{slug}/stats`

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

### `PATCH /api/v1/links/{slug}/toggle`

Sem body. Inverte `isActive` e invalida o cache Redis imediatamente. Retorna `200 OK` com o link atualizado.

---

### `PATCH /api/v1/links/{slug}/expiration`

```json
{ "expiresAt": "2026-06-30T23:59:59Z" }
```

`null` remove a expiração. Data no passado → `400`. Slug inexistente → `404`.

---

### `DELETE /api/v1/links/{slug}`

Remove permanentemente o link e todo seu histórico de cliques. Retorna `204 No Content`.

---

### `DELETE /api/v1/links/clear-all?confirm=true`

Remove todos os links e cliques pertencentes à sessão atual. Requer `?confirm=true` na query string. Retorna `204 No Content`.

> ⚠️ Operação autenticada, destrutiva e irreversível. O parâmetro de confirmação continua obrigatório.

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

O `/health` retorna sucesso somente quando as dependências registradas estão prontas; `/alive` verifica apenas o processo. Ambos são excluídos dos traces do OpenTelemetry.

---

## Segurança

- **Autorização no servidor**: todas as rotas `/api/v1/links*` exigem a policy `LinkOwner`; alterar estado do React não concede acesso
- **Conta opcional**: o servidor cria um visitante de 256 bits automaticamente; cadastro e login só aparecem como opção
- **Sessão protegida**: cookie persistente `HttpOnly`, `SameSite=Strict`, renovação deslizante e `Secure` fora de Development
- **Isolamento de propriedade**: todas as consultas e alterações filtram o `OwnerId` extraído da sessão protegida
- **Senhas protegidas**: contas usam o `PasswordHasher` versionado do ASP.NET Core; a senha nunca é salva em texto puro
- **CSRF**: a criação da sessão e todas as operações de escrita exigem token separado no header `X-CSRF-TOKEN`
- **Sem Web Storage**: sessão e tokens não são gravados em `localStorage` nem `sessionStorage`
- **Validação de URL**: destinos fora de HTTP/HTTPS, localhost, loopback e redes privadas conhecidas são rejeitados
- **Rate limiting** nativo do ASP.NET Core (Fixed Window por IP) em todos os endpoints de gerenciamento
- **CORS restrito** à origem configurada em `AllowedFrontendOrigins` — sem `*` em produção
- **Security headers** via NetEscapades: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`
- **Validação de entrada** centralizada via FluentValidation em todos os DTOs — rejeita a requisição antes de qualquer operação no banco
- A antiga chave de desenvolvimento presente no histórico Git não é usada pelo sistema e não deve ser reutilizada

No modo visitante, apagar os cookies perde o vínculo administrativo com os links daquela sessão. Criar uma conta antes disso permite recuperá-los posteriormente com usuário e senha. Os redirecionamentos públicos continuam funcionando nos dois modos.

### Sobre RLS

O banco atual é SQLite e não oferece políticas nativas de Row-Level Security. O LinkPulse aplica o isolamento no servidor: o `OwnerId` vem do cookie protegido e participa de todas as consultas de gerenciamento. Para defesa em profundidade em uma implantação multiusuário, o caminho recomendado é PostgreSQL com policies RLS no próprio banco. Um filtro apenas no React não oferece essa proteção.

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
| `UrlSecurityValidatorTests` | Bloqueio de IPs privados, localhost, IPv6 e URLs malformadas |
| `ClickQueueTests` | Limite e backpressure da fila de analytics |
| `LinkApiIntegrationTests` | API v1, sessão, redirects, CRUD, paginação e health checks |

---

## Estrutura do projeto

```
LinkPulse/
├── LinkPulse.AppHost/
│   └── AppHost.cs                   # Declara Redis, servidor e frontend como recursos nomeados
│
├── LinkPulse.Server/
│   ├── Endpoints/
│   │   ├── LinkEndpoints.cs         # Redirecionamento público /r/{slug}
│   │   ├── AuthEndpoints.cs         # Visitante automático, conta opcional e token CSRF
│   │   ├── LinkEndpointsV1.cs       # API de gerenciamento /api/v1
│   │   └── ErrorPages.cs            # Página 404 HTML para links inexistentes/inativos/expirados
│   ├── Services/
│   │   ├── ClickQueue.cs            # Channel limitado + persistência em lotes
│   │   ├── LinkCache.cs             # Cache-aside e invalidação por namespace
│   │   ├── DeviceDetector.cs        # Classifica dispositivos por User-Agent
│   │   ├── SlugGenerator.cs         # Base62, 7 chars, colisão-safe
│   │   └── UrlSecurityValidator.cs  # Anti-SSRF: valida e normaliza URLs
│   ├── Data/
│   │   └── LinkPulseDbContext.cs    # EF Core + SQLite, migrations automáticas no startup
│   ├── Models/                      # Link.cs, Click.cs
│   ├── Security/                    # Cookie anônimo, policy LinkOwner e filtro CSRF
│   ├── Dtos/                        # LinkDtos.cs com DTOs e validators FluentValidation
│   ├── Extensions.cs                # Health checks, OpenTelemetry, Retry, Service Discovery
│   ├── Program.cs                   # Pipeline completo
│   └── appsettings.json
│
├── LinkPulse.Tests/
│   ├── DeviceDetectorTests.cs
│   ├── ClickQueueTests.cs
│   ├── Integration/
│   ├── SlugGeneratorTests.cs
│   └── UrlSecurityValidatorTests.cs
│
└── frontend/
    └── src/
        ├── components/              # UI compartilhada, logo, loader e diálogo opcional de conta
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
