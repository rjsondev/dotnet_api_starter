---
description: "Backend architecture and implementation rules for the DotnetApiTemplate solution."
applyTo: "**/*.cs"
---

# Backend Architecture Instructions

Follow these instructions for implementation work in this repository.

## Project Overview

- Solution: `DotnetApiTemplate.slnx`
- Target: .NET 10, ASP.NET Core Minimal API
- Architecture: clean architecture with feature slices and CQRS
- Application framework: MediatR
- Validation: FluentValidation
- Persistence: EF Core with SQL Server
- Cache: Redis through `StackExchange.Redis`
- Authentication: JWT Bearer and BCrypt
- API versioning: `Asp.Versioning.Http` with URL-segment versioning
- Testing: xUnit, Moq, EF Core InMemory, SQLite, and `WebApplicationFactory<Program>`

## Architecture

- API endpoints send MediatR requests.
- Application handlers contain use-case orchestration.
- Domain entities contain domain state and relationships.
- Infrastructure implements application interfaces and external integrations.
- HTTP concerns stay in the API project.
- Database and Redis concerns stay in Infrastructure.
- Use vertical slices under `Features/<Feature>/<Commands|Queries>/<UseCase>`.

## Project/Folder Responsibilities

| Path | Responsibility |
|---|---|
| `apps/api/DotnetApiTemplate.Api/` | Minimal API endpoints, middleware, DI composition, HTTP responses |
| `apps/api/DotnetApiTemplate.Api/Features/` | Feature endpoint groups |
| `apps/api/DotnetApiTemplate.Api/Extensions/AuthenticationExtensions.cs` | JWT authentication and authorization policies |
| `apps/api/DotnetApiTemplate.Api/Extensions/ApiVersioningExtensions.cs` | API versioning configuration and versioned route groups |
| `apps/api/DotnetApiTemplate.Api/Middleware/GlobalExceptionHandler.cs` | Central exception-to-HTTP mapping |
| `core/DotnetApiTemplate.Application/` | MediatR requests, handlers, validators, abstractions |
| `core/DotnetApiTemplate.Application/Features/` | Authentication and product feature slices |
| `core/DotnetApiTemplate.Application/Common/` | Behaviors, exceptions, interfaces, caching, authentication contracts |
| `core/DotnetApiTemplate.Domain/` | Domain entities and shared domain abstractions |
| `core/DotnetApiTemplate.Domain/Entities/` | `Category`, `Product`, `Role`, `User`, and `UserRole` |
| `core/DotnetApiTemplate.Infrastructure/` | EF Core, Redis, JWT, BCrypt, migrations |
| `core/DotnetApiTemplate.Infrastructure/Persistence/` | `AppDbContext` and entity configurations |
| `core/DotnetApiTemplate.Infrastructure/Migrations/` | EF Core migrations and model snapshot |
| `tests/DotnetApiTemplate.ApiTests/` | API integration tests |
| `tests/DotnetApiTemplate.ApplicationTests/` | Application handler and validator tests |
| `tests/DotnetApiTemplate.DomainTests/` | Domain entity tests |
| `tests/DotnetApiTemplate.InfrastructureTests/` | Infrastructure, persistence, cache, JWT, and BCrypt tests |

## Dependency Rules

- `DotnetApiTemplate.Api` may depend on Application and Infrastructure.
- `DotnetApiTemplate.Application` depends on Domain and application abstractions.
- `DotnetApiTemplate.Domain` must not depend on API, Application, or Infrastructure.
- `DotnetApiTemplate.Infrastructure` implements interfaces declared in Application.
- Do not reference EF Core or external providers from Domain.
- Do not call the database, JWT, Redis, or password-hashing implementation directly from API endpoints.
- Do not add service-locator patterns or bypass MediatR from feature endpoints.

## Important Existing Patterns

- Use `ISender.Send(...)` for endpoint-to-Application communication.
- Use MediatR command/request and handler pairs for commands and queries.
- Use `IRequestHandler<TRequest, TResult>` for handlers.
- Register validators and MediatR handlers in `DotnetApiTemplate.Infrastructure.DependencyInjection.AddApplication(...)`.
- Validation uses `ValidationBehavior<TRequest,TResponse>` before handler execution.
- Use FluentValidation validators alongside their requests.
- Wrap API success and failure payloads with `ResponseResult<T>`.
- Keep exception mapping in `GlobalExceptionHandler`.
- Map HTTP features through static route extensions such as `MapAuthEndpoints(...)` and `MapProductEndpoints(...)`.
- Configure API versioning in `ApiVersioningExtensions` through `AddApiVersioningConfiguration(...)`.
- Use API version `1.0` as the default, report supported versions, and read the version from the URL segment.
- Register API versioning in `Program.cs` through `builder.Services.AddApiVersioningConfiguration()`.
- Map versioned feature routes through `app.MapApiV1(...)` and mount feature endpoint groups below `/api/v{version:apiVersion}`.
- Use existing authorization policies:
  `AuthenticatedUser`, `AdminOnly`, `RegularOnly`, `InventoryAccess`, `SalesAccess`, and `RegularSales`.
