# Presentation notes

These notes are a screen-sharing guide rather than a script. Keep the demonstration moving and explain decisions in your own words.

## 1. Introduction and user story

- Briefly introduce the project as a full-stack task manager built for the .NET exercise.
- State the user story:
  - “As an authenticated user, I want to create, view, update and delete my own tasks, including their status and due date, so that I can organize my work securely without accessing tasks from other users.”
- Mention the main acceptance criteria: authentication, CRUD, validation, ownership, and responsive behavior.
- Explain that the implementation favors clarity and testability without adding patterns that the application does not need.

## 2. Quick live demo

- Start from the Angular login page.
- Point out the development demo credentials.
- Log in and show the seeded tasks.
- Create a task with a future due date.
- Edit its title/status and show the updated card.
- Delete it and show the confirmation step.
- Optionally log out and show that `/tasks` redirects to login.
- Open Swagger and show the registration/login endpoints and protected task endpoints.
- If time permits, demonstrate that an unauthenticated protected request returns `401`.

## 3. Architecture

- Open the root README architecture section and solution structure.
- Explain the dependency direction:
  - Domain has no external application dependencies.
  - Application depends on Domain.
  - Infrastructure implements Application interfaces.
  - API composes the application and translates HTTP concerns.
- Point out that DTOs, not entities, cross the API boundary.
- Mention that the frontend is a separate client and the backend remains the security authority.

## 4. Backend design decisions

- Show `TaskService`, `ITaskRepository`, and `TasksController` together.
- Explain why the repository contract is task-specific.
- Explain that one Application Service groups the small number of related use cases.
- Show how controllers stay thin.
- Show the Result Pattern and explain that Application has no HTTP-status dependency.
- Mention async calls and `CancellationToken` propagation.

## 5. Authentication, authorization, and ownership

- Show registration and login in `AuthenticationService`.
- Explain that `PasswordHasher<User>` hashes and verifies passwords; plaintext passwords are never stored.
- Show JWT generation and the `NameIdentifier` claim.
- Show `CurrentUser` parsing the claim as a `Guid`.
- Emphasize that task requests never contain `UserId`.
- Show the repository query filtering by both task ID and user ID.
- Explain that missing and foreign tasks both return `404` to avoid leaking resource existence.
- Mention the unique normalized-email index and real task/user foreign key.

## 6. Validation responsibilities

- Domain protects invariants that must always hold.
- Application validates request fields and use-case rules.
- Demonstrate the rule that a new task cannot have a past due date.
- Infrastructure/database constraints enforce unique email and referential integrity.
- Angular validation gives immediate feedback, but it is not trusted for security or correctness.
- Mention `TimeProvider` as the way due-date tests avoid depending on the wall clock.

## 7. Database, migrations, and Docker

- Show `compose.yaml` and the PostgreSQL service/health check.
- Show the initial migration:
  - `Users` and `Tasks`
  - primary keys
  - unique email index
  - task owner index and foreign key
- Explain that migrations replace `EnsureCreated` in the running application.
- Mention that startup migration and seeding are convenient for the exercise; production would apply migrations through deployment automation.
- Point out that demo credentials live only in development configuration.

## 8. Angular frontend architecture

- Show `core`, `features`, and `shared` under `src/app`.
- `core`: authentication state, JWT interceptor, and route guard.
- `features/auth`: login and registration pages.
- `features/tasks`: models, HTTP service, task list, and reusable task form.
- `shared`: API error parsing.
- Explain standalone components, lazy-loaded routes, reactive forms, and built-in control flow.
- Signals hold small synchronous UI state; RxJS represents HTTP operations.
- Explain why NgRx is unnecessary for this state size.
- Mention that the development proxy avoids changing the backend solely for local CORS.

## 9. Testing strategy

- Explain the testing pyramid rather than only quoting a test count.
- Domain tests cover entity invariants.
- Application tests cover task rules, ownership outcomes, registration, duplicate email, and login.
- Infrastructure tests cover repository scoping and JWT validation.
- API tests execute registration/login and send real JWTs through the HTTP pipeline.
- Highlight the complete register/login → JWT → create task → retrieve task test.
- Frontend tests cover form validation, authentication state, bearer interception, route protection, and task API paths.
- Explain that tests were run together with production builds and Docker verification.

