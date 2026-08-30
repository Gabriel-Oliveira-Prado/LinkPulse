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

Não é um tutorial nem um CRUD. A stack usa .NET Aspire para orquestração, Redis com TTL inteligente e uma caixa de saída durável: cada clique é persistido antes do redirecionamento e consolidado em lote, sem ser perdido em reinícios abruptos.

---

## Funcionalidades

- Encurtamento com **slug automático** (Base62, 7 chars, colisão-safe) ou **slug customizado**
- **Expiração opcional** por data/hora, com reativação posterior sem perder o histórico
- **Ativar / desativar** um link sem apagar seus cliques
- **Analytics por link**: períodos de 7, 30, 90 e 180 dias ou todo o histórico disponível, comparação, canais QR/link e dispositivos
- **Dashboard** com paginação e filtros server-side, pastas, etiquetas e exportação CSV
- **QR Code** gerado no navegador para cada link criado
- **Domínios personalizados** autorizados no servidor por allowlist, após DNS/TLS
- **Página 404 estilizada** para links inexistentes, inativos ou expirados — resposta HTML em vez de JSON bruto
- **Uso imediato sem cadastro**: uma sessão visitante é criada automaticamente; contas são opcionais para recuperar links em outros navegadores

---

## Stack

| Camada | Tecnologia |
|---|---|
| Orquestração | .NET Aspire 13.4 |
| Backend | ASP.NET Core 10 Minimal API |
| Banco de dados | PostgreSQL com migrations e RLS no AppHost; SQLite efêmero no modo standalone/testes |
| Cache | Redis via StackExchange.Redis (Aspire Service Discovery) |
| Validação | FluentValidation |
| E-mail transacional | Resend para redefinição de senha por link temporário |
| Segurança HTTP | NetEscapades.AspNetCore.SecurityHeaders + Rate Limiting nativo |
| Observabilidade | OpenTelemetry (traces, métricas, health checks) |
| Frontend | React 19 + Vite 8 |
| Gráficos | Recharts |
| QR Code | qrcode.react |
| Diálogos | SweetAlert2 |

---

## Pacotes NuGet

Pacotes referenciados diretamente pelos projetos .NET:

| Projeto | Pacote | Versão | Finalidade |
|---|---|---:|---|
| AppHost | `Aspire.AppHost.Sdk` | 13.4.6 | SDK de orquestração do Aspire |
| AppHost | `Aspire.Hosting.JavaScript` | 13.4.6 | Integração do frontend Vite |
| AppHost | `Aspire.Hosting.PostgreSQL` | 13.4.6 | PostgreSQL e pgAdmin |
| AppHost | `Aspire.Hosting.Redis` | 13.4.6 | Redis local e referências de serviço |
| Server | `Aspire.StackExchange.Redis` | 13.4.6 | Cliente Redis com Service Discovery |
| Server | `FluentValidation.DependencyInjectionExtensions` | 12.1.1 | Validação dos DTOs |
| Server | `Microsoft.EntityFrameworkCore.Design` | 10.0.11 | Ferramentas e migrations do EF Core |
| Server | `Microsoft.EntityFrameworkCore.Sqlite` | 10.0.11 | Banco SQLite no modo standalone |
| Server | `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | 10.0.11 | Health check do banco |
| Server | `Microsoft.Extensions.Http.Resilience` | 10.2.0 | Retry, timeout e circuit breaker HTTP |
| Server | `Microsoft.Extensions.ServiceDiscovery` | 10.2.0 | Descoberta de serviços no Aspire |
| Server | `Microsoft.OpenApi` | 1.6.22 | Modelo da documentação OpenAPI |
| Server | `NetEscapades.AspNetCore.SecurityHeaders` | 1.3.1 | Headers HTTP de segurança |
| Server | `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.3 | Provedor PostgreSQL do EF Core |
| Server | `OpenTelemetry.Exporter.OpenTelemetryProtocol` | 1.15.3 | Exportação OTLP |
| Server | `OpenTelemetry.Extensions.Hosting` | 1.15.3 | Hospedagem do OpenTelemetry |
| Server | `OpenTelemetry.Instrumentation.AspNetCore` | 1.15.2 | Telemetria das requisições ASP.NET Core |
| Server | `OpenTelemetry.Instrumentation.Http` | 1.15.1 | Telemetria das chamadas HTTP |
| Server | `OpenTelemetry.Instrumentation.Runtime` | 1.15.1 | Métricas do runtime .NET |
| Server | `Resend` | 0.11.0 | Envio dos links de redefinição de senha |
| Server | `Swashbuckle.AspNetCore` | 6.9.0 | Geração do documento OpenAPI |
| Tests | `Microsoft.AspNetCore.Mvc.Testing` | 10.0.11 | Testes de integração em memória |
| Tests | `Microsoft.NET.Test.Sdk` | 17.12.0 | Infraestrutura de execução dos testes |
| Tests | `xunit` | 2.9.2 | Framework de testes |
| Tests | `xunit.runner.visualstudio` | 3.0.0 | Descoberta e execução no Visual Studio |

