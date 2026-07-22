# ChatApp Agent Guide

## Repository layout

- `src/ChatApp.Domain`: entities, enums, and domain invariants.
- `src/ChatApp.Application`: FastEndpoints commands/queries and application services.
- `src/ChatApp.Infrastructure`: EF Core/PostgreSQL, migrations, seed data, files, and password hashing.
- `src/ChatApp.WebApi`: FastEndpoints HTTP API, cookie authentication, middleware, OpenAPI, and SignalR.
- `web`: React 19/Vite frontend using shadcn/ui.
- `tests`: domain, application, and API test projects.

Keep system roles (`Role`/`UserRole`) separate from per-conversation roles
(`ConversationRole`). Authorization that protects business operations belongs in
the application layer; HTTP role requirements are an additional boundary, not the
only permission check.

## Setup and run

Requirements: .NET SDK 10, PostgreSQL, Node.js, and pnpm.

```bash
dotnet restore ChatApp.sln
cd web
pnpm install
cd ..
```

Configure `ConnectionStrings:Database` through user secrets, environment variables,
or a local ignored appsettings file. Apply migrations explicitly when needed:

```bash
dotnet ef database update \
  --project src/ChatApp.Infrastructure \
  --startup-project src/ChatApp.WebApi
```

Run the backend at `http://localhost:5062`:

```bash
dotnet run --project src/ChatApp.WebApi
```

Run the frontend with HMR in a second terminal:

```bash
cd web
pnpm dev
```

To serve a production frontend build from ASP.NET Core:

```bash
cd web
pnpm build
cd ..
dotnet run --project src/ChatApp.WebApi
```

Development startup applies migrations and seeds demo users. The system Admin is
`admin@chatapp.local`; its password comes from `DemoData:Password` and defaults to
`ChatApp123!`.

## Verification

Run focused checks while developing:

```bash
dotnet build ChatApp.sln
dotnet test ChatApp.sln
dotnet format ChatApp.sln --verify-no-changes --no-restore

cd web
pnpm typecheck
pnpm doctor
pnpm lint:oxlint
pnpm lint
pnpm test
pnpm build
```

Run the required full-stack verification before handing work off:

```bash
bash scripts/verify_full_stack.sh
```

## Implementation conventions

- Follow the existing FastEndpoints + command/query style; do not introduce MVC controllers.
- Keep API DTOs as documented `sealed record` types and use `DateTimeOffset` for timestamps.
- Include and forward `CancellationToken` for async API and persistence calls.
- Add OpenAPI summaries/status codes and update `src/ChatApp.WebApi/ChatApp.WebApi.http` for API changes.
- Add EF Core migrations for schema changes; never edit an already-deployed migration unless it was created by the current change.
- Preserve RFC 7807 error handling through the global exception handler.
- React components must not call `useEffect` directly; use the repository's approved alternatives.
