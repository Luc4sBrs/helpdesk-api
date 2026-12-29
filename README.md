# HelpDesk API

API REST para gerenciamento de chamados de suporte técnico (ASP.NET Core Web API).

## Status do projeto

- [x] Fase 1 — Estrutura inicial (solução, projeto, pastas, modelos e relacionamentos)
- [x] Fase 2 — Banco de dados (PostgreSQL + EF Core, DbContext e migration inicial)
- [x] Fase 3 — CRUD de chamados
- [x] Fase 4 — Usuários e autenticação (JWT)
- [x] Fase 5 — Comentários e regras de negócio
- [x] Fase 6 — Finalização (erros RFC 7807, testes automatizados, Swagger, Docker e documentação)

## Estrutura

```text
HelpDesk/
  src/
    HelpDesk.Api/
      Controllers/
      Services/
      DTOs/
      Models/
        Enums/
      Data/
      Interfaces/
      Middleware/
      Settings/
  tests/
    HelpDesk.Api.Tests/
```

## Modelos (Fase 1)

- **User**: `Id`, `Name`, `Email`, `PasswordHash`, `Role` (`User`/`Admin`)
- **Ticket**: `Id`, `Title`, `Description`, `Priority` (`Low`/`Medium`/`High`), `Status` (`Open`/`InProgress`/`Resolved`/`Closed`), `CreatedAt`, `UserId`
- **Comment**: `Id`, `Content`, `CreatedAt`, `TicketId`, `UserId`

Relacionamentos: um usuário possui vários chamados e comentários; um chamado pertence a um usuário e possui vários comentários; um comentário pertence a um usuário e a um chamado.

## Deploy (outras plataformas)

> A Vercel não executa APIs ASP.NET Core. Use uma plataforma com suporte a Docker/.NET.

### Render (recomendado)
1. Acesse https://render.com e conecte sua conta do GitHub.
2. **New +** → **Blueprint** e selecione o repositório `Luc4sBrs/helpdesk-api` (usa o `render.yaml`, que cria o banco PostgreSQL, configura `ConnectionStrings__DefaultConnection`, gera `Jwt__Key` e aplica as migrations no startup).
3. Deploy em um clique: https://render.com/deploy?repo=https://github.com/Luc4sBrs/helpdesk-api
4. Ou **New +** → **Web Service** → selecione o repo → Runtime: **Docker** → Create (nesse caso configure manualmente as variáveis de ambiente acima).

Em produção, **sempre sobrescreva `Jwt__Key`** (mínimo 32 bytes) e a connection string via variáveis de ambiente; o valor em `appsettings.json` é apenas para desenvolvimento.

### Railway
1. Acesse https://railway.app → **New Project** → **Deploy from GitHub repo**.
2. Selecione `Luc4sBrs/helpdesk-api` (o `Dockerfile` será detectado automaticamente).

### Fly.io
```bash
fly launch --name helpdesk-api --no-deploy
fly deploy
```

## Banco de dados (Fase 2)

Configurado com **Entity Framework Core** e **PostgreSQL** (`Npgsql.EntityFrameworkCore.PostgreSQL`).

- `Data/HelpDeskDbContext.cs` + `Data/Configurations/*`: mapeamento, chaves, índices e relacionamentos
  - `Users.Email` único
  - `User -> Tickets` (1:N, cascade)
  - `Ticket -> Comments` (1:N, cascade)
  - `User -> Comments` (1:N, restrict)
  - Enums persistidos como texto (`User`, `Admin`; `Low`, `Medium`, `High`; `Open`, `InProgress`, `Resolved`, `Closed`)
- Connection string em `appsettings.json` (`ConnectionStrings:DefaultConnection`), sobrescrevível via variável de ambiente `ConnectionStrings__DefaultConnection`
- Migrations: `20261229152806_InitialCreate.cs` e `20261229153613_AddUserIsActive.cs` (campo `IsActive` para desativação de usuários)

Para criar o banco e aplicar as migrations:

```bash
dotnet tool restore
dotnet ef database update --project src/HelpDesk.Api/HelpDesk.Api.csproj --startup-project src/HelpDesk.Api/HelpDesk.Api.csproj
```

## Autenticação e usuários (Fase 4)

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | Público | Cadastra usuário (`User` por padrão; `Admin` só via Admin autenticado) |
| POST | `/api/auth/login` | Público | Retorna `accessToken` JWT, expiração e dados do usuário |
| GET | `/api/users` | Admin | Lista todos os usuários |
| GET | `/api/users/{id}` | Admin ou próprio usuário | Consulta por ID |
| PUT | `/api/users/{id}` | Admin ou próprio usuário | Atualiza nome, e-mail, senha (opcional) e perfil (somente Admin) |
| PATCH | `/api/users/{id}/deactivate` | Admin | Desativa usuário (não permite desativar a própria conta) |