As dependências transitivas ficam registradas em `obj/project.assets.json` após o restore e não precisam ser adicionadas manualmente.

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
    │  :5180          │  │ porta      │  │ interno │
    └─────────────────┘  └─────┬──────┘  └─────────┘
                               │
                 ┌─────────────┼──────────────┐
                 ▼             ▼              ▼
           ┌──────────┐  ┌────────┐  ┌──────────────┐
           │ Postgres │  │  OTEL  │  │  Background  │
           │ + RLS    │  │  Logs  │  │ Click Outbox │
           └──────────┘  └────────┘  └──────────────┘
```

O Aspire AppHost declara PostgreSQL com volume persistente, Redis e o servidor como recursos nomeados. As portas do banco, cache e API não são publicadas externamente; somente o frontend local fica em `localhost:5180`.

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
      │  Grava no Redis  │               │ CliquesPendentes   │
      │  TTL inteligente │               │  banco (durável)    │
      └──────────────────┘               └──────────┬──────────┘
                                                    │ background
      ┌──────────────────┐               ┌──────────▼──────────┐
      │   302 Redirect   │               │   ClickProcessor    │
      │                  │               │ consolida em lotes  │
      └──────────────────┘               └─────────────────────┘
```

O evento entra em `CliquesPendentes` antes do HTTP 302. O processador move lotes de até 100 registros para `Cliques` em uma transação; ao reiniciar, retoma automaticamente os eventos pendentes.

---

## O que já está implementado

| Categoria | Feature | Detalhe |
|---|---|---|
| **Core** | Encurtamento | Slug automático Base62 (7 chars) ou customizado |
| **Core** | Redirecionamento | HTTP 302, < 5 ms com cache quente |
| **Core** | Expiração | Data/hora por link, invalida automaticamente |
| **Core** | Ativar / Desativar | Pausa links sem apagar histórico |
| **Core** | Analytics | 7/30/90/180 dias ou histórico disponível, comparação, canais QR/link, referrers e dispositivos |
| **Core** | Dashboard | Paginação, busca server-side, pastas, etiquetas, CSV e ações rápidas |
| **Core** | Compartilhamento | QR Code e domínio personalizado autorizado por allowlist |
| **Performance** | Cache Redis | Cache-aside com TTL que respeita a expiração do link |
| **Performance** | Fila durável | Outbox `CliquesPendentes` + sinal em memória + consolidação transacional em lotes |
| **Performance** | Paginação | `ResultadoPaginado<T>` em todos os endpoints de listagem |
| **Robustez** | Rate Limiting | ASP.NET Core nativo: 10 req/min (criação), 30 req/min (gerenciamento) por IP |
| **Robustez** | Retry + Circuit Breaker | `AddStandardResilienceHandler` do Aspire em todos os `HttpClient` |
| **Robustez** | Recuperação de fila | Retoma cliques pendentes após falha ou reinício abrupto |
| **Robustez** | Backup SQLite | Cópia consistente automática, intervalo e retenção configuráveis |
| **Robustez** | Health Checks | `/health` verifica banco e Redis; `/alive` verifica o processo |
| **Segurança** | Validação de destino | Aceita apenas HTTP/HTTPS e bloqueia localhost e redes privadas conhecidas |
| **Segurança** | Visitante + conta opcional | Cookie HttpOnly, recuperação por e-mail ou código, rotação de sessões, lockout, senhas protegidas e CSRF |
| **Segurança** | PostgreSQL RLS | Policies por proprietário em `LinksEncurtados`, `Cliques` e `CliquesPendentes` no modo AppHost |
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
| Login externo | Contas locais e recuperação por e-mail ou código já funcionam; OIDC/OAuth pode ser adicionado para uma implantação pública |
| Verificação automática de domínio | A allowlist atual exige que o operador valide DNS e TLS antes de autorizar o host |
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

