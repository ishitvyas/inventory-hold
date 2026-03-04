# AI Usage Report

## Tool

**Cursor IDE** with Claude (Anthropic) as the AI model, used throughout the full development lifecycle: backend migration, unit test generation, frontend development, Docker containerization, and documentation.

---

## AI Strategy

### Context Management

The project was developed across a multi-turn conversation in Cursor's Agent mode. Context was managed in phases, with each phase building on the previous one:

1. **Migration phase** — I provided the AI with *both* codebases simultaneously: the old .NET 8.0 Clean Architecture backend (Contracts, Domain, Infrastructure, WebApi projects across ~30 files) and the new .NET 10.0 scaffolded project. The prompt explicitly stated "migrate old code to new code" and "make sure to not disturb existing project structure of new code." This constraint was important — the AI needed to understand it should integrate the business logic into the new scaffold rather than simply copying the old project structure.

2. **Testing phase** — The prompt specified exact requirements: xUnit, mocking of repository/cache/messaging interfaces, no running infrastructure needed. This bounded the AI's solution space — it couldn't suggest integration tests that needed Docker.

3. **Frontend phase** — The prompt was highly structured (numbered list of 4 features + 5 bullet points of technical expectations). Leaving state management choice open ("approach of your choice — we will evaluate your selection and implementation") was intentional — I wanted to see the AI's reasoning for TanStack Query over Redux/Zustand.

4. **Docker phase** — After the initial phases, I identified that docker-compose didn't start both frontend and backend, so I prompted for a fix. This was a human-initiated audit of the AI's output.

### Prompt Structuring

Prompts were structured to match the required architecture:

- **Separation of concerns in prompts mirrored separation in code.** Backend migration was requested first, then tests, then frontend. This prevented the AI from making premature cross-cutting decisions (e.g., coupling frontend types to backend entity shapes before the API was finalized).
- **Constraints were stated upfront.** "Tests must mock the repository, cache, and messaging interfaces" prevented the AI from generating tests that required MongoDB/Redis. "Not expected: Authentication, routing, pixel-perfect design" prevented over-engineering.
- **The "evaluate your selection" framing** for state management prompted the AI to justify its choice (TanStack Query) with reasoning, not just implement silently.

---

## Human Audit

### Accepted AI Suggestions

**1. Discriminated union result types instead of exceptions**

The AI proposed `CreateHoldResult.Success`, `CreateHoldResult.ProductNotFound`, `CreateHoldResult.InsufficientStock` as abstract record types with sealed subtypes. I accepted this because it makes the controller's `switch` expression exhaustive — the compiler warns if a case is unhandled. This is superior to catching exceptions for business logic flow control.

**2. TanStack Query for state management**

The AI chose TanStack Query over Redux or Zustand and provided reasoning: automatic cache invalidation on mutations, built-in loading/error states, background refetching. I accepted this because the application's state is almost entirely server-derived (inventory levels, hold lists) — there's minimal client-only state. TanStack Query is purpose-built for this pattern, whereas Redux would add boilerplate for actions/reducers/thunks with no benefit.

**3. Atomic stock reservation with MongoDB `FindOneAndUpdate`**

The AI used `FindOneAndUpdate` with a `Quantity >= requested` filter for `TryReserveAsync`. This is a single atomic operation that prevents race conditions. I accepted this because it's the correct MongoDB pattern for conditional decrements — no application-level locking needed.

**4. Decorator pattern for caching**

`CachedHoldRepository` wraps `MongoHoldRepository` implementing the same `IHoldRepository` interface. Caching is transparent to the domain layer. I accepted this because it follows the Open/Closed Principle — adding caching required zero changes to `HoldService`.

### Rejected / Modified AI Suggestions

**1. Rejected: Separate `docker-compose.infrastructure.yml`**

The AI initially created a separate `docker-compose.infrastructure.yml` for MongoDB, Redis, and RabbitMQ, keeping the VS-managed `docker-compose.yml` for just the server. Rationale was to avoid conflicts with Visual Studio's Docker Compose project (`.dcproj`). I rejected this approach when I realized no single command could start the full stack. I directed the AI to consolidate everything into one `docker-compose.yml` with 5 services (mongo, redis, rabbitmq, api, frontend). The trade-off (VS may regenerate the file) was acceptable because `docker compose up --build` for the full stack is more important than VS Docker integration.

**2. Rejected: Missing `GET /api/holds` endpoint**

