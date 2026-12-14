# Helpdesk Admin

A full-stack support back office built with **Angular 21**, **ASP.NET Core 9** and **SQL Server**. It covers JWT authentication with roles, a KPI dashboard, server-side tables, and CI and Docker setup.

> Demo project with fictional data, built by Marcel Espinoza as a portfolio piece. "Acme Support", its customers, agents and tickets are all invented.

## Screenshots

| Dashboard | Dashboard (dark mode) |
|---|---|
| ![Dashboard with KPI cards and charts](docs/screenshots/dashboard.png) | ![Dashboard in dark mode](docs/screenshots/dashboard-dark.png) |
| **Tickets** (filtered by status) | **New ticket dialog** (validation) |
| ![Ticket list with filters](docs/screenshots/tickets.png) | ![New ticket dialog with validation messages](docs/screenshots/ticket-form.png) |
| **Ticket detail** (activity timeline) | **Customer detail** |
| ![Ticket detail with activity timeline](docs/screenshots/ticket-detail.png) | ![Customer detail with their tickets](docs/screenshots/customer-detail.png) |
| **Customers** | **Users** (Admin only) |
| ![Customer list](docs/screenshots/customers.png) | ![User administration](docs/screenshots/users.png) |
| **Sign in** (demo accounts) | **Mobile** |
| ![Sign-in page](docs/screenshots/login.png) | <img src="docs/screenshots/mobile.png" alt="Tickets page on a phone" width="260"> |

## Features

- **Authentication and roles**: JWT login with two roles, *Admin* and *Agent*. Route guards and an HTTP interceptor attach the token and handle expired sessions. Admin-only pages are hidden from agents and enforced by the API.
- **Dashboard**:
  - KPIs: open tickets, in progress, resolved in the last 7 days, average resolution time and SLA breaches.
  - Charts: tickets created per day (line), tickets by priority (doughnut) and tickets by agent (stacked bar).
- **Tickets**:
  - Server-side pagination, sorting, text search and filters for status, priority and assignee. Filters live in the URL, so they can be shared.
  - Create and edit in a dialog with validation and a customer autocomplete.
  - Change status and assignee, and see a comment timeline.
- **Customers**: searchable, sortable list and a detail page showing each customer's tickets.
- **Users (Admin only)**: create users, activate and deactivate them, change roles. The API also blocks admins from locking themselves out.
- **SLA tracking**: each priority has a resolution target (Urgent 8h, High 24h, Medium 72h, Low 120h). Overdue tickets are flagged everywhere.
- **UX**:
  - Material 3 theme with a persisted dark mode toggle and a responsive layout (the sidenav collapses on small screens).
  - Loading, empty and error states, and friendly error messages built from RFC 7807 `ProblemDetails`.

## Tech stack