O Aspire abre o dashboard de observabilidade e sobe PostgreSQL, Redis, backend e frontend. O banco usa volume persistente; a API e as dependências permanecem internas:

| Serviço | URL padrão |
|---|---|
| Frontend React | http://localhost:5180 |
| Aspire Dashboard | http://localhost:18888 |

A API não publica uma porta fixa própria no AppHost. O frontend acessa o servidor pela rede interna do Aspire e encaminha `/api` e `/r`.

O frontend também pode ser rodado separadamente com `npm run dev` dentro de `frontend/` — nesse caso o `LinkPulse.Server` precisa estar rodando à parte para o proxy do Vite funcionar.

No AppHost, `LinkPulse.Migrator` aplica as migrations PostgreSQL com a conexão administrativa, provisiona a role limitada `linkpulse_app` e encerra. Somente depois o servidor inicia com a conexão limitada. Ao iniciar apenas `LinkPulse.Server`, o modo padrão usa SQLite e cria diretamente o schema atual com `EnsureCreated`; as migrations versionadas são exclusivas do PostgreSQL.

As tabelas de domínio usam nomes em português: `Usuarios`, `LinksEncurtados`, `Cliques` e `CliquesPendentes`. Todas possuem um `Id` GUID como chave primária. Links de contas usam `IdUsuario` como chave estrangeira para `Usuarios`; em links de visitantes, esse campo permanece nulo e a propriedade continua protegida pelo identificador de sessão.

---

## Configuração

| Chave | Onde | Descrição |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `appsettings.json` / env var | Caminho do arquivo SQLite |
| `ConnectionStrings:linkpulse` | Aspire / cofre | Conexão administrativa usada somente pelo `LinkPulse.Migrator` |
| `ConnectionStrings:linkpulse-runtime` | Aspire / cofre | Conexão limitada usada pelo servidor com a role `linkpulse_app` |
| `Database:AppRolePassword` | segredo do migrador | Senha da role limitada; o AppHost gera e persiste uma automaticamente no Secret Manager |
| `Database:Provider` | env var | `PostgreSQL` no AppHost ou `Sqlite` no modo standalone |
| `AllowedFrontendOrigins` | `appsettings.json` | Origens permitidas no CORS (sem `*` em produção) |
| `DataProtection:KeysPath` | env var | Diretório persistente obrigatório em Staging/Production |
| `CustomDomains:Allowed` | env var / config | Lista exata de hosts já configurados com DNS e TLS |
| `Backup:*` | `appsettings.Development.json` | Ativação, diretório, intervalo e retenção dos backups SQLite |
| `Privacidade:NomeControlador` | config / env var | Nome público do responsável pela implantação |
| `Privacidade:UrlContato` | config / env var | Canal público para solicitações de privacidade e relatos de abuso |
| `Privacidade:VersaoPolitica` | config / env var | Data da versão vigente da política (`AAAA-MM-DD`) |
| `Privacidade:AnalyticsAtivo` | config / env var | Permite desativar totalmente a coleta de analytics |
| `Privacidade:DiasRetencaoAnalytics` | config / env var | Retenção automática dos eventos de visitantes (padrão: 180 dias); contas não expiram automaticamente |
| `Privacidade:RespeitarSinaisPrivacidade` | config / env var | Respeita `Sec-GPC: 1` e `DNT: 1` (padrão: ligado) |
| `Email:ApiToken` | segredo / env var | Chave privada da API do Resend |
| `Email:From` | config / segredo | Remetente de um domínio verificado, como `LinkPulse <nao-responda@seudominio.com>` |
| `Email:PublicBaseUrl` | config / env var | URL pública usada no link de redefinição, sem barra final |
| `Email:PasswordResetMinutes` | config / env var | Validade do link de redefinição, limitada entre 10 e 120 minutos |

