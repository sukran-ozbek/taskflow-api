# TaskFlow API

## Goal
A small, production-quality portfolio project built in one day: a task management REST API
whose main purpose is to show unit tests, integration tests and CI.
Scope is fixed; anything in "Out of scope" must not be built.

## Stack
- ASP.NET Core 8 (controllers), EF Core 8, PostgreSQL 16 (Npgsql)
- JWT bearer auth, FluentValidation, ProblemDetails for errors, Swagger
- xUnit + FluentAssertions (unit), WebApplicationFactory + Testcontainers (integration)
- GitHub Actions, Docker Compose
- Layers: Api, Application, Domain, Infrastructure (light Clean Architecture)

## Conventions
- Code, comments, commit messages and README in English.
- Small, focused commits using Conventional Commits (feat:, fix:, test:, docs:, ci:, chore:).
- No secrets in the repo. Use user-secrets / .env (with a committed .env.example).
- Prefer clarity over cleverness; explain non-obvious decisions in short comments.
- Application layer depends only on Domain and interfaces; EF Core stays in Infrastructure.
- Resources owned by another user return 404.

## Workflow rules
- Before writing code for a step, state the plan in 3-5 bullets.
- After each step: build, run tests, fix failures, then summarise what changed.
- Never disable or skip a failing test to make the build green.
- Ask before adding a new package.

## Commands
- Build: `dotnet build`
- Test: `dotnet test` (integration tests need Docker running)
- Run: `docker compose up --build` → http://localhost:8080/swagger
- Run locally: `docker compose up -d db` then `dotnet run --project src/TaskFlow.Api`
- New migration: `dotnet tool run dotnet-ef migrations add <Name> -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api -o Persistence/Migrations`

## Out of scope
- Role management
- E-mail verification
- Refresh tokens
- Frontend
