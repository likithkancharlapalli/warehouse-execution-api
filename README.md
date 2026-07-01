# Warehouse Execution System API

A small but production-shaped REST service for **warehouse fulfillment**, built on the
**.NET 10 / C# / ASP.NET Core** stack. It models the lifecycle of a fulfillment order
as it moves through a warehouse — from received, to picking, to picked, to shipped —
and enforces the business rules that keep that workflow valid under concurrent, high
volume traffic.

Built as a focused demonstration of backend engineering on the Microsoft stack:
domain-driven design, clean layering, a real relational database, and a full automated
test suite with CI.

## Domain

An order moves through an explicit state machine. Illegal transitions are rejected at
the domain layer and surfaced as `409 Conflict`, so an order can never (for example)
ship before it has been fully picked.

```
Received ──startPicking──▶ Picking ──(all pick tasks complete)──▶ Picked ──ship──▶ Shipped
    │                         │                                      │
    └──────────── cancel ─────┴──────────────── cancel ─────────────┘   (Shipped cannot be cancelled)
```

- Releasing an order to the floor generates **one pick task per order line**, each with a bin location.
- Completing the final pick task **auto-advances** the order to `Picked`.
- `FulfillmentOrder` is a rich aggregate root that owns its lines and pick tasks and
  is the single place state transitions can happen.

## Architecture

Layered with dependencies pointing inward (Dependency Inversion); each layer is unit
testable in isolation.

```
Controllers        HTTP surface, thin, no business logic
   │  (IFulfillmentService)
Services           Application workflow orchestration
   │  (IFulfillmentOrderRepository)
Repositories       Persistence abstraction over EF Core
   │
Domain             Aggregates + invariants (no framework dependencies)
```

Cross-cutting concerns are kept out of the controllers:

- **Error handling** — a global `IExceptionHandler` maps domain exceptions to RFC 7807
  `ProblemDetails` (`409` for rule violations, `404` for missing orders), so every error
  response has a consistent shape.
- **Observability** — OpenTelemetry tracing and metrics with ASP.NET Core instrumentation.
- **Health** — `/health` includes a database connectivity check.
- **Time** — injected via `TimeProvider` for deterministic tests.

## Tech stack

| Concern        | Choice                                             |
| -------------- | -------------------------------------------------- |
| Language / web | C# 13, ASP.NET Core (.NET 10), controller-based API |
| Persistence    | EF Core 10 + SQLite (relational)                   |
| Testing        | xUnit, Moq, `WebApplicationFactory` (in-process E2E)|
| Observability  | OpenTelemetry (traces + metrics)                   |
| Packaging      | Multi-stage Docker build, non-root runtime user    |
| CI             | GitHub Actions: build, test, vulnerability scan, image build |

## Running locally

```bash
dotnet run --project src/WarehouseExecution.Api
# API on http://localhost:5xxx (see console), health at /health
```

With Docker:

```bash
docker compose up --build
# API on http://localhost:8080
```

## API

| Method | Route                                                        | Purpose                        |
| ------ | ------------------------------------------------------------ | ------------------------------ |
| POST   | `/api/fulfillment-orders`                                    | Create an order (Received)     |
| GET    | `/api/fulfillment-orders`                                    | List orders                    |
| GET    | `/api/fulfillment-orders/{id}`                               | Get one order                  |
| POST   | `/api/fulfillment-orders/{id}/start-picking`                 | Release to floor, make tasks   |
| POST   | `/api/fulfillment-orders/{id}/pick-tasks/{taskId}/complete`  | Complete a pick task           |
| POST   | `/api/fulfillment-orders/{id}/ship`                          | Ship a picked order            |
| POST   | `/api/fulfillment-orders/{id}/cancel`                        | Cancel (if not shipped)        |

Example:

```bash
curl -X POST http://localhost:8080/api/fulfillment-orders \
  -H "Content-Type: application/json" \
  -d '{"orderNumber":"ORD-1","lines":[{"sku":"SKU-A","quantity":2},{"sku":"SKU-B","quantity":1}]}'
```

## Testing

```bash
dotnet test
```

- **Unit tests** cover the domain state machine (valid and invalid transitions) and the
  service layer with a mocked repository (Moq).
- **Integration tests** boot the real application in-process via `WebApplicationFactory`
  against a held-open in-memory SQLite database, exercising the full HTTP pipeline
  (routing, model validation, serialization, error mapping) end to end — including the
  complete create → pick → ship happy path and the `409`/`404`/`400` failure paths.

19 tests total; all green in CI, which also fails the build on any known-vulnerable NuGet package.

## Notable design decisions

- **Rich domain model** — invariants live on the aggregate, not scattered across services,
  so the workflow is correct regardless of caller.
- **`Version` revision counter** — bumped on every state change. On SQL Server this would be
  a `rowversion` for provider-enforced optimistic concurrency; SQLite has no rowversion type,
  so here it is tracked as an audit counter and the concurrency strategy is documented rather
  than silently broken.
- **Client-assigned Guid keys** are configured `ValueGeneratedNever()` so entities added to an
  already-loaded aggregate are inserted, not mistaken for existing rows.
- **Security posture** — the container runs as a non-root user and the dependency set is kept
  free of known CVEs (enforced in CI).