Não há API Key, cadastro ou login obrigatórios. O servidor emite uma sessão visitante automaticamente. Quem quiser sincronizar e recuperar seus links em outro navegador pode criar uma conta opcional com e-mail e senha.

### Segredos

Arquivos `.env` e variantes locais, certificados, chaves privadas e diretórios de segredos são ignorados pelo Git. Não coloque segredos em variáveis `VITE_*`: elas fazem parte do bundle entregue ao navegador.

No desenvolvimento, use o Secret Manager do .NET, sem gravar valores no repositório:

```bash
dotnet user-secrets --project LinkPulse.Server set "ConnectionStrings:DefaultConnection" "<conexao-local>"
dotnet user-secrets --project LinkPulse.AppHost set "Parameters:postgres-password" "<senha-local>"
dotnet user-secrets --project LinkPulse.AppHost set "Parameters:resend-api-token" "<token-resend>"
dotnet user-secrets --project LinkPulse.Server set "Email:From" "LinkPulse <nao-responda@seudominio.com>"
dotnet user-secrets --project LinkPulse.Server set "Email:PublicBaseUrl" "https://seudominio.com"
```

Em produção, injete os mesmos valores por variáveis de ambiente ou por um cofre de segredos. O CI executa `scripts/scan-secrets.ps1` e falha quando encontra credenciais de alta confiança em arquivos versionados.

### Privacidade e LGPD

O analytics persiste apenas o horário, a origem do referenciador, a categoria do dispositivo e o canal controlado (`qr` ou `direct`). Endereço IP, User-Agent completo, caminho, query string e fragmento do referenciador não são armazenados; o schema nem possui coluna para User-Agent bruto. Sinais `Sec-GPC: 1` e `DNT: 1` impedem o registro do evento. Para visitantes, os cliques expiram automaticamente conforme a retenção configurada; em contas, o histórico não expira automaticamente enquanto o link e a conta existirem.

O QR Code não ocupa espaço no banco: ele é regenerado no frontend a partir do link salvo e pode ser reaberto ou baixado pelo dashboard e pela tela de análises. A URL codificada recebe `source=qr`, permitindo separar acessos de QR e link comum; eventos anteriores a essa funcionalidade são classificados como `direct`.

O uso sem conta continua disponível. O titular pode exportar links em CSV, excluir links/analytics ou apagar permanentemente a conta. `GET /api/v1/privacidade` expõe as configurações técnicas vigentes. Essas medidas apoiam os princípios de necessidade, transparência e segurança, mas a adequação jurídica também depende da finalidade, base legal, avisos e operação de cada implantação.