Senhas são protegidas com PBKDF2/SHA256 (salt aleatório, 100.000 iterações). O JWT usa HMAC-SHA256 com `Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key` e `Jwt:ExpirationMinutes` configurados em `appsettings.json` — **substitua `Jwt:Key` em produção** (mínimo 32 bytes) pela variável de ambiente `Jwt__Key`. No Swagger, use o botão **Authorize** e informe `Bearer <token>`.

Todos os endpoints `/api/tickets` e `/api/users` exigem `Authorization: Bearer <token>` (o contexto de header da Fase 3 foi removido).

## Comentários (Fase 5)

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| GET | `/api/tickets/{ticketId}/comments` | Admin ou dono do chamado | Lista comentários ordenados por data |
| POST | `/api/tickets/{ticketId}/comments` | Admin ou dono do chamado | Adiciona comentário (`author` = usuário do JWT) |

Regras aplicadas no `CommentService`: conteúdo obrigatório, chamado existente, permissão de acesso, bloqueio de comentários em chamados com status `Closed` (`409 Conflict`) e verificação de usuário ativo via `IUserStatusGuard` (também aplicada aos chamados).

## Endpoints de chamados (Fase 3)

| Método | Rota | Descrição |
| --- | --- | --- |
| GET | `/api/tickets` | Lista com filtros `priority`, `status`, `userId`, `fromDate`, `toDate`, `highPriorityOnly` |
| GET | `/api/tickets/open-count` | Quantidade de chamados com status `Open` |
| GET | `/api/tickets/{id}` | Consulta por ID |
| POST | `/api/tickets` | Cria chamado (título, descrição e prioridade obrigatórios) |
| PUT | `/api/tickets/{id}` | Atualiza título, descrição e prioridade |
| PATCH | `/api/tickets/{id}/status` | Altera status |
| PATCH | `/api/tickets/{id}/archive` | Arquiva (`Closed`) |
| DELETE | `/api/tickets/{id}` | Exclui (somente Admin) |

Usuários comuns só acessam/alteram seus próprios chamados; administradores veem todos, filtram por usuário/período e podem excluir. Chamados de prioridade `High` aparecem primeiro na listagem e são marcados com `isHighPriority: true`.

## Tratamento global de erros e documentação (Fase 6)

Todas as respostas de erro usam **RFC 7807 `ProblemDetails`** com `Content-Type: application/problem+json`:

```json
{
  "type": "https://httpstatuses.io/404",
  "title": "Not Found",
  "status": 404,
  "detail": "Chamado ... não encontrado.",
  "instance": "/api/tickets/...",
  "traceId": "..."
}
```

- `Middleware/ExceptionHandlingMiddleware.cs`: mapeia exceções de domínio (`UnauthorizedException` → 401, `ForbiddenException` → 403, `NotFoundException` → 404, `ConflictException` → 409, `ValidationException` → 400) e erros inesperados → 500 (logados com detalhes, sem vazar stack trace ao cliente).
- Eventos JWT (`OnChallenge`/`OnForbidden`) e validação de modelo (`[ApiController]`) também retornam `ProblemDetails`.
- Swagger com comentários XML de todos os endpoints e esquema de segurança Bearer: `http://localhost:5080/swagger` (também habilitado em produção).
- `ApplyMigrationsOnStartup=true` aplica as migrations automaticamente ao subir a aplicação (ativado no `docker-compose.yml` e no `render.yaml`).

### Testes automatizados

```bash
dotnet test HelpDesk.sln
```

Suite xUnit com **31 testes** (unitários de serviços/hashing/JWT e integração HTTP via `WebApplicationFactory` com EF Core InMemory), cobrindo regras de negócio, permissões, validações, formato `ProblemDetails` e o fluxo completo de chamado + comentário + encerramento.

### Execução local (com .NET 8 SDK e PostgreSQL)

```bash
dotnet restore
dotnet ef database update --project src/HelpDesk.Api/HelpDesk.Api.csproj --startup-project src/HelpDesk.Api/HelpDesk.Api.csproj
dotnet run --project src/HelpDesk.Api/HelpDesk.Api.csproj
```

Ou suba API + PostgreSQL juntos com Docker:

```bash
docker compose up --build
```

API em `http://localhost:8080`, Swagger em `http://localhost:8080/swagger`.

### Primeiro usuário Admin

Não existe Admin pré-cadastrado. Cadastre-se normalmente via `POST /api/auth/register`, promova a conta no banco e faça login novamente para obter um token com perfil `Admin`:

```sql
UPDATE "Users" SET "Role" = 'Admin' WHERE "Email" = 'seu@email.com';
```
