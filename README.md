<div align="center">

# LinkPulse

**Encurtador de links com analytics em tempo real**

[![.NET 10](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React 19](https://img.shields.io/badge/React_19-20232A?style=for-the-badge&logo=react&logoColor=61DAFB)](https://react.dev/)
[![Redis](https://img.shields.io/badge/Redis-DC382D?style=for-the-badge&logo=redis&logoColor=white)](https://redis.io/)
[![.NET Aspire](https://img.shields.io/badge/.NET_Aspire-7B2FBE?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspire)
[![CI](https://github.com/Gabriel-Oliveira-Prado/LinkPulse/actions/workflows/ci.yml/badge.svg)](https://github.com/Gabriel-Oliveira-Prado/LinkPulse/actions/workflows/ci.yml)
[![xUnit](https://img.shields.io/badge/Testes-xUnit-F5A623?style=for-the-badge)](LinkPulse.Tests/)
[![MIT](https://img.shields.io/badge/Licença-MIT-22C55E?style=for-the-badge)](LICENSE.txt)

</div>

---

## O que é

LinkPulse é um encurtador de links com um objetivo direto: gerar links curtos e entender o que acontece com eles depois — quantos cliques, quando, de onde e em que dispositivo. Cada número exibido vem de um clique registrado pelo servidor.

O projeto explora uma arquitetura completa de portfólio: .NET Aspire para orquestração, PostgreSQL com RLS, Redis com TTL inteligente e uma caixa de saída durável. Depois de salvo em `CliquesPendentes`, o evento pode ser consolidado em lote sem ser perdido em reinícios abruptos. Se essa gravação falhar, o redirecionamento continua e o servidor registra a falha no log.

---

## Funcionalidades

- Encurtamento com **slug automático** (Base62, 7 chars, colisão-safe) ou **slug customizado**
- **Expiração opcional** por data/hora, com reativação posterior sem perder o histórico
- **Ativar / desativar** um link sem apagar seus cliques
- **Analytics por link para visitantes e contas**: períodos de 7, 30, 90 e 180 dias ou todo o histórico disponível, comparação, canais QR/link e dispositivos
- **Dashboard** com paginação e filtros server-side, pastas, etiquetas e exportação CSV
- **QR Code** gerado no navegador para cada link criado
- **Domínios personalizados** sem lista fixa por cliente, após o proprietário configurar DNS e HTTPS
- **Página 404 estilizada** para links inexistentes, inativos ou expirados — resposta HTML em vez de JSON bruto
- **Uso imediato sem cadastro**: visitantes podem manter até três links por sessão, gerenciá-los e consultar suas análises por até 180 dias; a conta amplia a capacidade, preserva o histórico e permite acesso em outros navegadores

---

## Stack

| Camada | Tecnologia |
|---|---|
| Orquestração | .NET Aspire 13.4 |
| Backend | ASP.NET Core 10 com controllers e endpoints de autenticação |
| Banco de dados | PostgreSQL com migrations, role limitada e RLS |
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
| AppHost | `Aspire.Hosting.Redis` | 13.4.6 | Redis local, Redis Insight e referências de serviço |
| Server | `Aspire.StackExchange.Redis` | 13.4.6 | Cliente Redis com Service Discovery |
| Server | `Dapper` | 2.1.79 | Execução parametrizada das procedures PostgreSQL nos repositórios |
| Server | `FluentValidation.DependencyInjectionExtensions` | 12.1.1 | Validação dos DTOs |
| Server | `Microsoft.EntityFrameworkCore.Design` | 10.0.11 | Ferramentas e migrations do EF Core |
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
| Tests | `Testcontainers.PostgreSql` | 4.14.0 | PostgreSQL isolado para integração, migrations e RLS |
| Tests | `xunit` | 2.9.2 | Framework de testes |
| Tests | `xunit.runner.visualstudio` | 3.0.0 | Descoberta e execução no Visual Studio |

As dependências transitivas ficam registradas em `obj/project.assets.json` após o restore e não precisam ser adicionadas manualmente.

---

## Arquitetura

```mermaid
flowchart TB
    subgraph Local["Ambiente local · Aspire AppHost"]
        Frontend["React + Vite<br/>localhost:5180"] -->|"/api e /r"| Server["ASP.NET Core<br/>API e redirecionamentos"]
        Server --> Cache[("Redis<br/>cache de destinos")]
        Server --> Banco[("PostgreSQL<br/>contas, links e cliques")]
        Migrator["Migrator<br/>migrations e RLS"] -->|prepara| Banco
        Insight["Redis Insight<br/>interface do cache"] -.-> Cache
        PgAdmin["pgAdmin<br/>interface do banco"] -.-> Banco
    end
    Server -.->|"OpenTelemetry"| Dashboard["Aspire Dashboard<br/>logs, métricas e traces"]
```

O AppHost inicia os recursos e coordena suas dependências. O PostgreSQL usa volume persistente; o Redis é um cache reconstruível. Os workers de cliques e retenção executam dentro do servidor, não como serviços separados.

Em desenvolvimento, o frontend usa a porta `5180`; API, banco, cache e ferramentas recebem endereços locais exibidos no dashboard. Não confunda essas portas locais com exposição pública em produção. O Redis Insight é habilitado somente na execução local do AppHost.

O servidor segue um fluxo simples, com cada camada tendo uma responsabilidade definida:

| Camada | Responsabilidade | Não deve fazer |
|---|---|---|
| Controllers e Endpoints | Receber HTTP, validar autorização e montar a resposta | Acessar o PostgreSQL diretamente |
| Validation | Validar os dados recebidos nos DTOs | Executar regras de persistência |
| Services | Aplicar regras de negócio sobre models e DTOs tipados | Conhecer detalhes da interface React ou do formato retornado pelo banco |
| Interfaces | Definir os contratos dos repositórios | Implementar consultas |
| Repositories | Montar parâmetros, chamar procedures `linkpulse.sp_*` e devolver models ou DTOs tipados | Decidir respostas HTTP |
| Data | Abrir a conexão e aplicar o contexto RLS | Conter regras de links ou usuários |
| PostgreSQL | Persistir dados, aplicar integridade, RLS e rotinas | Confiar em identificadores enviados pelo frontend |

`GerenciadorLinks`, `AnalisadorLinks` e `GerenciadorUsuarios` concentram as regras do domínio. As interfaces `ILink`, `IUsuario` e `IClique` expõem models e DTOs tipados, enquanto `LinkRepositorio`, `UsuarioRepositorio` e `CliqueRepositorio` escondem o formato interno das procedures e chamam exclusivamente as rotinas do schema `linkpulse`. A `DbSession` abre a conexão e informa ao PostgreSQL se o acesso atual é de proprietário, redirecionamento público ou worker interno.

Em desenvolvimento, o Vite roda separado e usa proxy (`/api`, `/r`) para o `LinkPulse.Server`. Em produção, o build do React é publicado na pasta `wwwroot` do servidor — um único processo serve API e frontend.

---

## Fluxos principais

### Inicialização

1. `LinkPulse.AppHost` sobe PostgreSQL e Redis.
2. `LinkPulse.Migrator` aplica as migrations, cria ou atualiza a role limitada `linkpulse_app` e configura as permissões de RLS.
3. Somente após o migrador terminar, `LinkPulse.Server` inicia com a conexão limitada.
4. O frontend Vite inicia depois do servidor e encaminha `/api` e `/r` para ele.

### Sessão e conta opcional

1. O frontend busca um token CSRF e solicita uma sessão visitante.
2. O servidor grava a identidade em cookie `HttpOnly`; nada é mantido no `localStorage`.
3. A sessão visitante pode criar, administrar e analisar até três links.
4. Cadastro e login passam pelos endpoints de autenticação, por `GerenciadorUsuarios` e por `UsuarioRepositorio`.
5. Ao criar uma conta, os links da sessão visitante são vinculados ao usuário.

### Criação e gerenciamento de links

```mermaid
flowchart LR
    React["React<br/>cliente HTTP"] --> HTTP["LinksController<br/>autorização e validação"]
    HTTP --> Regra["GerenciadorLinks<br/>regras e cache"]
    Regra --> Dados["LinkRepositorio + DbSession<br/>parâmetros e contexto da sessão"]
    Dados --> Banco[("PostgreSQL<br/>procedures e RLS")]
```

O resultado retorna como DTO pela API. O frontend faz validações de usabilidade, mas o servidor repete todas as verificações relevantes. O proprietário usado pelo banco vem do cookie protegido e do contexto RLS, não do corpo JSON.

### Redirecionamento e registro do clique

```mermaid
sequenceDiagram
    participant N as Navegador
    participant S as Server
    participant R as Redis
    participant B as PostgreSQL
    participant W as ProcessadorCliques

    N->>S: GET /r/{codigo}
    S->>R: Consultar destino
    alt Cache disponível (hit)
        R-->>S: Destino e estado do link
    else Ausente ou Redis indisponível (miss)
        S->>B: Consultar destino
        B-->>S: Link ou resultado vazio
        opt Link ativo e ainda válido
            S->>R: Armazenar destino com TTL
        end
    end

    alt Link inexistente, inativo ou expirado
        S-->>N: HTTP 404 · página de erro
    else Link disponível
        opt Analytics permitido
            S->>B: Tentar salvar em CliquesPendentes
            B-->>S: Gravação concluída ou falha tratada
        end
        S-->>N: HTTP 302 · URL original
    end

    Note over W,B: Worker independente da resposta HTTP
    loop Sinal em memória ou consulta a cada 5 segundos
        W->>B: Consolidar até 100 cliques por lote
        B-->>W: Cliques gravados e pendências removidas na mesma transação
    end
```

O controller coordena o HTTP; `GerenciadorLinks` resolve o destino e `LinkCache` acessa o Redis. Redirecionamentos por domínio personalizado consultam o banco diretamente para validar também o host.

O servidor tenta salvar o clique em `CliquesPendentes` antes da resposta, quando a coleta está habilitada e os sinais de privacidade permitem. O canal em memória apenas acorda o processador; a fonte confiável continua sendo o PostgreSQL. O processador recupera eventos já persistidos depois de reinícios. Se o banco não aceitar o evento, a navegação não é bloqueada e a falha fica registrada no log. Alterações e exclusões invalidam o cache; a exclusão em massa troca a versão das chaves sem enumerar todo o Redis.

### Analytics e retenção

1. `LinksController` entrega o período solicitado ao `AnalisadorLinks`.
2. O PostgreSQL agrupa os cliques por dia; o analisador completa os dias vazios e monta totais, comparação, origens, referenciadores e dispositivos.
3. `LimpadorAnalytics` executa ao iniciar o servidor e depois a cada 24 horas.
4. A limpeza remove apenas analytics vencidos de visitantes; dados de contas não expiram automaticamente.

---

## O que já está implementado

| Categoria | Feature | Detalhe |
|---|---|---|
| **Core** | Encurtamento | Slug automático Base62 (7 chars) ou customizado |
| **Core** | Redirecionamento | HTTP 302 com consulta do destino em cache quando disponível |
| **Core** | Expiração | Data/hora por link, invalida automaticamente |
| **Core** | Ativar / Desativar | Pausa links sem apagar histórico |
| **Core** | Analytics para visitantes e contas | 7/30/90/180 dias ou histórico disponível, comparação, canais QR/link, referrers e dispositivos |
| **Core** | Dashboard | Paginação, busca server-side, pastas, etiquetas, CSV e ações rápidas |
| **Core** | Compartilhamento | QR Code e domínio próprio para o link curto, após configuração de DNS e HTTPS |
| **Performance** | Cache Redis | Cache-aside com TTL que respeita a expiração do link |
| **Performance** | Fila durável | Outbox `CliquesPendentes` + sinal em memória + consolidação transacional em lotes |
| **Performance** | Paginação | `ResultadoPaginadoDTO<T>` em todos os endpoints de listagem |
| **Robustez** | Rate Limiting | ASP.NET Core nativo: 10 req/min (criação), 30 req/min (gerenciamento) por IP |
| **Robustez** | Retry + Circuit Breaker | `AddStandardResilienceHandler` do Aspire em todos os `HttpClient` |
| **Robustez** | Recuperação de fila | Retoma cliques pendentes após falha ou reinício abrupto |
| **Robustez** | Tratamento e compressão HTTP | Problem Details seguro, logs sem corpo/segredos e Brotli/Gzip |
| **Robustez** | Health Checks | `/health` verifica banco e Redis; `/alive` verifica o processo |
| **Segurança** | Validação de destino | Aceita apenas HTTP/HTTPS e bloqueia localhost e redes privadas conhecidas |
| **Segurança** | Visitante + conta opcional | Até três links por sessão visitante, cookie HttpOnly, recuperação por e-mail ou código, rotação de sessões, lockout, senhas protegidas e CSRF |
| **Segurança** | PostgreSQL RLS | Policies por proprietário em `LinksEncurtados`, `Cliques` e `CliquesPendentes` no modo AppHost |
| **Segurança** | Security Headers | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` via NetEscapades |
| **Segurança** | CORS | Restrito à origem do frontend configurada em `AllowedFrontendOrigins` |
| **Qualidade** | FluentValidation | Validação dos DTOs de entrada com regras próprias antes de tocar no banco |
| **Qualidade** | Repositórios PostgreSQL | Camada HTTP e workers desacoplados do EF Core; Dapper e procedures para comandos e consultas |
| **Qualidade** | ProblemDetails | Erros padronizados RFC 7807 em todas as respostas de erro |
| **Qualidade** | Testes unitários | xUnit: `DeviceDetectorTests`, `SlugGeneratorTests`, `UrlSecurityValidatorTests` |
| **Qualidade** | CI | GitHub Actions executa lint, build, testes e auditoria de dependências |
| **Dev** | .NET Aspire | Orquestração local com Service Discovery e dashboard de observabilidade |

---

## Próximos passos

| Feature | Observação |
|---|---|
| Login externo | Contas locais e recuperação por e-mail ou código já funcionam; OIDC/OAuth pode ser adicionado para uma implantação pública |
| Verificação automática de domínio | O app aceita domínios válidos sem allowlist; uma implantação pública ainda pode confirmar automaticamente propriedade, DNS e certificado |
| Resiliência do Redis | A suíte já valida cache e invalidação em container; falta exercitar queda e reconexão do Redis |

---

## Requisitos

| Ferramenta | Versão mínima |
|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.0 |
| [Node.js](https://nodejs.org/) | 20.19 ou 22.12 |
| [Docker Desktop](https://www.docker.com/) ou [Podman](https://podman.io/) | Runtime de contêiner para PostgreSQL, Redis e testes de integração |

O AppHost é um projeto .NET comum e pode ser iniciado com `dotnet run`; não é necessário instalar o antigo workload do Aspire. A [Aspire CLI](https://learn.microsoft.com/dotnet/aspire/cli/overview) é opcional.

---

## Como rodar

```bash
# 1. Clonar
git clone https://github.com/Gabriel-Oliveira-Prado/LinkPulse.git
cd LinkPulse

# 2. Restaurar as dependências
dotnet restore LinkPulse.slnx
cd frontend && npm ci && cd ..

# 3. Subir PostgreSQL, Redis, migrador, backend e frontend
dotnet run --project LinkPulse.AppHost
```

Com o runtime de contêiner em execução, o Aspire abre o dashboard e sobe PostgreSQL, Redis, migrador, backend, frontend e as interfaces de administração:

| Serviço | URL padrão |
|---|---|
| Frontend React | http://localhost:5180 |
| Aspire Dashboard | http://localhost:18888 |
| Swagger | Link **Swagger** no recurso `server` |
| Redis Insight | Link web do recurso `redisinsight` |
| pgAdmin | Link web do recurso do pgAdmin |

A API não usa porta fixa no AppHost. Para abrir o Swagger diretamente, acrescente `/swagger` à URL HTTP do `server` mostrada no dashboard; essa porta pode mudar a cada execução. O Vite encaminha `/api` e `/r` para esse servidor.

Os perfis locais `http` e `https` abrem o dashboard sem pedir token, com `DASHBOARD__FRONTEND__AUTHMODE=Unsecured`. Isso altera somente o acesso à interface do painel: a API e a entrada de telemetria do Aspire continuam autenticadas, assim como a API do LinkPulse. Mantenha o painel em `localhost`, apenas em uma máquina confiável: quem puder acessá-lo poderá consultar configurações e logs. Essa configuração não deve ser usada em produção. Execute apenas uma instância do AppHost por vez para evitar conflito de portas e confusão entre recursos.

O Redis Insight abre uma tela web para consultar chaves, valores e TTLs, já conectada ao recurso `cache`. Endereços `tcp://` e `rediss://` são conexões Redis, não páginas de navegador. Na primeira execução com o Insight, o runtime pode precisar baixar a imagem oficial `redis/redisinsight`. Não exponha essas ferramentas administrativas publicamente.

O frontend também pode ser rodado separadamente com `npm run dev` dentro de `frontend/` — nesse caso o `LinkPulse.Server` precisa estar rodando à parte para o proxy do Vite funcionar.

O `LinkPulse.Migrator` aplica as migrations PostgreSQL com a conexão administrativa, provisiona a role limitada `linkpulse_app` e encerra. Somente depois o servidor inicia com a conexão limitada. O PostgreSQL é o único banco suportado; ao executar o servidor sem o AppHost, configure `ConnectionStrings:linkpulse-runtime` e execute o migrador antes.

As tabelas de domínio ficam no schema `linkpulse` e usam nomes em português: `Usuarios`, `LinksEncurtados`, `Cliques` e `CliquesPendentes`. Todas possuem um `Id` GUID como chave primária. Links de contas usam `IdUsuario` como chave estrangeira para `Usuarios`; em links de visitantes, esse campo permanece nulo e a propriedade continua protegida pelo identificador de sessão. Apenas `__EFMigrationsHistory`, metadado interno do EF Core, permanece em `public` para preservar com segurança o histórico de bancos já existentes.

---

## Configuração

| Chave | Onde | Descrição |
|---|---|---|
| `ConnectionStrings:linkpulse` | Aspire / cofre | Conexão administrativa usada somente pelo `LinkPulse.Migrator` |
| `ConnectionStrings:linkpulse-runtime` | Aspire / cofre | Conexão limitada usada pelo servidor com a role `linkpulse_app` |
| `Database:AppRolePassword` | segredo do migrador | Senha da role limitada; o AppHost gera e persiste uma automaticamente no Secret Manager |
| `AllowedFrontendOrigins` | `appsettings.json` | Origens permitidas no CORS (sem `*` em produção) |
| `Frontend:Url` | Aspire / config | Página inicial usada no botão das páginas 404. O AppHost injeta o endereço do Vite no desenvolvimento; sem configuração, usa `/` na mesma origem do servidor publicado |
| `AllowedHosts` | config / env var | Hosts exatos aceitos, separados por `;`, sem protocolo, porta ou `*`; inclua os domínios personalizados e os hosts internos usados pelo proxy/health checks |
| `DataProtection:KeysPath` | env var | Diretório persistente obrigatório em Staging/Production |
| `Privacidade:NomeControlador` | config / env var | Nome público do responsável pela implantação |
| `Privacidade:UrlContato` | config / env var | Canal público para solicitações de privacidade e relatos de abuso |
| `Privacidade:VersaoPolitica` | config / env var | Data da versão vigente da política (`AAAA-MM-DD`) |
| `Privacidade:AnalyticsAtivo` | config / env var | Permite desativar totalmente a coleta de analytics |
| `Privacidade:DiasRetencaoAnalytics` | config / env var | Retenção automática dos eventos de visitantes (padrão: 180 dias); contas não expiram automaticamente |
| `Privacidade:RespeitarSinaisPrivacidade` | config / env var | Respeita `Sec-GPC: 1` e `DNT: 1` (padrão: ligado) |
| `Email:TokenApi` | segredo / env var | Chave privada da API do Resend |
| `Email:Remetente` | config / segredo | Remetente de um domínio verificado, como `LinkPulse <nao-responda@seudominio.com>` |
| `Email:UrlPublica` | config / env var | URL pública usada no link de redefinição, sem barra final |
| `Email:AssuntoRedefinicaoSenha` | `appsettings.json` | Assunto do e-mail de redefinição |
| `Email:MinutosValidadeRedefinicaoSenha` | config / env var | Validade do link de redefinição, limitada entre 10 e 120 minutos |

Não há API Key, cadastro ou login obrigatórios. O servidor emite uma sessão visitante automaticamente, que pode manter até três links e consultar suas análises por até 180 dias; excluir um link libera uma vaga. Quem quiser criar mais links, preservar o histórico sem expiração automática e acessá-los em outro navegador pode criar uma conta opcional com e-mail e senha.

### Segredos

Arquivos `.env` e variantes locais, certificados, chaves privadas e diretórios de segredos são ignorados pelo Git. Não coloque segredos em variáveis `VITE_*`: elas fazem parte do bundle entregue ao navegador.

No desenvolvimento, use o Secret Manager do .NET, sem gravar valores no repositório:

```bash
dotnet user-secrets --project LinkPulse.AppHost set "Parameters:postgres-password" "<senha-local>"
dotnet user-secrets --project LinkPulse.AppHost set "Parameters:resend-api-token" "<token-resend>"
dotnet user-secrets --project LinkPulse.Server set "Email:Remetente" "LinkPulse <nao-responda@seudominio.com>"
dotnet user-secrets --project LinkPulse.Server set "Email:UrlPublica" "https://seudominio.com"
```

Em produção, injete os mesmos valores por variáveis de ambiente ou por um cofre de segredos.

### Publicação segura

Publique apenas o conteúdo de `frontend/dist` em `wwwroot`, como já faz `PublishWithContainerFiles` no AppHost. O servidor Vite e o preview são exclusivos para uso local: recusam bind fora de loopback e ambientes Staging/Production. O build recusa source maps; o backend também bloqueia fontes, configurações, manifests de dependências e arquivos `.map`, mesmo se forem copiados indevidamente para `wwwroot`.

Configure `AllowedHosts` com os nomes reais da implantação, por exemplo `links.example.com;go.example.com;localhost;127.0.0.1;[::1]`. A configuração padrão aceita somente loopback; curingas e listas vazias impedem a inicialização. Para usar um domínio personalizado, adicione-o à lista e ao roteamento/TLS do proxy. Preserve o header `Host` original para os redirecionamentos de domínio; hosts desconhecidos recebem `400`. CORS e filtragem de Host são verificações diferentes.

A publicação serve frontend e API na mesma origem: mantenha `VITE_API_BASE_URL` vazio. A CSP restringe conexões e scripts à própria origem e bloqueia scripts inline/event handlers, `eval`, frames e plugins. Estilos inline permanecem habilitados porque React, gráficos e SweetAlert os utilizam. Somente o preâmbulo do Vite local e a página Swagger em Development permitem scripts inline; em Staging/Production o Swagger fica desabilitado. `Permissions-Policy` desativa câmera, microfone, geolocalização, pagamentos, USB e captura de tela. O Kestrel não envia o header `Server`.

### Privacidade e LGPD

O analytics persiste apenas o horário, a origem do referenciador, a categoria do dispositivo e o canal controlado (`qr` ou `direct`). Endereço IP, User-Agent completo, caminho, query string e fragmento do referenciador não são armazenados; o schema nem possui coluna para User-Agent bruto. Sinais `Sec-GPC: 1` e `DNT: 1` impedem o registro do evento. Para visitantes, os cliques expiram automaticamente conforme a retenção configurada; em contas, o histórico não expira automaticamente enquanto o link e a conta existirem.

O QR Code pode ser reaberto ou baixado pelo dashboard e pela tela de análises. A URL codificada recebe `source=qr`, permitindo separar acessos de QR e link comum; eventos anteriores a essa funcionalidade são classificados como `direct`.

O uso sem conta continua disponível, inclusive para consultar as análises dos próprios links. Uma sessão visitante pode manter até três links e seus eventos de analytics são retidos por até 180 dias; contas não têm esse limite de três links e mantêm o histórico sem expiração automática enquanto o link e a conta existirem. O titular pode exportar links em CSV, excluir links/analytics ou apagar permanentemente a conta. `GET /api/v1/privacidade` expõe as configurações técnicas vigentes. Essas medidas apoiam os princípios de necessidade, transparência e segurança, mas a adequação jurídica também depende da finalidade, base legal, avisos e operação de cada implantação.

O frontend publica documentos próprios em `/legal/privacidade`, `/legal/termos` e `/legal/cookies`. Antes de uma implantação pública, revise o nome do controlador, substitua o contato padrão por um canal privado e acessível ao titular e identifique os provedores reais de hospedagem e eventuais transferências internacionais. Os textos fornecidos são um ponto de partida técnico e não substituem revisão jurídica adequada ao uso concreto.

---

## Referência da API

Base URL pelo frontend do Aspire: `http://localhost:5180/api/v1`

No dashboard do Aspire, abra o recurso **server** e clique em **Swagger**. O atalho acompanha a porta atribuída ao servidor; não há outro serviço de documentação. O Swagger continua hospedado no server e disponível somente em `Development`, em `/swagger`; a especificação fica em `/swagger/v1/swagger.json`.

### Consumir a API com sessão e CSRF

A API usa cookies, não API key nem Bearer token. Primeiro obtenha `GET /auth/csrf`, envie o `token` em `X-CSRF-TOKEN` para `POST /auth/session` e obtenha outro token CSRF após criar a sessão. Preserve os cookies de todas as respostas. As operações de escrita (inclusive criação de sessão e login) exigem esse header; leituras não exigem CSRF. Após login, cadastro ou outra troca de identidade/sessão, obtenha outro token.

No Swagger, use **Try it out** nessa sequência e preencha o campo `X-CSRF-TOKEN` nas operações de escrita. O navegador envia os cookies automaticamente na mesma origem: não tente preenchê-los em **Authorize**, pois o Swagger não consegue definir cookies HttpOnly manualmente. Para uma integração de outro servidor, use um cliente HTTP com cookie jar; em navegadores, mantenha frontend e API na mesma origem.

Exemplo em PowerShell (os cookies ficam em memória em `sessaoApi`):

```powershell
$apiBase = "http://localhost:5180/api/v1"
$csrf = Invoke-RestMethod "$apiBase/auth/csrf" -SessionVariable sessaoApi
Invoke-RestMethod "$apiBase/auth/session" -Method Post -WebSession $sessaoApi -Headers @{ "X-CSRF-TOKEN" = $csrf.token }

# A sessão mudou: obtenha um token associado à nova identidade.
$csrf = Invoke-RestMethod "$apiBase/auth/csrf" -WebSession $sessaoApi
$payload = @{ urlOriginal = "https://www.example.com" } | ConvertTo-Json
Invoke-RestMethod "$apiBase/links" -Method Post -WebSession $sessaoApi -Headers @{ "X-CSRF-TOKEN" = $csrf.token } -ContentType "application/json" -Body $payload
Invoke-RestMethod "$apiBase/links" -WebSession $sessaoApi
```

Você também pode usar a URL HTTP do `server` exibida pelo Aspire, acrescentando `/api/v1`, no lugar de `http://localhost:5180/api/v1`. Em produção, use HTTPS. Sessão ausente ou inválida retorna `401`; operações exclusivas de conta retornam `403` para visitantes; token CSRF ausente ou inválido retorna `400`.

### Tabela de endpoints

Os limites abaixo são de produção, por IP, em janelas de um minuto e compartilhados entre rotas da mesma política. Em `Development`, sessão e conta permitem 30 req/min por política; criação e gerenciamento de links permitem 1000 req/min por política.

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
| `POST` | `/api/v1/auth/revoke-sessions` | Revoga todas as sessões e volta ao modo visitante | — |
| `DELETE` | `/api/v1/auth/account` | Exclui conta, links e analytics com senha + confirmação | 5 req/min por IP |
| `POST` | `/api/v1/auth/logout` | Sai da conta e cria uma nova sessão visitante | — |
| `POST` | `/api/v1/links` | Cria um link curto; visitante pode manter até três por sessão | 10 req/min por IP |
| `GET` | `/api/v1/links` | Lista e filtra (`busca`, `status`, `pasta`, `etiqueta`) | 30 req/min por IP |
| `GET` | `/api/v1/links/export.csv` | Exporta os links e analytics em CSV | 30 req/min por IP |
| `GET` | `/api/v1/links/{codigo}/stats` | Analytics do próprio link (`dias=7`, `30`, `90`, `180` ou `0` para todo o disponível) | 30 req/min por IP |
| `PATCH` | `/api/v1/links/{codigo}/toggle` | Ativa ou desativa o link | 30 req/min por IP |
| `PATCH` | `/api/v1/links/{codigo}/expiration` | Atualiza ou remove a data de expiração | 30 req/min por IP |
| `PATCH` | `/api/v1/links/{codigo}/metadata` | Atualiza pasta, etiquetas e domínio autorizado | 30 req/min por IP |
| `DELETE` | `/api/v1/links/{codigo}` | Exclui o link e seu histórico permanentemente | 30 req/min por IP |
| `DELETE` | `/api/v1/links/clear-all?confirmar=true` | Remove todos os links ⚠️ | 30 req/min por IP |
| `GET` | `/r/{codigo}` | Redireciona para a URL original | — |
| `GET` | `https://domínio/{codigo}` | Redireciona pelo domínio personalizado configurado | — |
| `GET` | `/health` | Readiness check | — |
| `GET` | `/alive` | Liveness check | — |

---

### `POST /api/v1/links`

**Requisição**

```json
{
  "urlOriginal": "https://www.example.com/pagina-muito-longa",
  "codigoPersonalizado": "meu-link",
  "expiraEm": "2027-12-31T23:59:59Z",
  "pasta": "Campanhas",
  "etiquetas": ["social", "lançamento"],
  "dominioPersonalizado": "go.exemplo.com"
}
```

`codigoPersonalizado`, `expiraEm`, `pasta`, `etiquetas` e `dominioPersonalizado` são opcionais. São aceitas até oito etiquetas. Em `dominioPersonalizado`, informe somente um domínio que você controla, como `go.exemplo.com`, sem protocolo ou caminho; para o endereço funcionar, seu DNS e seu certificado HTTPS precisam encaminhá-lo para esta instalação do LinkPulse. Uma sessão visitante pode manter no máximo três links; excluir um deles libera uma vaga. Esse limite de quantidade não se aplica a contas.

**Resposta `201 Created`**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "codigo": "meu-link",
  "urlOriginal": "https://www.example.com/pagina-muito-longa",
  "criadoEm": "2025-01-15T10:30:00Z",
  "expiraEm": "2027-12-31T23:59:59Z",
  "ativo": true,
  "totalCliques": 0,
  "pasta": "Campanhas",
  "etiquetas": ["social", "lançamento"],
  "dominioPersonalizado": "go.exemplo.com"
}
```

| Status | Quando |
|---|---|
| `400` | URL inválida, esquema não-HTTP/HTTPS, campo ausente |
| `409` | Slug customizado já em uso ou limite de três links da sessão visitante atingido |
| `429` | Rate limit excedido |

---

### `GET /api/v1/links`

```http
GET /api/v1/links?pagina=1&tamanhoPagina=10&busca=promo&status=active&pasta=Campanhas&etiqueta=social
```

**Resposta `200 OK`**

```json
{
  "itens": [],
  "totalItens": 37,
  "pagina": 1,
  "tamanhoPagina": 10,
  "totalPaginas": 4
}
```

`tamanhoPagina` máximo: `50`.

---

### `GET /api/v1/links/{codigo}/stats`

Disponível tanto para a sessão visitante quanto para uma conta, sempre limitado aos links do próprio proprietário. Visitantes consultam os eventos ainda disponíveis dentro da retenção de até 180 dias; contas mantêm o histórico sem expiração automática enquanto o link e a conta existirem.

**Resposta `200 OK`**

```json
{
  "codigo": "meu-link",
  "urlOriginal": "https://www.example.com/pagina-muito-longa",
  "criadoEm": "2025-01-15T10:30:00Z",
  "expiraEm": null,
  "ativo": true,
  "totalCliques": 142,
  "diasPeriodo": 30,
  "cliquesPeriodo": 64,
  "cliquesPeriodoAnterior": 51,
  "percentualVariacao": 25.5,
  "cliquesPorDia": [
    { "data": "2025-01-01", "quantidade": 12 },
    { "data": "2025-01-02", "quantidade": 8 }
  ],
  "principaisReferenciadores": [
    { "referenciador": "https://twitter.com", "quantidade": 47 },
    { "referenciador": "Direto / Desconhecido", "quantidade": 35 }
  ],
  "distribuicaoDispositivos": [
    { "tipoDispositivo": "Mobile", "quantidade": 89 },
    { "tipoDispositivo": "Desktop", "quantidade": 53 }
  ]
}
```

---

### `PATCH /api/v1/links/{codigo}/toggle`

Sem body. Inverte `ativo` e invalida o cache Redis imediatamente. Retorna `200 OK` com o link atualizado.

---

### `PATCH /api/v1/links/{codigo}/expiration`

```json
{ "expiraEm": "2027-06-30T23:59:59Z" }
```

`null` remove a expiração. Data no passado → `400`. Slug inexistente → `404`.

---

### `DELETE /api/v1/links/{codigo}`

Remove permanentemente o link e todo seu histórico de cliques. Retorna `204 No Content`.

---

### `DELETE /api/v1/links/clear-all?confirmar=true`

Remove todos os links e cliques pertencentes à sessão atual. Requer `?confirmar=true` na query string. Retorna `204 No Content`.

> ⚠️ Operação autenticada, destrutiva e irreversível. O parâmetro de confirmação continua obrigatório.

---

### `GET /r/{codigo}`

| Status | Quando |
|---|---|
| `302 Found` | Link ativo e válido → redireciona para `urlOriginal` |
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

- **Autorização no servidor**: todas as rotas `/api/v1/links*`, inclusive analytics, exigem `LinkOwner`; alterar estado do React não concede acesso aos links de outro proprietário
- **Conta realmente opcional**: o servidor cria um visitante de 256 bits automaticamente, permite manter até três links e consultar suas análises; a conta remove esse limite de quantidade, preserva o histórico e permite recuperação em outro navegador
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
- **Security headers** via NetEscapades: `Content-Security-Policy`, `Permissions-Policy`, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`; identificação do Kestrel removida
- **Hosts explícitos e Swagger local**: `AllowedHosts` sem curingas; documentação da API disponível somente em Development
- **Logs HTTP minimizados**: somente método, caminho, status e duração; corpos, headers e query strings não são registrados
- **Erros e compactação**: respostas inesperadas usam `ProblemDetails` genérico e JSON/arquivos são compactados com Brotli ou Gzip
- **Validação de entrada** via FluentValidation nos DTOs com regras próprias — rejeita dados inválidos antes das operações correspondentes
- A antiga chave de desenvolvimento presente no histórico Git não é usada pelo sistema e não deve ser reutilizada

No modo visitante, apagar os cookies perde o vínculo administrativo com os links daquela sessão. Criar uma conta antes disso permite recuperá-los posteriormente com e-mail e senha. Os redirecionamentos públicos continuam funcionando nos dois modos.

### Sobre RLS

O AppHost usa PostgreSQL e habilita/força policies RLS em `linkpulse.LinksEncurtados`, `linkpulse.Cliques` e `linkpulse.CliquesPendentes`. Procedures e tabelas de domínio ficam juntas no schema `linkpulse`; somente o histórico administrativo de migrations do EF Core permanece em `public`. O servidor conecta com `linkpulse_app`, uma role sem `SUPERUSER` e sem `BYPASSRLS`; a conexão administrativa permanece isolada no migrador. Ao abrir uma conexão ou detectar mudança de identidade no mesmo request, a `DbSession` chama `linkpulse.sp_definir_contexto_sessao`: `proprietario` para a API autenticada, `publico` para redirecionamentos e `interno` para workers. Nas sessões de proprietário, também informa `linkpulse.id_proprietario` e, quando há conta, `linkpulse.id_usuario`; as demais procedures consultam esse contexto em vez de aceitar IDs de proprietário vindos do frontend. Escopo ausente ou inválido não recebe acesso às tabelas protegidas.

---

## Testes

```bash
dotnet test LinkPulse.Tests/LinkPulse.Tests.csproj
```

Os testes de integração usam Testcontainers com PostgreSQL e Redis descartáveis e, portanto, também exigem Docker ou Podman em execução.

| Suite | O que cobre |
|---|---|
| `DeviceDetectorTests` | Classificação Mobile / Desktop / Tablet / Bot por User-Agent |
| `SlugGeneratorTests` | Unicidade, tamanho (7 chars) e charset Base62 do slug gerado |
| `UrlSecurityValidatorTests` | Bloqueio de IPs privados, localhost, IPv6 e URLs malformadas |
| `FilaCliquesTests` | Coalescência do sinal da caixa de saída durável |
| `EmissorEmailAutenticacaoTests` | Conteúdo e segurança do link de redefinição enviado pelo Resend |
| `GerenciadoresAutenticacaoTests` | Cadastro, bloqueio, alteração de senha e rotação do código de recuperação |
| `PrivacidadeAnalyticsTests` | Minimização do referenciador e respeito aos sinais GPC/DNT |
| `DatabaseSchemaTests` | PostgreSQL real, migrations, tipos nativos, relacionamentos, rotinas e RLS forçado |
| `EscopoAcessoBancoTests` | Seleção fail-closed dos escopos de proprietário, público, interno e sem acesso |
| `LinkApiIntegrationTests` | Conta opcional, isolamento, CSRF, bloqueio, recuperação por e-mail, RLS lógico, outbox, CRUD, CSV, domínios e health checks |
| `ApiFuzzingTests` | JSON aleatório, Unicode, tipos de conteúdo, caminhos sensíveis e valores extremos |
| `SegurancaHttpTests` | CSP e permissões em sucesso/erro, Host e forwarded Host, Swagger por ambiente, bloqueio de fontes e ausência do header Server em Kestrel real (sem Docker) |

No frontend, `npm test` verifica o cliente HTTP (CSRF, cancelamento, timeout e erros), além dos bloqueios de execução do Vite, headers HTTP reais e proteção dos arquivos de configuração. Use `npm run build` e `npm run lint` para validar o bundle e a análise estática.

---

## Estrutura do projeto

### Projetos e pastas da raiz

| Projeto | Responsabilidade | Arquivo inicial |
|---|---|---|
| `LinkPulse.AppHost` | Orquestrar PostgreSQL, Redis, migrador, servidor e Vite | `AppHost.cs` |
| `LinkPulse.Migrator` | Aplicar migrations e provisionar a role limitada com RLS | `Program.cs` |
| `LinkPulse.Server` | Expor a API, redirecionar links e executar workers | `Program.cs` |
| `frontend` | Interface React para criação, dashboard, conta e analytics | `src/App.jsx` |
| `LinkPulse.Tests` | Testes unitários, integração PostgreSQL e fuzzing da API | `Integration/LinkPulseWebFactory.cs` |
| `.github/workflows` | Automação de lint, build, testes e auditoria | `ci.yml` |
| `docs` | Imagens e utilitários usados na documentação | `screenshots/capture.mjs` |

Arquivos importantes na raiz:

| Arquivo | Papel |
|---|---|
| `LinkPulse.slnx` | Lista os projetos carregados pela solução .NET |
| `global.json` | Fixa a versão esperada do SDK .NET |
| `Directory.Build.props` | Compartilha configurações de compilação entre os projetos |
| `.gitignore` | Impede o versionamento de builds, segredos e configurações locais |
| `LICENSE.txt` | Define a licença MIT do projeto |

### Pastas do servidor

| Pasta | O que contém |
|---|---|
| `Configuration` | Registro agrupado de persistência, serviços, HTTP e segurança, além das configurações externas |
| `Controllers` | Rotas de links, analytics, redirecionamentos e privacidade |
| `Endpoints` | Fluxos de sessão, cadastro, login e recuperação de senha |
| `Validation` | Validadores FluentValidation separados dos DTOs |
| `Services` | Regras de links e usuários, analytics, cache, e-mail e workers |
| `Interfaces` | Contratos `ILink`, `IUsuario` e `IClique` usados pela injeção de dependência |
| `Repositories` | Parâmetros Dapper e chamadas às procedures PostgreSQL por meio da `DbSession` |
| `Data` | Conexão, contexto RLS, conversão das respostas do banco, mapeamento EF Core e suporte a datas UTC |
| `Models` | Entidades persistidas: usuário, link, clique e clique pendente |
| `Dtos` | Dados transportados entre HTTP, serviços e repositórios; não contêm regras |
| `Domain` | Exceções e constantes que representam regras do negócio |
| `Security` | Cookies, CSRF, tokens, privacidade, RLS e endurecimento das requisições |
| `Infrastructure` | Tratamento global de JSON inválido e de falhas inesperadas com `ProblemDetails` |
| `Migrations` | Evolução versionada das tabelas, índices, RLS e procedures |
| `OpenApi` | Registro e exposição controlada da documentação da API |
| `Templates` | HTML incorporado usado no e-mail de redefinição de senha |

As migrations ficam no Server porque o `LinkPulseDbContext` pertence a esse projeto. O Migrator referencia o assembly, executa as migrations com a conexão administrativa e encerra; o servidor nunca precisa receber essa credencial.

### Arquivos importantes do servidor

| Arquivo | Papel |
|---|---|
| `Program.cs` | Mostra, de forma resumida, a inicialização e a ordem do pipeline HTTP |
| `ConfiguracaoAplicacao.cs` | Configura health checks, descoberta de serviços e OpenTelemetry |
| `Configuration/ConfiguracaoPersistencia.cs` | Registra PostgreSQL, Dapper, `DbSession` e repositórios |
| `Configuration/ConfiguracaoServicosLinkPulse.cs` | Registra gerenciadores, cache e workers |
| `Configuration/ConfiguracaoHttp.cs` | Configura controllers, CORS, logs, compressão e erros HTTP |
| `Configuration/ConfiguracaoSeguranca.cs` | Configura cookies, antiforgery, Data Protection e rate limiting |
| `Controllers/LinksController.cs` | CRUD, filtros, CSV e entrada para analytics |
| `Controllers/RedirecionamentosController.cs` | Resolve o código, registra o clique e responde com redirecionamento |
| `Services/GerenciadorLinks.cs` | Criação, normalização e operações de links, com leitura e invalidação do cache |
| `Infrastructure/DomainExceptionHandler.cs` | Converte exceções de domínio em respostas HTTP consistentes |
| `Validation/Links/RegrasMetadadosLink.cs` | Regras compartilhadas de pasta, etiquetas e domínio |
| `Services/AnalisadorLinks.cs` | Monta períodos e distribuições apresentadas no analytics |
| `Services/GerenciadorUsuarios.cs` | Executa cadastro, login, alteração de senha, revogação e exclusão de conta |
| `Services/GerenciadorRecuperacaoConta.cs` | Executa recuperação por token ou código e rotaciona as credenciais |
| `Services/FilaCliques.cs` | Persiste a caixa de saída e consolida cliques em segundo plano |
| `Services/LimpadorAnalytics.cs` | Exclui periodicamente eventos vencidos de visitantes |
| `Services/LinkCache.cs` | Mantém redirecionamentos no Redis e invalida chaves por versão |
| `Data/DbSession.cs` | Abre a conexão e aplica o contexto de segurança antes do repositório |
| `Repositories/*Repositorio.cs` | Chama somente procedures do schema `linkpulse` e retorna models ou DTOs tipados |
| `Security/SegurancaSessaoAnonima.cs` | Configura cookie visitante, autorização e proteção CSRF |
| `OpenApi/ConfiguracaoOpenApi.cs` | Gera o documento OpenAPI e controla sua exposição |

### Frontend

| Pasta ou arquivo | Papel |
|---|---|
| `src/App.jsx` | Coordena navegação, sessão e modais globais |
| `src/pages/Home.jsx` | Carrega os links recentes e organiza a criação de links |
| `src/pages/Dashboard.jsx` | Coordena listagem paginada, filtros e ações de gerenciamento |
| `src/pages/LinkStats.jsx` | Histórico, comparação, canais e dispositivos |
| `src/pages/LegalPage.jsx` | Conteúdo das páginas de privacidade, termos e cookies |
| `src/components` | Elementos compartilhados, como cabeçalho, rodapé, modais e campos |
| `src/components/home` | Formulário de criação e lista de links recentes |
| `src/components/dashboard` | Resumo, filtros e tabela do dashboard |
| `src/lib/api.js` | Fachada única importada pelas telas para acessar a API |
| `src/lib/api` | Cliente HTTP, CSRF e operações separadas de autenticação e links |
| `src/hooks/useLinks.js` | Filtros, paginação, recarga e cancelamento da listagem |
| `src/hooks/useLinkStats.js` | Carregamento e cancelamento das estatísticas por link e período |
| `src/lib/linkUrls.js` | Montagem segura das URLs curtas e de QR Code |
| `src/styles` | CSS separado por base, layout, telas, modais e responsividade |

### Testes

| Local | Papel |
|---|---|
| `LinkPulse.Tests/Integration/LinkPulseWebFactory.cs` | Sobe PostgreSQL e Redis isolados e hospeda a API para os testes |
| `LinkApiIntegrationTests.cs` | Exercita autenticação, CRUD, RLS, analytics e privacidade |
| `ApiFuzzingTests.cs` | Envia entradas inválidas, Unicode e valores extremos |
| Demais arquivos `*Tests.cs` | Testam regras pequenas de forma isolada e rápida |

---

## Glossário

| Termo | Significado neste projeto |
|---|---|
| API | Interface HTTP usada pelo frontend para criar, consultar e administrar links |
| Controller | Classe ASP.NET Core que recebe uma requisição HTTP e monta sua resposta |
| Endpoint | Combinação de método e rota HTTP, como `POST /api/v1/links` |
| Injeção de dependência (DI) | Mecanismo que cria e fornece automaticamente serviços, repositórios e outras dependências |
| Scoped | Uma instância por escopo; normalmente uma por requisição HTTP ou por escopo criado por um worker |
| Singleton | Uma única instância compartilhada durante toda a execução do servidor |
| Transient | Uma nova instância sempre que o serviço é solicitado |
| DTO | Objeto usado somente para transportar dados entre HTTP, serviços e persistência |
| Model | Entidade principal persistida, como `Usuario`, `LinkEncurtado` ou `Clique` |
| Service/Gerenciador | Classe que aplica uma regra de negócio e coordena repositórios |
| Repository | Camada que prepara parâmetros e acessa as rotinas do banco |
| `DbSession` | Escopo de conexão que identifica o tipo de acesso, aplica o contexto RLS e executa consultas comuns |
| Dapper | Biblioteca leve usada para executar as procedures e mapear seus resultados |
| EF Core | Biblioteca usada para modelar o banco, criar migrations e executar health checks |
| Npgsql | Provedor .NET responsável pela comunicação com o PostgreSQL |
| Procedure | Rotina armazenada no PostgreSQL que concentra uma operação de leitura ou escrita |
| Migration | Alteração versionada que evolui tabelas, índices, policies e procedures |
| RLS | *Row-Level Security*; impede que uma sessão acesse dados pertencentes a outro proprietário |
| CSRF/antiforgery | Proteção que exige um token adicional nas operações que alteram dados |
| CORS | Política que define quais origens de frontend podem chamar a API pelo navegador |
| Cookie HttpOnly | Cookie de sessão inacessível ao JavaScript da página |
| Redis | Cache compartilhado que acelera a resolução dos redirecionamentos |
| Cache-aside | Estratégia que consulta o cache primeiro e recorre ao PostgreSQL quando o valor não existe |
| TTL | Tempo máximo de permanência de uma entrada no cache |
| Outbox | Registro durável em `CliquesPendentes` que evita perder cliques antes do processamento |
| Worker/Hosted Service | Processo em segundo plano que cria seu próprio escopo para consolidar cliques ou limpar analytics |
| Health check | Endpoint que informa se o processo e suas dependências estão saudáveis |
| OpenAPI | Descrição navegável dos endpoints, parâmetros e respostas da API |
| `DateTimeOffset` | Representação de data e hora normalizada em UTC nas operações persistidas |
| `ProblemDetails` | Formato padronizado usado pela API para respostas de erro |

---

## Licença

MIT — veja [LICENSE](LICENSE.txt) para detalhes.

---

<div align="center">
  Feito por <a href="https://github.com/Gabriel-Oliveira-Prado">Gabriel-Oliveira-Prado</a>
</div>
