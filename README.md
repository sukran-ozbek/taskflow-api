# TaskFlow API

[![CI](https://github.com/sukran-ozbek/taskflow-api/actions/workflows/ci.yml/badge.svg)](https://github.com/sukran-ozbek/taskflow-api/actions/workflows/ci.yml)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-336791)

**Live demo:** https://taskflow-api-demo.vercel.app · **API docs:** https://taskflow-api-demo.vercel.app/swagger

The demo page is a small HTML and JavaScript client in `src/TaskFlow.Api/wwwroot`, served by the API itself, so it calls the API from the same origin.

A small task management REST API built with **ASP.NET Core 8**, **EF Core** and **PostgreSQL**.
Users register, log in with a JWT, and manage their own projects and tasks with paging and filtering.

The point of the project is less the feature set and more the engineering around it:
a clean layered structure, **unit and integration tests**, and a **CI pipeline** that runs every test on every push.

## Features

- Register / log in with **JWT bearer tokens** (passwords hashed with PBKDF2)
- CRUD for **projects** and **tasks**, scoped to the signed-in user
- **Paging** on every list, **status filter** on tasks, **name search** on projects
- Request validation with **FluentValidation**
- **Global error handling** — every error is an RFC 7807 `ProblemDetails` response
- **Swagger UI** with a bearer-token "Authorize" button
- `/health` endpoint with a database check
- Runs with one command via **Docker Compose**

## Architecture

```
src/
  TaskFlow.Domain          Entities and enums. No dependencies.
  TaskFlow.Application     Use cases (services), DTOs, validators, repository interfaces.
  TaskFlow.Infrastructure  EF Core + PostgreSQL, repositories, migrations, JWT and password hashing.
  TaskFlow.Api             Controllers, auth setup, exception handling, Swagger.
tests/
  TaskFlow.UnitTests         Service-layer tests with in-memory fakes (no database).
  TaskFlow.IntegrationTests  Full HTTP tests against a real PostgreSQL in Docker (Testcontainers).
```

Dependencies point inwards: `Api → Infrastructure → Application → Domain`.
The Application layer only knows interfaces (`IProjectRepository`, `ITokenService`, `IClock`, ...),
which is what makes it testable without a database.

A few deliberate decisions:

| Decision | Why |
| --- | --- |
| Services + repository interfaces instead of MediatR/CQRS | Keeps a one-day project easy to read; the seams for testing are still there. |
| Another user's project returns **404**, not 403 | Doesn't reveal that the resource exists. |
| Same error for "unknown e-mail" and "wrong password" | Prevents user enumeration. |
| `IClock` abstraction | Timestamps can be asserted exactly in unit tests. |
| Enums stored as strings | Rows stay readable when you query the database directly. |
| Integration tests use real PostgreSQL, not the EF in-memory provider | Tests run the same SQL, constraints and migrations as production. |

## API

All endpoints except `auth` require `Authorization: Bearer <token>`.

| Method | Route | Description |
| --- | --- | --- |
| POST | `/api/auth/register` | Create an account, returns a token |
| POST | `/api/auth/login` | Log in, returns a token |
| GET | `/api/projects?page=1&pageSize=10&search=web` | List your projects |
| POST | `/api/projects` | Create a project |
| GET | `/api/projects/{id}` | Get a project (with task count) |
| PUT | `/api/projects/{id}` | Update a project |
| DELETE | `/api/projects/{id}` | Delete a project and its tasks |
| GET | `/api/projects/{id}/tasks?status=Todo&page=1&pageSize=10` | List tasks in a project |
| POST | `/api/projects/{id}/tasks` | Create a task |
| GET | `/api/projects/{id}/tasks/{taskId}` | Get a task |
| PUT | `/api/projects/{id}/tasks/{taskId}` | Update a task (title, status, priority, due date) |
| DELETE | `/api/projects/{id}/tasks/{taskId}` | Delete a task |
| GET | `/health` | Health check |

Task `status` is `Todo`, `InProgress` or `Done`; `priority` is `Low`, `Medium` or `High`.

<details>
<summary>Example: list response and validation error</summary>

```json
{
  "items": [
    {
      "id": "96b7a648-8cfa-4105-b427-23d7e8c5fe2a",
      "projectId": "6dca0b6e-e506-442e-9f62-4078958c68e2",
      "title": "Design homepage",
      "status": "Todo",
      "priority": "High",
      "dueDate": "2026-02-01",
      "createdAtUtc": "2026-12-24T00:49:26.524674Z"
    }
  ],
  "page": 1,
  "pageSize": 5,
  "totalCount": 1,
  "totalPages": 1,
  "hasNextPage": false
}
```

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "name": ["'Name' must not be empty."] }
}
```

</details>

## How to run

### With Docker (recommended)

```bash
docker compose up --build
```

Then open **http://localhost:8080/swagger**. The database schema is created automatically on startup.

To try the protected endpoints in Swagger:

1. Call `POST /api/auth/register` (e.g. password `Password123`) and copy `accessToken` from the response.
2. Click **Authorize**, paste the token, and call any `/api/projects` endpoint.

Or with curl:

```bash
curl -X POST http://localhost:8080/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"demo@example.com","displayName":"Demo","password":"Password123"}'

TOKEN=...   # accessToken from the response

curl -X POST http://localhost:8080/api/projects \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"name":"Website relaunch"}'
```

The compose file uses a local demo signing key. To use your own, copy `.env.example` to `.env` and set `JWT_SIGNING_KEY`.

### Locally with the .NET SDK

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and Docker for the database.

```bash
docker compose up -d db
dotnet run --project src/TaskFlow.Api
```

Swagger is at http://localhost:5274/swagger. In Development the app applies migrations on startup
and uses a development-only signing key from `appsettings.Development.json`.

## Tests

```bash
dotnet test
```

- **Unit tests** (`tests/TaskFlow.UnitTests`) cover the Application services: registration and login rules,
  ownership checks, validation, paging and status filtering. They use small hand-written fakes, so they run in milliseconds.
- **Integration tests** (`tests/TaskFlow.IntegrationTests`) start the real API with `WebApplicationFactory`
  and a throwaway **PostgreSQL container via Testcontainers**. They cover: register → login → call a protected endpoint,
  401 without a token, 400 `ProblemDetails` on invalid input, paging + status filtering, and that one user cannot read another user's project.
  Docker must be running.

## CI

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs on every push and pull request to `main`:
restore → build (Release) → all unit and integration tests (Docker is available on GitHub-hosted runners) → upload test results and coverage as an artifact.

## Database migrations

Migrations live in `src/TaskFlow.Infrastructure/Persistence/Migrations`. To add one:

```bash
dotnet tool restore
dotnet tool run dotnet-ef migrations add <Name> -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api -o Persistence/Migrations
```

## Out of scope (on purpose)

Role management, e-mail verification, refresh tokens and a frontend. The goal was a small, finished, well-tested API.

## Tech stack

ASP.NET Core 8 · EF Core 8 · PostgreSQL 16 · FluentValidation · JWT Bearer · Swashbuckle ·
xUnit · FluentAssertions · Testcontainers · Docker Compose · GitHub Actions
