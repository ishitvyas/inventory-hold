# Inventory Hold Manager

A full-stack application for managing inventory holds — reserve stock temporarily, track active holds with live countdowns, and release holds to restore inventory levels. Built with ASP.NET Core 10 and React 19.

## Table of Contents

- [Architecture Overview](#architecture-overview)
- [Prerequisites](#prerequisites)
- [Quick Start](#quick-start)
- [Infrastructure](#infrastructure)
- [Running Tests](#running-tests)
- [API Reference](#api-reference)
- [Design Decisions](#design-decisions)
- [Project Structure](#project-structure)

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────┐
│  React SPA (Vite + TypeScript)                      │
│  TanStack Query for server-state management         │
│  Vite dev server proxies /api → ASP.NET backend     │
└──────────────────┬──────────────────────────────────┘
                   │ HTTP (JSON)
┌──────────────────▼──────────────────────────────────┐
│  ASP.NET Core 10 Web API (InventoryHold.Server)     │
│  Controllers → Domain Services → Repositories       │
└──────┬───────────────┬──────────────────┬───────────┘
       │               │                  │
  ┌────▼────┐   ┌──────▼──────┐   ┌──────▼──────┐
  │ MongoDB │   │    Redis    │   │  RabbitMQ   │
  │  (data) │   │   (cache)   │   │  (events)   │
  └─────────┘   └─────────────┘   └─────────────┘
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22+](https://nodejs.org/) with npm
- [Docker](https://www.docker.com/) (for running MongoDB, Redis, RabbitMQ)

## Quick Start

### Option 1: Docker Compose (full stack — recommended)

A single `docker-compose.yml` starts the entire stack: MongoDB, Redis, RabbitMQ, the ASP.NET API, and the React frontend behind Nginx.

```bash
docker compose up --build
```

| Service      | URL / Port             | Purpose                           |
|--------------|------------------------|-----------------------------------|
| Frontend     | http://localhost:3000  | React SPA served by Nginx         |
| API          | http://localhost:8080  | ASP.NET Core Web API              |
| MongoDB      | internal only          | Primary data store                |
| Redis        | internal only          | Distributed cache                 |
| RabbitMQ     | internal only          | Event messaging                   |

Infrastructure services (MongoDB, Redis, RabbitMQ) are not exposed to the host to avoid port conflicts. They communicate with the API container over Docker's internal network.

The frontend Nginx container proxies `/api/*` requests to the API container automatically.

To stop everything:

```bash
docker compose down
```

### Option 2: Local development (infrastructure in Docker, app on host)

```bash
# 1. Start only infrastructure services
docker compose up mongo redis rabbitmq -d

# 2. Install frontend dependencies
cd inventoryhold.client
npm install
cd ..

# 3. Restore and build the solution
dotnet build

# 4. Run the backend (auto-launches the Vite dev server via SPA proxy)
cd InventoryHold.Server
dotnet run --launch-profile https
```

The application will be available at **https://localhost:7120**. The Vite dev server runs on `https://localhost:51300` and is proxied automatically.

### Option 3: Run frontend and backend separately

```bash
# Terminal 1: Infrastructure
docker compose up mongo redis rabbitmq -d

# Terminal 2: Backend API
cd InventoryHold.Server
dotnet run --launch-profile http
# API available at http://localhost:5009

# Terminal 3: Frontend dev server
cd inventoryhold.client
npm install
npm run dev
# UI available at https://localhost:51300
```

The Vite dev server is configured to proxy all `/api/*` requests to the ASP.NET backend.

### Option 4: Visual Studio

1. Open `InventoryHold.slnx` in Visual Studio 2022+
2. Start infrastructure: `docker compose up mongo redis rabbitmq -d`
3. Install frontend dependencies: `cd inventoryhold.client && npm install && cd ..`
4. Set **InventoryHold.Server** as the startup project
5. Select the **https** launch profile
6. Press F5

## Infrastructure

**Note:** Redis and RabbitMQ are optional. The application gracefully degrades:
- Without Redis: repositories bypass caching and hit MongoDB directly.
- Without RabbitMQ: events are silently discarded via `NullHoldEventPublisher`.

## Running Tests

```bash
# Run all unit tests
dotnet test

# Run with verbose output
dotnet test --verbosity normal
```

44 unit tests cover:
- **Validation logic** — `CreateHoldRequest` DataAnnotation validation (quantity bounds, expiration range)
- **Error handling** — Product not found, insufficient stock, hold not found, already released
- **Hold lifecycle** — Create, get, release with correct event publishing
- **Controller mapping** — Correct HTTP status codes (201, 400, 404, 409, 410)
- **Concurrency** — Race condition on atomic reserve; double-release detection
- **Entity behavior** — `IsExpired` and `IsActive` computed properties

## API Reference

Base URL: `http://localhost:5009/api` or `https://localhost:7120/api`

| Method   | Endpoint              | Description                    | Success | Error Codes       |
|----------|-----------------------|--------------------------------|---------|-------------------|
| `GET`    | `/api/inventory`      | List all products with stock   | 200     | —                 |
| `GET`    | `/api/holds`          | List all holds (newest first)  | 200     | —                 |
| `POST`   | `/api/holds`          | Create a new hold              | 201     | 400, 404, 409     |
| `GET`    | `/api/holds/{holdId}` | Get a specific hold            | 200     | 404, 410          |
| `DELETE` | `/api/holds/{holdId}` | Release a hold                 | 200     | 404, 409          |

### Create Hold Request Body

```json
{
  "productId": "PROD-001",
  "quantity": 5,
  "customerId": "CUST-1",
  "orderId": "ORD-1",
  "expirationMinutes": 15
}
```

Only `productId` and `quantity` are required. `expirationMinutes` defaults to 15 (range: 1–1440).

### Seed Data

On first startup, the API seeds five products into MongoDB:

| Product ID | Name        | Quantity |
|------------|-------------|----------|
| PROD-001   | Widget A    | 100      |
| PROD-002   | Widget B    | 50       |
| PROD-003   | Gadget X    | 200      |
| PROD-004   | Gadget Y    | 75       |
| PROD-005   | Component Z | 300      |

---

## Design Decisions

### Backend Architecture: Clean Architecture with Separate Projects

The backend is organized into four projects following Clean Architecture principles:

| Project                      | Layer          | Purpose |
|------------------------------|----------------|---------|
| `InventoryHold.Contracts`    | Shared DTOs    | Request/response records, enums, event contracts. No dependencies. |
| `InventoryHold.Domain`       | Business logic | Entities, repository interfaces, service logic. Depends only on Contracts. |
| `InventoryHold.Infrastructure` | Data access  | MongoDB repositories, Redis caching, MassTransit event publishing. |
| `InventoryHold.Server`       | Host / API     | ASP.NET controllers, DI composition, SPA proxy configuration. |

**Why:** Enforces dependency inversion — the Domain layer defines interfaces, Infrastructure implements them. This makes testing straightforward (mock the interfaces) and allows swapping data stores without touching business logic.

### Atomic Stock Reservation

Inventory deduction uses MongoDB's `FindOneAndUpdate` with a condition (`Quantity >= requested`). This is an atomic operation that prevents overselling under concurrent requests — if two callers race to reserve the last 10 units, only one will succeed at the database level regardless of the application-level pre-check.

### Result Types over Exceptions

Service methods return discriminated union-style result types (`CreateHoldResult.Success`, `CreateHoldResult.ProductNotFound`, etc.) instead of throwing exceptions for expected business outcomes. This makes the control flow explicit, forces callers to handle all cases, and avoids the performance cost of exception-driven flow control.

### Graceful Infrastructure Degradation

The `ServiceCollectionExtensions.AddInventoryHoldInfrastructure` method checks configuration at startup:
- **Both MongoDB + Redis configured:** Repositories are wrapped with `CachedHoldRepository` / `CachedInventoryRepository` (decorator pattern).
- **Only MongoDB:** Repositories are used directly without caching.
- **RabbitMQ not configured:** A `NullHoldEventPublisher` is registered (no-op), so event publishing silently skips.

This means you can run the application with just MongoDB for local development.

### Frontend State Management: TanStack Query (React Query)

**Why TanStack Query over alternatives (Zustand, Redux, Context+useReducer):**

The core frontend requirement is keeping server state in sync after mutations. TanStack Query is purpose-built for this:

1. **Automatic cache invalidation** — When `useCreateHold` or `useReleaseHold` mutations succeed, they call `invalidateQueries` for both `['inventory']` and `['holds']` query keys. Both lists refetch automatically without manual orchestration.

2. **Built-in loading/error states** — Every `useQuery` and `useMutation` hook exposes `isLoading`, `isPending`, `error`, and `isSuccess` states. No boilerplate reducers needed.

3. **Background refetching** — Inventory polls every 30 seconds, holds every 15 seconds, with stale-while-revalidate semantics (show cached data instantly, update in background).

4. **Retry logic** — Failed requests are retried once automatically before showing errors.

Local UI state (form inputs, confirmation dialogs) uses plain `useState` since it's ephemeral and component-scoped — no global state store is needed.

### Typed API Client with Error Extraction

The `ApiRequestError` class wraps HTTP failures and attempts to parse the backend's `ErrorResponse` JSON body. Components use the `ErrorBanner` component which checks `instanceof ApiRequestError` to display the structured backend message (e.g., "Insufficient stock for product 'PROD-001'") rather than a generic fetch error.

### Live Countdown Timer

The `useTimeRemaining` hook computes time-until-expiration client-side and re-renders every second via `setInterval`. This is intentionally a pure client-side calculation from the `expiresAt` timestamp — no additional API calls are needed for the countdown display.

### Two-Step Release Confirmation

Releasing a hold is destructive (restores stock, marks hold as released). The `HoldCard` component implements a two-step flow: clicking "Release Hold" reveals "Confirm" and "Cancel" buttons. This prevents accidental releases without the UX friction of a modal dialog.

---

## Project Structure

```
InventoryHold/
├── InventoryHold.slnx                         # Solution file
├── docker-compose.yml                          # Full stack (infra + API + frontend)
│
├── InventoryHold.Contracts/                    # Shared DTOs & events
│   ├── Enums/HoldStatus.cs
│   ├── Requests/CreateHoldRequest.cs
│   ├── Responses/{ErrorResponse,HoldResponse,InventoryItemResponse}.cs
│   └── Events/{HoldCreated,HoldReleased,HoldExpired}Event.cs
│
├── InventoryHold.Domain/                       # Business logic
│   ├── Entities/{Hold,InventoryItem}.cs
│   ├── Repositories/{IHoldRepository,IInventoryRepository}.cs
│   └── Services/{HoldService,InventoryService,IHoldEventPublisher,...}.cs
│
├── InventoryHold.Infrastructure/               # Data access
│   ├── Persistence/{MongoHoldRepository,MongoInventoryRepository,...}.cs
│   ├── Caching/{CachedHoldRepository,CachedInventoryRepository,...}.cs
│   ├── Messaging/HoldEventPublisher.cs
│   └── ServiceCollectionExtensions.cs
│
├── InventoryHold.Server/                       # ASP.NET Core API host
│   ├── Controllers/{HoldsController,InventoryController}.cs
│   ├── Configuration/RabbitMQOptions.cs
│   ├── Messaging/NullHoldEventPublisher.cs
│   ├── Program.cs
│   ├── appsettings.json
│   └── Dockerfile
│
├── InventoryHold.UnitTests/                    # xUnit tests (44 tests)
│   ├── Services/{HoldServiceTests,InventoryServiceTests}.cs
│   ├── Controllers/HoldsControllerTests.cs
│   ├── Validation/CreateHoldRequestValidationTests.cs
│   └── Entities/HoldEntityTests.cs
│
└── inventoryhold.client/                       # React SPA
    ├── package.json
    ├── vite.config.ts
    ├── Dockerfile                             # Multi-stage: Node build → Nginx
    ├── nginx.conf                             # Nginx config (SPA + /api proxy)
    └── src/
        ├── main.tsx                            # QueryClient provider setup
        ├── App.tsx                             # Root layout
        ├── index.css                           # Application styles
        ├── api/
        │   ├── types.ts                        # TypeScript interfaces
        │   ├── client.ts                       # Fetch wrapper + ApiRequestError
        │   ├── inventory.ts                    # GET /api/inventory
        │   └── holds.ts                        # CRUD /api/holds
        ├── hooks/
        │   ├── useInventory.ts                 # TanStack Query: inventory
        │   ├── useHolds.ts                     # TanStack Query: holds + mutations
        │   └── useTimeRemaining.ts             # Live countdown hook
        └── components/
            ├── InventoryDashboard.tsx           # Product stock table
            ├── CreateHoldForm.tsx               # Hold creation form
            ├── ActiveHoldsList.tsx              # Active + past holds grid
            ├── HoldCard.tsx                     # Individual hold with release
            └── ErrorBanner.tsx                  # Reusable error display
```
