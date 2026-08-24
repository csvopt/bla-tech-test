# Task Manager

A small full-stack task management application built for the Ballast Lane .NET technical exercise. Authenticated users can register, sign in, and manage only their own tasks through an Angular frontend backed by an ASP.NET Core REST API.

## User story

> As an authenticated user, I want to create, view, update and delete my own tasks, including their status and due date, so that I can organize my work securely without accessing tasks from other users.

### Acceptance criteria

- A visitor can register with a name, email, and password and can then log in.
- An unauthenticated visitor cannot access task routes or protected API endpoints.
- An authenticated user can list, create, edit, and delete tasks.
- Required fields, lengths, email format, password length, and status values are validated.
- A newly created task cannot have a due date in the past.
- A user can access only tasks associated with their authenticated identity.
- Missing tasks and tasks owned by another user both return `404 Not Found`.
- The frontend remains usable on desktop and mobile screen sizes and exposes loading, empty, validation, and error states.

## Main features

- User registration and login with securely hashed passwords
- JWT bearer authentication and protected routes
- User-scoped task CRUD with title, description, status, and optional due date
- Task statuses: `Pending`, `InProgress`, and `Completed`
- Responsive Angular interface with create/edit forms and delete confirmation
- PostgreSQL database with EF Core migrations and development seed data
- Swagger/OpenAPI with bearer-token support
- Automated tests across Domain, Application, Infrastructure, API, and frontend behavior

## Architecture

The backend follows Clean Architecture with dependencies pointing inward:

```text
TaskManager.Api ───────────────┐
                              ├──> TaskManager.Application ──> TaskManager.Domain
TaskManager.Infrastructure ────┘
```

- **Domain** contains `User`, `TaskItem`, task status, and invariants that must always hold.
- **Application** contains DTOs, use-case validation, application services, result types, and repository/token interfaces.
- **Infrastructure** contains EF Core, PostgreSQL access, repository implementations, migrations, JWT creation, and demo seeding.
- **API** contains controllers, authentication configuration, current-user claim access, Swagger, and HTTP response mapping.

The Angular application is organized into:

- `core`: authentication state, route guards, and HTTP interception
- `features/auth`: login and registration
- `features/tasks`: task models, API service, list page, and task form
- `shared`: small cross-feature utilities such as API error parsing

## Repository structure

```text
bla-tech-test/
├── backend/
│   ├── TaskManager.Domain/
│   ├── TaskManager.Application/
│   ├── TaskManager.Infrastructure/
│   ├── TaskManager.Api/
│   └── tests/
├── frontend/
├── docs/
│   ├── genai-development.md
│   └── presentation-notes.md
└── compose.yaml
```

## Technologies

- .NET 10 and ASP.NET Core Web API
- Entity Framework Core 10 and Npgsql
- PostgreSQL 18
- JWT bearer authentication and ASP.NET Core `PasswordHasher<TUser>`
- xUnit
- Angular 22, TypeScript, RxJS, signals, reactive forms, and Vitest
- Docker Compose

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- A Node.js version supported by Angular 22 (Node 22.22.3+ or Node 24.15+)
- [pnpm](https://pnpm.io/) 11

## Run locally

Run commands from the repository root unless noted otherwise.

### 1. Start PostgreSQL

```bash
docker compose up -d
```

The database is exposed on `localhost:5432`. The backend applies EF Core migrations and development seed data when it starts.

### 2. Start the backend

```bash
cd backend
dotnet restore BallastLaneTechTest-Backend.slnx --configfile NuGet.Config
dotnet run --project TaskManager.Api --launch-profile http
```

The API runs at `http://localhost:5237`. Swagger opens automatically and is also available at:

```text
http://localhost:5237/swagger
```

To call protected endpoints in Swagger, log in through `POST /api/auth/login`, copy the returned `token`, select **Authorize**, and paste the token.

### 3. Start the frontend

In another terminal:

```bash
cd frontend
pnpm install
pnpm start
```

Open `http://localhost:4200`. The development proxy forwards `/api` requests to the backend at `http://localhost:5237`.

> On Windows, keep the repository in a path without `#`, because Vite may otherwise fail to resolve dependencies. The current recommended location is `C:\Projects\bla-tech-test`.

## Demo credentials

Development startup creates the following demo user and several tasks:

```text
Email: demo@taskmanager.local
Password: Demo123!
```

Demo configuration is isolated in `appsettings.Development.json` and must not be used as production configuration.

## Tests and builds

### Backend

```bash
cd backend
dotnet test BallastLaneTechTest-Backend.slnx --configfile NuGet.Config
dotnet build BallastLaneTechTest-Backend.slnx --no-restore
```

### Frontend

```bash
cd frontend
pnpm test
pnpm build
```

## Important design decisions

- A focused `ITaskRepository` and `IUserRepository` were used instead of a generic repository because the application needs only a small set of explicit persistence operations.
- Application Services coordinate use cases. CQRS, MediatR, handler-per-operation, and a Unit of Work abstraction would add ceremony without providing useful value at this size.
- Controllers remain thin and translate application `Result` values into HTTP responses. The Application layer has no dependency on HTTP status codes.
- DTOs cross the API boundary; domain entities are not returned directly.
- EF Core's `DbContext` already supplies change tracking and transaction coordination, so no additional Unit of Work wrapper was added.
- Angular services and signals provide sufficient state management; NgRx would be disproportionate for this application.

## Authentication, authorization, and ownership

Passwords are hashed using ASP.NET Core password-hashing utilities and are never returned by the API. Successful login returns a signed JWT containing the user's `NameIdentifier` claim. The Angular interceptor automatically attaches this token to API requests, and the route guard protects authenticated pages.

The frontend never sends a `UserId`. Task ownership is derived from the validated JWT claim. Repository lookups include both task ID and user ID, and the database enforces a real `Tasks.UserId` foreign key. Requests for missing or foreign-owned tasks both return `404`, avoiding disclosure of another user's resources. Client-side guards improve user experience but are not treated as a security boundary.

## Validation

- **Domain:** invariants that must always hold, such as valid identity, required title, and valid status.
- **Application:** request shape, required values, lengths, email/password rules, use-case checks, ownership, and new-task due dates.
- **Infrastructure:** database constraints, unique email index, and the user/task foreign key.
- **Frontend:** immediate form feedback for usability; the backend remains authoritative.

## Trade-offs

- JWTs are stored in browser `localStorage`, which is simple for the exercise but requires strong XSS protections.
- Access tokens have no refresh-token flow; users sign in again after expiry.
- Migrations run during application startup for local convenience. Production deployment would normally apply them as a controlled release step.
- Development uses a proxy instead of a backend CORS policy. Separate production origins would require a reverse proxy or a restricted CORS configuration.
- The frontend uses a small signal-backed service rather than a larger state-management library.

## Before production

- Move signing keys and database credentials to a managed secrets store.
- Add refresh-token rotation or a secure server-managed session strategy.
- Add rate limiting, account lockout, stronger password policy, email verification, and password recovery.
- Apply migrations through the deployment pipeline and add health checks and observability.
- Configure HTTPS, restrictive CORS/CSP headers, structured logging, and centralized error monitoring.
- Add end-to-end browser tests, accessibility testing, and broader security testing.
- Add pagination/filtering if task volumes grow.

## GenAI and presentation

- [GenAI development notes](docs/genai-development.md)
- [Presentation notes](docs/presentation-notes.md)