The AI's initial backend migration faithfully reproduced the old API, which only had `POST /api/holds`, `GET /api/holds/{id}`, and `DELETE /api/holds/{id}` — no endpoint to list all holds. When building the frontend `ActiveHoldsList` component, the AI needed a list endpoint and had to retroactively add `GetAllAsync` to `IHoldRepository`, `MongoHoldRepository`, `CachedHoldRepository`, `IHoldService`, `HoldService`, and a new `[HttpGet]` on `HoldsController`. I should have caught this gap during the migration phase. The lesson: faithfully migrating old code isn't enough — the AI should have been prompted to evaluate API completeness against the planned frontend needs.

**3. Modified: SPA proxy handling in Docker builds**

The AI's first Dockerfile attempt failed because the .NET SDK image doesn't have Node.js, but the `InventoryHold.Server.csproj` had a `<ProjectReference>` to `inventoryhold.client.esproj` that triggers `npm install` during `dotnet build`. The AI initially tried `SkipSpaProxy=true` as a property, but I directed it to use a more robust `BuildingInsideDocker` conditional that excludes both the SPA proxy `<PackageReference>`, the SPA property group, *and* the esproj `<ProjectReference>` entirely. This prevents any Node.js dependency during the Docker build since the frontend has its own container.

**4. Caught: Visual Studio repeatedly reverting files**

This was the most significant human-audit intervention. Visual Studio silently regenerated `docker-compose.yml`, `InventoryHold.slnx`, `appsettings.json`, `appsettings.Development.json`, `InventoryHold.Server.csproj`, `vite.config.ts`, and even *deleted all source files* from the Contracts, Domain, Infrastructure, and UnitTests projects (leaving only `bin/` and `obj/` artifacts). The AI detected this during build verification — warnings like "Skipping project because it was not found" — and systematically recreated all 46 source files. Without the build-and-verify step after each phase, this data loss would have gone unnoticed. The lesson: when an AI tool and an IDE are both modifying the same project, always verify file integrity after each step.

---

## Verification

### Test Generation

All 44 unit tests were AI-generated based on the prompt specifying three categories:

| Category | Tests | What they cover |
|----------|-------|-----------------|
| Validation & error handling | 8 | `CreateHoldRequest` DataAnnotation validation (zero quantity, negative quantity, expiration bounds, null optionals) |
| Core hold lifecycle | 25 | Create (success, product not found, insufficient stock pre-check, atomic reserve failure, default/custom expiration), Get (found, not found, expired), Release (success with stock restore, not found, already released, expired hold publishes different event) |
| Concurrency / edge cases | 4 | Concurrent depletion (two callers race for last stock — only one succeeds), double-release detection, exact-available-stock boundary |
| Controller HTTP mapping | 10 | Correct status codes: 201 Created, 404 Not Found, 409 Conflict, 410 Gone |

### How Tests Were Validated

1. **Compilation gate** — `dotnet build` on the test project was run after generation. The initial build failed because `FactAttribute` was unresolved — the AI had omitted a `global using Xunit;` directive. This was caught by the compiler, not by manual review, and fixed immediately.

2. **All tests executed and passed** — `dotnet test` confirmed 44 passed, 0 failed, 0 skipped. This was run after every significant change (backend migration, test creation, frontend development, Docker fixes, file restoration after VS wipeout).

3. **Negative verification of mocks** — Tests don't just assert success paths. They use `Times.Never` to verify that side effects *didn't* happen in error cases (e.g., `TryReserveAsync` is never called when product isn't found, `RestoreAsync` is never called when hold is already released). This catches subtle bugs where the service might perform partial operations before failing.

4. **Concurrency test design** — The concurrent depletion test uses `Interlocked.Increment` in the mock's `TryReserveAsync` to simulate the second caller failing at the database level. This validates the service's behavior without needing actual MongoDB, while accurately modeling the atomic operation semantics.

### Code Correctness Verification Beyond Tests

- **Build verification after every phase** — Each major step (migration, tests, frontend, Docker) ended with a full `dotnet build` and/or `npm run build` to catch compilation errors immediately.
- **File integrity checks** — After discovering VS had deleted source files, glob searches were used to verify file presence before and after recreation. Build output was inspected for "Skipping project" warnings as an integrity signal.
- **Docker build isolation** — The `BuildingInsideDocker` MSBuild property was tested by running `dotnet build` locally (without the flag, SPA proxy is included) and confirming the Dockerfile passes the flag correctly (SPA proxy excluded, no Node.js dependency).

---

## Summary

| Metric | Value |
|--------|-------|
| AI tool | Cursor (Claude) |
| Total source files generated | ~50 (.cs, .tsx, .ts, .css, .yml, Dockerfile, nginx.conf) |
| Unit tests generated | 44 (all passing) |
| Major AI corrections required | 4 (missing list endpoint, separate compose files, SPA proxy in Docker, VS file restoration) |
| Build verification runs | 8+ across all phases |
| Lines of code (estimated) | ~3,000 backend + ~800 frontend + ~900 tests |
