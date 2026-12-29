# HelpDesk API

API REST para gerenciamento de chamados de suporte técnico (ASP.NET Core Web API).

## Status do projeto

- [x] Fase 1 — Estrutura inicial (solução, projeto, pastas, modelos e relacionamentos)
- [x] Fase 2 — Banco de dados (PostgreSQL + EF Core, DbContext e migration inicial)
- [x] Fase 3 — CRUD de chamados
- [ ] Fase 4 — Usuários e autenticação (JWT)
- [ ] Fase 5 — Comentários e regras de negócio
- [ ] Fase 6 — Finalização (erros, testes, Swagger, documentação)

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
2. **New +** → **Blueprint** e selecione o repositório `Luc4sBrs/helpdesk-api` (usa o `render.yaml`).
3. Ou **New +** → **Web Service** → selecione o repo → Runtime: **Docker** → Create.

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
- Migration inicial: `Data/Migrations/20261229152806_InitialCreate.cs`

Para criar o banco e aplicar as migrations:

```bash
dotnet tool restore
dotnet ef database update --project src/HelpDesk.Api/HelpDesk.Api.csproj --startup-project src/HelpDesk.Api/HelpDesk.Api.csproj
```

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

Até a Fase 4 (JWT), o contexto do usuário é lido dos headers `X-User-Id` (Guid) e `X-User-Role` (`User` ou `Admin`). Usuários comuns só acessam/alteram seus próprios chamados; administrators veem todos, filtram por usuário/período e podem excluir. Chamados de prioridade `High` aparecem primeiro na listagem e são marcados com `isHighPriority: true`.

## Execução local (com .NET 8 SDK)

```bash
dotnet restore
dotnet run --project src/HelpDesk.Api/HelpDesk.Api.csproj
```

Swagger: `http://localhost:5080/swagger`