- Use `ICacheService` for caching behind Redis.
- On successful product mutations, invalidate `products:all`.
- Cache failures must not prevent database reads or writes.
- Use the existing cache status values `Working` and `Unavailable` where that pattern is used.
- With `Cache:Enabled` omitted or `true`, register Redis cache services, `RedisCacheService`, and a singleton `IConnectionMultiplexer`; set `AbortOnConnectFail = false`.
- When `Cache:Enabled` is `false`, register `DisabledCacheService` as `ICacheService` and omit Redis registrations.
- `DisabledCacheService` must return unavailable cache results and `false` for set, remove, and availability operations.

## Coding Conventions

- Enable nullable reference types and implicit usings.
- Use PascalCase for public types and members.
- Use constructor injection.
- Prefix private fields with `_`.
- Use `async`/`await` and accept `CancellationToken` in asynchronous operations.
- Use EF Core async APIs.
- Keep endpoints short and route-focused.
- Keep handlers focused on one use case.
- Keep domain entities free of HTTP, EF Core, Redis, and ASP.NET types.
- Use structured Serilog/`ILogger<T>` message templates.
- Use cancellation tokens throughout endpoint, handler, and Infrastructure calls.
- Preserve existing namespaces and feature-folder naming.

## Database/Data Access

- Use `AppDbContext` for EF Core persistence.
- Define entity mappings in
  `core/DotnetApiTemplate.Infrastructure/Persistence/Configurations/` using Fluent API.
- Use `IApplicationDbContext` in Application handlers.
- Register `AppDbContext` as `IApplicationDbContext` in Infrastructure.
- Use SQL Server for production and `DbContextOptions<AppDbContext>` for test/provider overrides.
- Use `AsNoTracking()` for read-only queries.
- Use the async EF Core APIs for queries and `SaveChangesAsync`.
- Add migrations under `core/DotnetApiTemplate.Infrastructure/Migrations/` for schema changes.
- Update `AppDbContextModelSnapshot.cs` through EF Core migration tooling.
- Paginate product reads with `GetProductsPagedQuery`; retain the 100-item maximum page-size limit.
- Keep many-to-many `UserRole` mappings in the dedicated EF Core configuration.

## API Conventions

- Add new endpoint groups under `apps/api/DotnetApiTemplate.Api/Features/<Feature>/`.
- Register feature route mapping in `Program.cs`.
- Use `/api/v{version:apiVersion}/<feature>` URL-segment routes for public endpoints.
- Use `/api/v1/auth/...` and `/api/v1/product/...` for v1 route examples.
- Use route groups with `.WithTags(...)`.
- Use:
  - `POST` for creation or state-changing commands
  - `GET` for reads
  - `PUT` or `PATCH` for updates
  - `DELETE` for removals
- Apply `.RequireAuthorization(...)` explicitly where authentication or roles are required.
- Apply `.RequireRateLimiting(...)` for endpoints that need rate limiting.
- Return `ResponseResult<T>.Ok(...)` for successful API responses.
- Return appropriate `IResult` status responses for created, updated, deleted, or bad-route-id cases.
- Use `GlobalExceptionHandler` for validation, conflict, not-found, unauthorized, and unexpected exceptions.
- Configure JWT through `JwtOptions` and configuration section `Jwt`.
- Use Serilog request logging and the existing API middleware order.

## Testing Conventions

- Add tests to the matching project:
  - API behavior: `DotnetApiTemplate.ApiTests`
  - handlers/validators: `DotnetApiTemplate.ApplicationTests`
  - domain entities: `DotnetApiTemplate.DomainTests`
  - infrastructure implementations: `DotnetApiTemplate.InfrastructureTests`
- Use xUnit `[Fact]` and `[Theory]` tests.
- Use Moq for application and infrastructure dependency mocks.
- Use EF Core InMemory for isolated Application handler tests.
- Use SQLite in integration tests through `CustomWebApplicationFactory`.
- Replace SQL Server, Redis, and distributed-cache registrations in test host configuration.
- Include the deployed API version segment in integration test base URLs, such as `/api/v1/auth/` or `/api/v1/product/`.
- Use `FakeCacheService` for API tests.
- Seed test users and roles through scoped `AppDbContext` instances.
- Generate test JWTs through `IJwtTokenService`.
- Assert HTTP status codes for API integration tests and exact application outcomes for unit tests.
- Add focused tests for new behavior and edge cases.

## Rules for Future Changes

- Preserve the existing clean-architecture dependency direction.
- Implement new capabilities as vertical slices: endpoint, command/query, validator, handler, and DTO/result.
- Reuse existing abstractions and route/result patterns before creating new ones.
- Update EF Core mappings and migrations together.
- Update `IApplicationDbContext` only when a new aggregate/set is intentionally exposed to Application.
- Keep Redis and JWT implementation details in Infrastructure.
- Keep authentication policies in `AuthenticationExtensions`.
- Keep API versioning configuration in `ApiVersioningExtensions`.
- Keep cache keys and invalidation behavior consistent across reads and mutations.
- Do not expose passwords or password hashes in API responses.
- Do not log tokens, passwords, signing keys, or connection strings.
- Run the smallest relevant test project first, then build/test the solution when practical.
