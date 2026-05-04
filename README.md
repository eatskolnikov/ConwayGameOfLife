# Conway Game of Life API

This service implements an HTTP API for [Conway’s Game of Life](https://en.wikipedia.org/wiki/Conway%27s_Game_of_Life) on a **finite** rectangle: you upload a pattern, step the simulation forward, optionally jump **n** generations at once, and optionally search for a **still-life** final state (two identical consecutive generations). Board state is stored in **SQLite** so it survives process restarts, matching the challenge’s persistence requirement.

The solution targets **.NET 10** (`net10.0`), uses **ASP.NET Core** with **Swagger** for API exploration, and ships a **[Dockerfile](Dockerfile)** based on the official .NET 10 SDK and ASP.NET runtime images for containerized runs.

---

## Contents

| Section | What you will find |
|--------|---------------------|
| [Overview](#overview) | How the implementation maps to the challenge and the main technology choices. |
| [Getting started](#getting-started) | Prerequisites, run the app locally, Swagger, Postman, database file, automated tests. |
| [Design and architecture](#design-and-architecture) | Layering, persistence, concurrency, and error shape. |
| [HTTP API](#http-api) | JSON model and endpoint reference (status codes and behavior). |
| [Configuration and deployment](#configuration-and-deployment) | `appsettings`, environments, Docker, secrets. |
| [Production readiness](#production-readiness) | Errors, logging, security, idempotency, and failure behavior. |
| [Testing](#testing) | Unit and integration tests, manual scenarios, coverage. |
| [Edge cases and behavior](#edge-cases-and-behavior) | Behaviors worth knowing when exercising the API. |
| [Performance and scalability](#performance-and-scalability) | Cost model, limits, and realistic scale-up paths. |
| [Try it in PowerShell](#try-it-in-powershell) | One copy-paste script to see a blinker move. |

---

## Overview

The **functional** scope follows the client challenge: create boards and return ids, return the **next** state, advance **n** generations, and resolve a **final** stable state with an **error** when no conclusion is reached within a bounded number of attempts. **Non-functionally**, the service is designed to be **restart-safe** (SQLite), **bounded** (configuration caps on dimensions and generation counts), and **clear at the HTTP boundary** (RFC 7807 Problem Details for failures). Authentication is intentionally omitted, as specified.

**Why SQLite with JSON per row:** it keeps the persistence story small and portable for a code challenge—one file, no separate server—while still using a real ORM and transactions. **Why a per-board lock:** concurrent `advance` / `final` calls on the **same** board id would otherwise race; serializing per id keeps the stored generation consistent while still allowing parallel work on **different** boards.

---

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Run the application

From the repository root (the folder that contains `ConwayGameOfLife.csproj`):

```powershell
dotnet run
```

The default **http** profile listens on **http://localhost:5154** and **https://localhost:7049** (see `Properties/launchSettings.json`). With `ASPNETCORE_ENVIRONMENT=Development`, **Swagger UI** is available at `/swagger` (for example `http://localhost:5154/swagger`). The OpenAPI document is at `/swagger/v1/swagger.json`. To expose Swagger outside Development, set **`EnableSwagger`** to `true` in configuration or environment variables.

On first startup, EF Core creates the SQLite database file named in **`ConnectionStrings:Boards`** (default **`boards.db`** in the process working directory). You can override the path via `appsettings`, environment-specific JSON, or environment variables using the standard ASP.NET Core configuration chain.

### Postman

Import **`postman/ConwayGameOfLife.postman_collection.json`**. Set the collection variable **`baseUrl`** if your host or port differs. Run **Create board** first; a collection test script stores **`boardId`** for the other requests in the **Boards** folder.

### Automated and manual tests

```powershell
dotnet test tests\ConwayGameOfLife.Tests\ConwayGameOfLife.Tests.csproj
```

The test project uses **xUnit** and includes unit tests for the engine and rules, persistence tests, and **ASP.NET Core integration tests** that exercise the HTTP surface.

For **happy-path** manual checks (Swagger or PowerShell, including copy-paste JSON bodies), use **[docs/manual-tests.md](docs/manual-tests.md)** (TC-01–TC-11: block, blinker, glider).

---

## Design and architecture

The codebase follows a conventional **web API layout**: controllers stay thin; domain and stepping logic live in services; EF Core handles persistence.

- **HTTP layer:** [`Controllers/BoardsController.cs`](Controllers/BoardsController.cs) — routes under `/api/boards`, maps validation exceptions to **400**, missing boards to **404**, and failed still-life search to **422** with a clear `detail`.
- **Application layer:** [`Services/BoardService.cs`](Services/BoardService.cs) — validates limits, loads and saves board JSON, coordinates transactions, and uses a **`SemaphoreSlim` per board id** so mutations for one id are serialized.
- **Domain / rules:** [`Services/ConwayEngine.cs`](Services/ConwayEngine.cs) and [`Services/ConwayRules.cs`](Services/ConwayRules.cs) — classic **B3/S23** rules on a **hard-border** grid (anything outside the rectangle is treated as dead).
- **Persistence:** [`Data/GameDbContext.cs`](Data/GameDbContext.cs) — `BoardRecord` rows with JSON payload; `EnsureCreated` runs at startup in [`Program.cs`](Program.cs).

Errors returned to API clients use **Problem Details** (`application/problem+json`). The host registers `AddProblemDetails()` so validation and problem responses stay consistent.

---

## HTTP API

### JSON model

All board payloads use **camelCase** in JSON:

| Field | Type | Description |
|-------|------|-------------|
| `width` | integer | Columns; ≥ 1 and ≤ configured max (default 256). |
| `height` | integer | Rows; same bounds as `width`. |
| `liveCells` | array | Each element: `{ "row": r, "column": c }` (zero-based, inside the board). Duplicates or out-of-range cells are rejected. |

### Endpoints

Base path: **`/api/boards`**. Unless noted, error bodies are **Problem Details** with a human-readable **`detail`**.

#### `POST /api/boards`

Creates a board from the initial pattern and stores it as the **current** generation.

| HTTP | When |
|------|------|
| **201 Created** | Body: `{ "id": "<guid>" }`. **`Location`** header points at `GET /api/boards/{id}`. |
| **400 Bad Request** | Invalid dimensions, out-of-bounds or duplicate live cells, etc. |

#### `GET /api/boards/{id}`

Returns the **persisted current** generation (does not advance the simulation).

| HTTP | When |
|------|------|
| **200 OK** | Body: `BoardStateDocument` (`width`, `height`, `liveCells`). |
| **404 Not Found** | Unknown `id`. |

#### `POST /api/boards/{id}/next`

Advances **exactly one** generation and **persists** the result.

| HTTP | When |
|------|------|
| **200 OK** | Body: new `BoardStateDocument`. |
| **404 Not Found** | Unknown `id`. |

#### `POST /api/boards/{id}/advance?generations={n}`

Advances **`n`** generations in one call and **persists**. **`n` = 0** returns the current state unchanged (still written as the same snapshot).

| HTTP | When |
|------|------|
| **200 OK** | Body: resulting `BoardStateDocument`. |
| **400 Bad Request** | `generations` negative or above `BoardGame:MaxGenerationsPerRequest` (default 10,000). |
| **404 Not Found** | Unknown `id`. |

#### `POST /api/boards/{id}/final?maxIterations={n}`

Runs up to **`n`** steps looking for a **period-1 still life** (two consecutive identical generations). If found, that state is **saved** and returned. If not found, the stored board is **left unchanged** and the API returns an error.

| HTTP | When |
|------|------|
| **200 OK** | Stable state reached. |
| **400 Bad Request** | `maxIterations` &lt; 1 or above `BoardGame:MaxFinalStateIterations` (default 100,000). |
| **404 Not Found** | Unknown `id`. |
| **422 Unprocessable Entity** | No stable state within the limit (e.g. **blinkers** and other oscillators are not “final” under this definition). |

---

## Configuration and deployment

Settings live in [`appsettings.json`](appsettings.json); [`appsettings.Development.json`](appsettings.Development.json) adjusts logging for local development. For **staging** or **production**, add environment-specific files (for example `appsettings.Production.json`) or override keys with **environment variables** and your host’s secret store—**do not** commit secrets or production connection strings to the repository.

| Key | Purpose |
|-----|---------|
| `ConnectionStrings:Boards` | SQLite database file path for board JSON. |
| `BoardGame:MaxDimension` | Maximum `width` / `height` (default 256). |
| `BoardGame:MaxGenerationsPerRequest` | Maximum `generations` for `advance` (default 10,000). |
| `BoardGame:MaxFinalStateIterations` | Maximum `maxIterations` for `final` (default 100,000). |
| `EnableSwagger` | When `true`, exposes Swagger even outside the Development environment. |

**Docker:** build and run using the included **[Dockerfile](Dockerfile)** (.NET 10). Map configuration and volumes as needed so the database file survives container restarts if you mount a volume for `boards.db` (or point `ConnectionStrings:Boards` at a mounted path).

---

## Production readiness

This section summarizes how the service behaves in a **production-minded** sense and what you would tighten for a real deployment.

**Validation and client errors.** Input is validated before persistence (`BoardState` creation and limit checks in `BoardService`). Expected client mistakes return **400** / **404** / **422** with **`detail`** text suitable for operators or UIs—not raw exception dumps.

**Unhandled failures.** ASP.NET Core’s default pipeline avoids sending stack traces to clients in typical **Production** hosting; configure the environment and optional **exception handler** middleware if you need custom Problem Details for unexpected errors. Today the project relies on framework defaults plus explicit `Problem()` mapping in controllers for known cases.

**Logging.** Default logging is configured via `appsettings` (see Development overrides). There is **no** custom application-level `ILogger` instrumentation in the hot path; for a longer-lived service you would add structured logging around persistence failures, slow `final` runs, and request boundaries.

**Security.** There is **no** authentication or authorization, per the challenge. Board JSON is deserialized into models and persisted with **EF Core** (parameterized commands—no string-concatenated SQL from user input). There are no passwords or API keys in this repo; use **User Secrets** locally and **environment variables** or a secret manager in cloud environments.

**Idempotency.** **`GET /api/boards/{id}`** is safe to repeat. **`POST …/next`**, **`…/advance`**, and **`…/final`** **mutate** stored state: repeating the same call is **not** idempotent by design (each call may advance or change resolution outcome). **`advance` with `generations=0`** rewrites the same snapshot and remains logically idempotent for that specific case.

**Dependency degradation.** If the database cannot be created or opened at startup, **`EnsureCreatedAsync`** will fail and the process will not enter a healthy serving state. There is no alternate “degraded mode” without a database—that would be a deliberate product decision (circuit breaker, read-only mode, etc.).

---

## Testing

**Automated:** `dotnet test` runs **xUnit** tests covering Conway rules, stepping, stable-state detection, SQLite persistence, and **HTTP-level integration tests** against the running pipeline (`WebApplicationFactory`).

**Manual:** **[docs/manual-tests.md](docs/manual-tests.md)** walks through Swagger-friendly JSON and PowerShell for block, blinker, and glider scenarios.

**Coverage:** The premise suggests high coverage on critical paths; this repository does not pin a numeric threshold in CI. To generate a local coverage report (requires a coverage collector package, already referenced in the test project):

```powershell
dotnet test tests\ConwayGameOfLife.Tests\ConwayGameOfLife.Tests.csproj --collect:"XPlat Code Coverage"
```

Use the generated Cobertura or other output in `TestResults/` as needed for review.

---

## Edge cases and behavior

- **Still lifes (e.g. 2×2 block):** the next generation can be **identical** to the current one. That is correct Conway behavior, not a skipped step.
- **`advance` with `generations = 0`:** returns the current board; the service still persists the same snapshot.
- **`final` and oscillators:** a **blinker** never satisfies “two consecutive generations identical”; expect **422** when no still-life is found within `maxIterations`.
- **Unknown `id`:** all board operations that take an id return **404** with a clear `detail`.
- **Hard borders:** no toroidal wrapping; neighbors outside the grid are dead.

---

## Performance and scalability

Each generation performs a **full grid scan**, so one step costs **O(width × height)** time and memory proportional to the grid and live-cell list (see [`Services/ConwayEngine.cs`](Services/ConwayEngine.cs)). **`BoardGame:*`** caps prevent accidental huge requests from dominating CPU or SQLite write time.

Concurrent requests for **different** board ids can execute in parallel; the **per-id semaphore** serializes updates that share the same id. **SQLite** is a **single-writer** store—fine for moderate traffic or demos; for higher write throughput you would typically move to a server database (for example PostgreSQL) behind the same API contract.

**Possible future improvements** (not implemented here): sparse representations for very large mostly-empty boards, caching of multi-step results, or offloading long **`final`** searches to background jobs with a job id returned to the client.

---

## Try it in PowerShell

Replace the URL if your app listens on another port.

```powershell
$base = "http://localhost:5154"
$body = @{
  width = 3
  height = 3
  liveCells = @(
    @{ row = 1; column = 0 }
    @{ row = 1; column = 1 }
    @{ row = 1; column = 2 }
  )
} | ConvertTo-Json

$r = Invoke-RestMethod -Uri "$base/api/boards" -Method Post -Body $body -ContentType "application/json"
$id = $r.id
Invoke-RestMethod -Uri "$base/api/boards/$id/next" -Method Post
```

You should see the classic **blinker**: a horizontal triple after one step from a vertical triple.
