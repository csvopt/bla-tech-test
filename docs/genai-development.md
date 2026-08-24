# How I used Generative AI during development

I used Generative AI as a development assistant, not as the source of the engineering decisions. I supplied the requirements and architectural constraints, reviewed the output, ran the code and tests, and asked for corrections when the generated implementation did not meet the standard I wanted.

## Starting prompt and proposed architecture

My initial prompt described a task-management REST API with authenticated, user-owned tasks. It requested:

```text
Build a Task Management REST API using .NET and ASP.NET Core.

Each task has Id, Title, Description, Status, DueDate, and UserId.
Provide GET, GET by id, POST, PUT, and DELETE endpoints under /api/tasks.

Use four projects:
- TaskManager.Domain
- TaskManager.Application
- TaskManager.Infrastructure
- TaskManager.Api

Use Clean Architecture. Domain and Application must not depend on Infrastructure
or API. Put repository interfaces in Application and EF Core implementations in
Infrastructure. Use Application Services or Use Cases for business logic, thin
controllers, DTOs, dependency injection, async/await, CancellationToken, and a
Result Pattern that does not expose HTTP concepts to Application.

Users must access only their own tasks. Read the current user from authentication
claims and never trust a client-supplied UserId. Add meaningful Domain,
Application, repository, API, authentication, authorization, and edge-case tests.

Before generating code, review the proposed architecture, explain the layer
responsibilities, and identify unnecessary patterns or abstractions.
```

I initially suggested the Domain, Application, Infrastructure, and API responsibilities. I specifically asked the AI to review that structure before implementation because I wanted architecture discussion rather than immediate code generation.

## Architecture decisions

The review confirmed the four layer boundaries but also identified places where the solution could become unnecessarily complicated.

- We did not add a generic repository. The application has a small and clear persistence surface, so `ITaskRepository` and `IUserRepository` express the operations the use cases actually need.
- We did not introduce CQRS or MediatR. Separate command/query handlers would create more files and indirection without enough behavioral complexity to justify them.
- We did not add a Unit of Work abstraction. EF Core's `DbContext` already provides change tracking and transaction coordination for these operations.
- We used an Application Service rather than one handler class per operation. `TaskService` keeps related task use cases together while remaining small and testable.
- The Application layer owns repository and token-service interfaces. Infrastructure implements them. This keeps business workflows independent from EF Core, PostgreSQL, JWT libraries, and HTTP.
- Controllers receive requests, obtain the authenticated user, invoke an Application Service, and translate a `Result` to an HTTP response.

## Representative generated code

This focused repository contract is representative of the final approach:

```csharp
public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> ListByUserAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<TaskItem?> GetByIdAndUserAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken);

    Task AddAsync(TaskItem task, CancellationToken cancellationToken);
    void Remove(TaskItem task);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
```

The ownership condition is part of the repository lookup rather than a later in-memory check. That keeps the query scoped to the authenticated user and avoids accidentally loading another user's task.

The Application Service performs use-case validation and returns an HTTP-independent result:

```csharp
public async Task<Result<TaskResponse>> GetAsync(
    Guid id,
    Guid userId,
    CancellationToken cancellationToken)
{
    var task = await repository.GetByIdAndUserAsync(
        id,
        userId,
        cancellationToken);

    if (task is null)
    {
        return Result<TaskResponse>.NotFound();
    }

    var response = Map(task);
    return Result<TaskResponse>.Success(response);
}
```

The API then decides how that result maps to HTTP. This prevents the Application project from depending on ASP.NET Core status codes.

## Manual review and corrections

I manually reviewed the first generated implementation rather than treating successful compilation as completion.

### Readability

Some generated methods were too compressed. They used expression-bodied members, nested expressions, ternary returns, and several operations on one line. For example:

```csharp
(await repository.ListByUserAsync(userId, cancellationToken)).Select(Map).ToList();
```

I requested explicit intermediate variables and clear `if` statements where they improve maintenance and debugging. The final style is deliberately a little more verbose.

### Missing due-date rule

I noticed that the first version did not validate `DueDate`. We added the use-case rule that a new task cannot have a due date in the past and added tests for a past date and a date equal to the current instant. A `TimeProvider` dependency makes the rule deterministic in tests.

### Incomplete authentication

The early version could validate a JWT but did not yet provide persisted users, registration, login, or real token generation. We completed that flow by adding:

- A persisted `User` entity and `Users` table
- ASP.NET Core password hashing
- Registration and login application use cases
- JWT generation containing the user's identifier claim
- A unique normalized email constraint
- Public and protected endpoints
- Development-only demo credentials and tasks

### Real task ownership

`TaskItem.UserId` originally behaved like an unconstrained string. We changed it to a `Guid` and created a real foreign key to `User.Id`. The client never sends this value; the API reads it from the validated JWT claim.

Foreign-owned and missing tasks both return `404 Not Found`. I chose that instead of `403 Forbidden` because `403` would confirm that the resource exists for another user.

### Integration testing with real authentication

The first API tests used a fake authentication header. That was useful for isolated task endpoint testing but did not prove that registration, login, token signing, token validation, claims, and authorization worked together. We replaced that dependency with integration tests that use the real flow:

1. Register or log in.
2. Receive a JWT.
3. Send it as a bearer token.
4. Create a task.
5. Retrieve it through the protected endpoint.

We retained focused unit tests for application logic and token creation.

### Reproducible persistence

The project moved from a local SQLite setup to PostgreSQL through Docker Compose. `EnsureCreated` was removed from runtime startup and replaced with an initial EF Core migration. When PostgreSQL 18 rejected the old `/var/lib/postgresql/data` mount layout, I reviewed the container error and changed the volume mount to `/var/lib/postgresql` rather than deleting application code or hiding the error.

### Frontend integration

The Angular frontend was generated only after reviewing the implemented controllers and DTOs. It therefore uses the real URLs, request bodies, response shapes, task status strings, JWT response, and ASP.NET validation errors. It never sends a `UserId`.

## Examples where I did not blindly accept AI output

- I rejected a generic repository because it would hide useful task-specific queries.
- I rejected CQRS, MediatR, and Unit of Work because they were not justified by the application's size.
- I requested an architecture review before code generation.
- I corrected overly concise code after manually reviewing readability.
- I found the missing due-date validation and requested both the rule and tests.
- I identified that JWT validation alone did not satisfy the registration/login requirements.
- I changed ownership from an unconstrained value to a database-enforced relationship.
- I required real authentication integration tests instead of relying only on fake authentication.
- I preserved backend authorization as the security boundary rather than trusting the Angular guard.
- I reviewed build, test, Docker, migration, and runtime output and corrected failures instead of assuming generated configuration was valid.

## How I validated the result

- Built the complete backend solution and ran Domain, Application, Infrastructure, and API tests.
- Tested registration, duplicate registration, valid and invalid login, JWT validation, public/private access, ownership, and a complete authenticated task flow.
- Inspected the EF Core migration for primary keys, the unique email index, task ownership index, and foreign key.
- Started PostgreSQL through Docker Compose and checked its health/log output.
- Built the Angular production bundle and ran focused frontend tests for forms, authentication, interception, guards, and task API access.
- Compared the completed repository against the original exercise document.

AI accelerated scaffolding, repetitive edits, and test generation, but the architecture, scope, security decisions, corrections, and acceptance criteria remained deliberate engineering choices.