O frontend publica documentos próprios em `/legal/privacidade`, `/legal/termos` e `/legal/cookies`. Antes de uma implantação pública, revise o nome do controlador, substitua o contato padrão por um canal privado e acessível ao titular e identifique os provedores reais de hospedagem e eventuais transferências internacionais. Os textos fornecidos são um ponto de partida técnico e não substituem revisão jurídica adequada ao uso concreto.

---

## Referência da API

Base URL pelo frontend do Aspire: `http://localhost:5180/api/v1`

### Tabela de endpoints

| Método | Rota | Descrição | Rate limit |
|---|---|---|---|
| `GET` | `/api/v1/auth/csrf` | Emite token CSRF para o navegador | — |
| `POST` | `/api/v1/auth/session` | Cria a sessão anônima automaticamente | 10 req/min por IP em produção |
| `GET` | `/api/v1/auth/session` | Valida a sessão atual | — |
| `GET` | `/api/v1/privacidade` | Informa coleta, minimização, retenção e controles de privacidade | — |
| `POST` | `/api/v1/auth/register` | Transforma a sessão visitante em conta e preserva seus links | 5 req/min por IP |
| `POST` | `/api/v1/auth/login` | Entra na conta e incorpora links criados como visitante | 5 req/min por IP |
| `POST` | `/api/v1/auth/forgot-password` | Envia link temporário sem revelar se o e-mail existe | 5 req/min por IP |
| `POST` | `/api/v1/auth/reset-password` | Redefine a senha com token temporário de uso único | 5 req/min por IP |
| `POST` | `/api/v1/auth/recover` | Redefine a senha com código de recuperação e emite outro código | 5 req/min por IP |
| `POST` | `/api/v1/auth/change-password` | Altera senha e revoga os outros cookies | 5 req/min por IP |
| `POST` | `/api/v1/auth/revoke-sessions` | Revoga todas as sessões e volta ao modo visitante | 5 req/min por IP |
| `DELETE` | `/api/v1/auth/account` | Exclui conta, links e analytics com senha + confirmação | 5 req/min por IP |
| `POST` | `/api/v1/auth/logout` | Sai da conta e cria uma nova sessão visitante | — |
| `POST` | `/api/v1/links` | Cria um link curto | 10 req/min por IP |
| `GET` | `/api/v1/links` | Lista e filtra (`search`, `status`, `folder`, `tag`) | 30 req/min por IP |
| `GET` | `/api/v1/links/export.csv` | Exporta os links e analytics em CSV | 30 req/min por IP |
| `GET` | `/api/v1/links/{slug}/stats` | Analytics (`days=7`, `30` ou `90`) | 30 req/min por IP |
| `PATCH` | `/api/v1/links/{slug}/toggle` | Ativa ou desativa o link | 30 req/min por IP |
| `PATCH` | `/api/v1/links/{slug}/expiration` | Atualiza ou remove a data de expiração | 30 req/min por IP |
| `PATCH` | `/api/v1/links/{slug}/metadata` | Atualiza pasta, etiquetas e domínio autorizado | 30 req/min por IP |
| `DELETE` | `/api/v1/links/{slug}` | Exclui o link e seu histórico permanentemente | 30 req/min por IP |
| `DELETE` | `/api/v1/links/clear-all?confirm=true` | Remove todos os links ⚠️ | 30 req/min por IP |
| `GET` | `/r/{slug}` | Redireciona para a URL original | — |
| `GET` | `https://domínio/{slug}` | Redireciona pelo domínio personalizado autorizado | — |
| `GET` | `/health` | Readiness check | — |
| `GET` | `/alive` | Liveness check | — |

---

### `POST /api/v1/links`

**Requisição**

```json
{
  "originalUrl": "https://www.example.com/pagina-muito-longa",
  "customSlug": "meu-link",
  "expiresAt": "2027-12-31T23:59:59Z",
  "folder": "Campanhas",
  "tags": ["social", "lançamento"],
  "customDomain": "go.exemplo.com"
}
```