| Layer | Technologies |
|-------|--------------|
| Frontend | Angular 21 (standalone components, signals, `rxResource`, new control flow, zoneless), Angular Material 3, Chart.js via ng2-charts, Vitest + jsdom |
| Backend | ASP.NET Core 9 Web API (C# 13), EF Core 9 (SQL Server), JWT bearer auth with role policies, ASP.NET Core Identity `PasswordHasher`, ProblemDetails, Swagger, health checks |
| Data | SQL Server / LocalDB, EF Core migrations, Bogus-generated demo data (Development only) |
| Tests | xUnit, `WebApplicationFactory` integration tests on SQLite in-memory, Angular unit tests with Vitest |
| DevOps | Dockerfiles (API + nginx), Docker Compose with SQL Server, GitHub Actions CI |

## Architecture

```text
Angular SPA ──HTTP/JSON + JWT──▶ ASP.NET Core API ──EF Core──▶ SQL Server
 (src/web)                        (src/Api)
```

- **API**: organized by feature (`Features/Tickets`, `Features/Dashboard`, ...).
  - Each feature has a thin controller, a service and request/response records.
  - Cross-cutting concerns live in `Infrastructure`: persistence, security, error mapping, query helpers and seeding.
  - Domain rules such as SLA due dates, breaches and ticket state transitions are plain classes, so they are easy to unit test.
- **Web**:
  - `core` holds the typed API services, auth (service, guards, interceptor) and UI helpers.
  - `features` holds the lazy-loaded pages.
  - `shared` holds small presentational components.
  - State uses signals, and data loading uses `rxResource`.
- **Security**:
  - Every endpoint requires authentication unless it is marked anonymous; user management requires the `AdminOnly` policy.
  - The JWT signing key comes from configuration (`Jwt__Key`). In Development only, a random key is generated when none is configured.

## Run locally

Prerequisites: .NET SDK 9+ (with the ASP.NET Core 9 runtime), Node.js 24, and SQL Server LocalDB (or any SQL Server instance).

1. **API** (http://localhost:5080, Swagger at `/swagger`):

   ```powershell
   dotnet run --project src/Api --launch-profile http
   ```

   In Development the API applies migrations on startup and seeds the demo data: 6 users, 40 customers and 300 tickets spread over the last 60 days. The default connection string is in `src/Api/appsettings.Development.json`:

   ```text
   Server=(localdb)\MSSQLLocalDB;Database=HelpdeskAdminDemo;Trusted_Connection=True;TrustServerCertificate=True
   ```

   To use another server, override it with the `ConnectionStrings__Helpdesk` environment variable.

2. **Web** (http://localhost:4200):

   ```powershell
   cd src/web
   npm ci
   npm start
   ```

   If your network blocks the public npm registry, point npm at your mirror for the install, for example `$env:npm_config_registry = "https://your-mirror/"`.

## Run with Docker Compose

```powershell
Copy-Item .env.example .env   # then edit both values
docker compose up --build
```

| Service | URL |
|---------|-----|
| Web (nginx, proxies `/api` to the API) | http://localhost:8080 |
| API + Swagger | http://localhost:5080/swagger |
| SQL Server | internal only (`db:1433`) |

The compose file runs the API with `ASPNETCORE_ENVIRONMENT=Development` so that the demo data and Swagger are enabled. Use `Production` and your own secrets for anything beyond a local demo.

## Demo accounts (Development only)

These accounts are created by the Development seeder only. They are never created in other environments.

| Role | Email | Password |
|------|-------|----------|
| Admin | `admin@demo.local` | `Demo123!` |
| Agent | `agent@demo.local` | `Demo123!` |

The login page also has one-click buttons for both accounts. Other seeded agents use the same password; one of them is inactive, to show the deactivation flow.

## Tests

```powershell
dotnet test                              # API: unit + integration tests (SQLite in-memory, no SQL Server needed)
cd src/web; npm test -- --watch=false    # Web: Vitest + jsdom, no browser needed
```

- **API unit tests**: SLA policy, ticket state transitions and dashboard KPI calculations.
- **API integration tests** (`WebApplicationFactory`):
  - Login and token validation.
  - Role authorization: an agent gets `403` on `/api/users`.
  - Ticket paging, filtering, sorting and search.
  - Dashboard numbers against a known dataset.
  - Ticket commands and user management rules.
- **Web**: auth service, route guards, HTTP interceptor and the login page component.

## Project structure

```text
.
├── src/
│   ├── Api/                     ASP.NET Core 9 Web API
│   │   ├── Domain/              entities, enums, SLA policy
│   │   ├── Features/            Auth, Dashboard, Tickets, Customers, Users
│   │   └── Infrastructure/      persistence + migrations, security, errors, seeding
│   └── web/                     Angular 21 app
│       └── src/app/
│           ├── core/            API services, auth, models, UI helpers
│           ├── features/        lazy-loaded pages and dialogs
│           ├── layout/          app shell (toolbar + sidenav)
│           └── shared/          chips, empty and error states
├── tests/HelpdeskAdmin.Api.Tests/   xUnit unit + integration tests
├── .github/workflows/ci.yml     build and test pipeline
├── docker-compose.yml           SQL Server + API + web
└── HelpdeskAdminDemo.sln
```

## Notes

- .NET 9 is an STS release. Retargeting to .NET 10 only requires changing `TargetFramework` in `Directory.Build.props` and the package versions in `Directory.Packages.props`.
- `nuget.config` and `src/web/.npmrc` pin the public package sources, so restores do not depend on machine-wide feeds.