## 10. GenAI usage and manual code review

- Open `docs/genai-development.md`.
- Explain that the prompt requested architecture review before implementation.
- Mention the suggestions you rejected: generic repository, CQRS/MediatR, and Unit of Work.
- Describe your manual readability review and request for more explicit code.
- Explain that you found missing due-date validation.
- Explain that you identified incomplete authentication despite existing JWT validation.
- Mention the move to persisted users, real foreign keys, real JWT integration tests, PostgreSQL, migrations, and frontend contract review.
- Emphasize that AI accelerated implementation, while you evaluated requirements, trade-offs, tests, and runtime behavior.

## 11. Trade-offs and production improvements

- Local storage is simple for the exercise but increases the importance of XSS protection.
- There is no refresh-token flow, account lockout, verification, or password reset.
- Production secrets would move to a managed secret store.
- Production migrations would run as a deployment step.
- Add rate limiting, observability, health endpoints, structured logs, and security headers.
- Add end-to-end tests and an accessibility/security audit.
- Add pagination and filtering only when task volume or requirements justify them.
- Use restricted CORS or a reverse proxy if frontend/backend are deployed on different origins.

## 12. Questions

- Pause screen sharing on the architecture or README so useful context remains visible.
- Answer with the application requirement first, then the chosen design, then its trade-off.
- If you would make a different production choice, say so directly and explain why the exercise version stays simpler.

## Likely technical questions

### Why Clean Architecture?

It keeps business workflows independent from ASP.NET Core and EF Core, makes dependency direction explicit, and allows use-case testing without a database or web server.

### Why four projects for a small CRUD?

The exercise explicitly evaluates Clean Architecture. Four projects make the boundaries enforceable by the compiler. Inside each project, I kept the number of abstractions small.

### Why no CQRS or MediatR?

There are only a few straightforward operations and no different read/write models. Adding handlers and a mediator would increase navigation and ceremony without solving a current problem.

### Why a specific repository instead of a generic repository?

The use cases need ownership-aware queries. A focused contract makes those operations explicit, while a generic CRUD interface would either leak query details or still require custom methods.

### Why an Application Service?

It groups related task workflows, validation, mapping, and persistence coordination in one testable class. Handler-per-operation would be excessive at this size.

### Why use a Result Pattern?

Application needs to describe success, validation failure, authentication failure, duplicates, and not-found outcomes without depending on ASP.NET Core or choosing HTTP status codes.

### Why return 404 instead of 403 for another user's task?

Returning `403` would confirm that the task exists. Returning the same `404` for missing and inaccessible tasks avoids disclosing another user's resources.

### Why PostgreSQL and Docker?

PostgreSQL is production-capable, and Docker gives reviewers a reproducible database without requiring a local server installation or machine-specific configuration.

### Why EF Core migrations?

Migrations version the database schema, are reviewable, and provide a repeatable upgrade path. `EnsureCreated` bypasses migration history and is unsuitable once a schema evolves.

### Why JWT?

It fits a stateless REST API and is easy for Swagger and Angular to use. For production I would evaluate short-lived access tokens with refresh rotation or secure server-managed sessions based on deployment needs.

### Why Angular signals and services instead of NgRx?

The application has small, local state: a session, a task list, and UI flags. Signals and services express that directly. NgRx would add actions, reducers, effects, and selectors without enough complexity to justify them.

### How did you use TDD?

I used tests to specify important behavior while the implementation evolved: domain invariants, use-case validation, ownership, due dates, authentication outcomes, repository scoping, JWT validation, and complete HTTP flows. I also reran the full suite after integration changes. I would avoid claiming every line was written strictly test-first unless the commit history demonstrates that.

### How did you validate AI-generated code?

I compared it with the requirements, manually reviewed readability and security boundaries, built it, ran focused and integration tests, inspected migrations, and exercised Docker/runtime behavior. I requested corrections when due-date validation, persisted authentication, foreign keys, or readability were insufficient.

### What would you change for production?

Use managed secrets, controlled migrations, refresh/session hardening, account protections, rate limiting, observability, security headers, end-to-end and accessibility tests, and deployment-specific CORS or reverse-proxy configuration.