`customSlug`, `expiresAt`, `folder`, `tags` e `customDomain` são opcionais. São aceitas até oito tags, e o domínio personalizado precisa estar autorizado no servidor.

**Resposta `201 Created`**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "slug": "meu-link",
  "originalUrl": "https://www.example.com/pagina-muito-longa",
  "createdAt": "2025-01-15T10:30:00Z",
  "expiresAt": "2027-12-31T23:59:59Z",
  "isActive": true,
  "totalClicks": 0,
  "folder": "Campanhas",
  "tags": ["social", "lançamento"],
  "customDomain": "go.exemplo.com"
}
```

| Status | Quando |
|---|---|
| `400` | URL inválida, esquema não-HTTP/HTTPS, campo ausente |
| `409` | Slug customizado já em uso |
| `429` | Rate limit excedido |

---

### `GET /api/v1/links`

```http
GET /api/v1/links?page=1&pageSize=10&search=promo&status=active&folder=Campanhas&tag=social
```

**Resposta `200 OK`**

```json
{
  "items": [],
  "totalCount": 37,
  "page": 1,
  "pageSize": 10,
  "totalPages": 4
}
```

`pageSize` máximo: `50`.

---

### `GET /api/v1/links/{slug}/stats`

**Resposta `200 OK`**

```json
{
  "slug": "meu-link",
  "originalUrl": "https://www.example.com/pagina-muito-longa",
  "createdAt": "2025-01-15T10:30:00Z",
  "expiresAt": null,
  "isActive": true,
  "totalClicks": 142,
  "periodDays": 30,
  "periodClicks": 64,
  "previousPeriodClicks": 51,
  "changePercentage": 25.5,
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
- **Sessão protegida**: cookie `HttpOnly`, `SameSite=Strict`, `Secure` fora de Development, stamp revogável e chaves Data Protection persistentes
- **Isolamento de propriedade**: todas as consultas e alterações filtram o `IdProprietario` extraído da sessão protegida
- **Senhas protegidas**: contas usam o `PasswordHasher` versionado do ASP.NET Core; a senha nunca é salva em texto puro
- **Defesa contra força bruta**: cinco falhas bloqueiam temporariamente a conta; e-mail inexistente também passa por verificação criptográfica de tempo
- **Recuperação por e-mail**: o Resend entrega um link protegido, com validade curta e invalidado após a primeira utilização
- **Recuperação alternativa**: um código é exibido somente no cadastro e rotacionado após qualquer redefinição de senha
- **CSRF**: a criação da sessão e todas as operações de escrita exigem token separado no header `X-CSRF-TOKEN`
- **Sem Web Storage**: sessão e tokens não são gravados em `localStorage` nem `sessionStorage`
- **Validação de URL**: destinos fora de HTTP/HTTPS, localhost, loopback e redes privadas conhecidas são rejeitados
- **Rate limiting** nativo do ASP.NET Core (Fixed Window por IP) em todos os endpoints de gerenciamento
- **CORS restrito** à origem configurada em `AllowedFrontendOrigins` — sem `*` em produção
- **Security headers** via NetEscapades: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`
- **Validação de entrada** centralizada via FluentValidation em todos os DTOs — rejeita a requisição antes de qualquer operação no banco
- A antiga chave de desenvolvimento presente no histórico Git não é usada pelo sistema e não deve ser reutilizada

No modo visitante, apagar os cookies perde o vínculo administrativo com os links daquela sessão. Criar uma conta antes disso permite recuperá-los posteriormente com e-mail e senha. Os redirecionamentos públicos continuam funcionando nos dois modos.

### Sobre RLS

O AppHost usa PostgreSQL e habilita/força policies RLS em `LinksEncurtados`, `Cliques` e `CliquesPendentes`. O servidor conecta com `linkpulse_app`, uma role sem `SUPERUSER` e sem `BYPASSRLS`; a conexão administrativa permanece isolada no migrador. Um interceptor sempre define um escopo obrigatório: `proprietario` para a API autenticada, `publico` para redirecionamentos e `interno` para workers. Escopo ausente ou inválido não recebe acesso às tabelas protegidas. No modo SQLite standalone, o isolamento permanece aplicado nas consultas do backend.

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
| `FilaCliquesTests` | Coalescência do sinal da caixa de saída durável |
| `AuthEmailServiceTests` | Conteúdo e segurança do link de redefinição enviado pelo Resend |
| `PrivacidadeAnalyticsTests` | Minimização do referenciador e respeito aos sinais GPC/DNT |
| `DatabaseSchemaTests` | Script PostgreSQL, tipos nativos, ausência de User-Agent bruto e ativação do RLS |
| `PostgresRlsScopeTests` | Seleção fail-closed dos escopos de proprietário, público, interno e sem acesso |
| `LinkApiIntegrationTests` | Conta opcional, isolamento, CSRF, bloqueio, recuperação por e-mail, RLS lógico, outbox, CRUD, CSV, domínios e health checks |
| `ApiFuzzingTests` | JSON aleatório, Unicode, tipos de conteúdo, caminhos sensíveis e valores extremos |

---

## Estrutura do projeto

```
LinkPulse/
├── LinkPulse.AppHost/
│   └── AppHost.cs                   # Declara Redis, servidor e frontend como recursos nomeados
│
├── LinkPulse.Migrator/
│   └── Program.cs                   # Aplica migrations e provisiona a role limitada do PostgreSQL
│
├── LinkPulse.Server/
│   ├── Endpoints/
│   │   ├── LinkEndpoints.cs         # Redirecionamento público /r/{slug}
│   │   ├── AuthEndpoints.cs         # Visitante automático, conta opcional e token CSRF
│   │   ├── LinkEndpointsV1.cs       # API de gerenciamento /api/v1
│   │   ├── PrivacidadeEndpoints.cs  # Informações técnicas de privacidade em português
│   │   └── ErrorPages.cs            # Página 404 HTML para links inexistentes/inativos/expirados
│   ├── Services/
│   │   ├── FilaCliques.cs           # Outbox durável + sinal + consolidação em lotes
│   │   ├── SqliteBackupService.cs   # Backup consistente e retenção configurável
│   │   ├── LinkCache.cs             # Cache-aside e invalidação por namespace
│   │   ├── DeviceDetector.cs        # Classifica dispositivos por User-Agent
│   │   ├── SlugGenerator.cs         # Base62, 7 chars, colisão-safe
│   │   └── UrlSecurityValidator.cs  # Anti-SSRF: valida e normaliza URLs
│   ├── Data/
│   │   └── LinkPulseDbContext.cs    # EF Core com PostgreSQL no AppHost e SQLite standalone/testes
│   ├── Models/                      # Usuario, LinkEncurtado, Clique e CliquePendente
│   ├── Security/                    # Cookies, CSRF, stamp de sessão e PostgreSQL RLS
│   ├── Dtos/                        # DTOs de links e autenticação com nomes de domínio em português
│   ├── Extensions.cs                # Health checks, OpenTelemetry, Retry, Service Discovery
│   ├── Program.cs                   # Pipeline completo
│   └── appsettings.json
│
├── LinkPulse.Tests/
│   ├── DeviceDetectorTests.cs
│   ├── FilaCliquesTests.cs
│   ├── PrivacidadeAnalyticsTests.cs
│   ├── AuthEmailServiceTests.cs
│   ├── Integration/                 # API, banco, e-mail e fuzzing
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
            └── LinkStats.jsx        # Períodos e histórico disponível, QR/link, referrers e dispositivos
```

---

## Licença

MIT — veja [LICENSE](LICENSE.txt) para detalhes.

---

<div align="center">
  Feito por <a href="https://github.com/Gabriel-Oliveira-Prado">Gabriel-Oliveira-Prado</a>
</div>
