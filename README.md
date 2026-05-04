# Conway Game of Life API

HTTP API for [Conway’s Game of Life](https://en.wikipedia.org/wiki/Conway%27s_Game_of_Life): upload a finite grid, advance generations, and optionally resolve a **still-life** final state (two identical consecutive generations). Board state is stored in **SQLite** so it survives process restarts.

The app and tests target **.NET 10** (`net10.0`). The `Dockerfile` uses the official **.NET 10** ASP.NET runtime and SDK base images.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Run locally

From the repository root (folder that contains `ConwayGameOfLife.csproj`):

```powershell
dotnet run
```

By default the dev profile listens on **http://localhost:5154** and **https://localhost:7049** (see `Properties/launchSettings.json`). With `ASPNETCORE_ENVIRONMENT=Development`, **Swagger UI** is at `/swagger` (for example `http://localhost:5154/swagger`). The OpenAPI JSON document is at `/swagger/v1/swagger.json`. To show Swagger outside Development, set configuration **`EnableSwagger`** to `true` (for example in environment variables or `appsettings`).

### Postman

Import **`postman/ConwayGameOfLife.postman_collection.json`** into Postman. Set the collection variable **`baseUrl`** if your app listens elsewhere. Run **Create board** first; a test script saves **`boardId`** for the other requests in the **Boards** folder.

On first run, EF Core creates **`boards.db`** in the current working directory (connection string `Boards` in `appsettings.json`). Override the path by changing the connection string or using environment-specific configuration.

### Run tests

```powershell
dotnet test tests\ConwayGameOfLife.Tests\ConwayGameOfLife.Tests.csproj
```

## JSON model

All board payloads use the same shape (camelCase in JSON):

| Field        | Type              | Description |
|-------------|-------------------|-------------|
| `width`     | integer           | Columns; must be ≥ 1 and ≤ configured max (default 256). |
| `height`    | integer           | Rows; same constraints as width. |
| `liveCells` | array of objects  | Each cell: `{ "row": r, "column": c }` — zero-based, inside the rectangle. Duplicates or out-of-range cells are rejected. |

## Endpoints

Base route: **`/api/boards`**. Errors use **Problem Details** (`application/problem+json`) with a `detail` message unless noted.

### `POST /api/boards`

Uploads an initial pattern and stores it as the **current** generation.

| HTTP | When |
|------|------|
| **201 Created** | Board created. Body: `{ "id": "<guid>" }`. `Location` points at `GET` for that id. |
| **400 Bad Request** | Invalid dimensions, out-of-bounds or duplicate live cells, or other validation failure (`detail` explains). |

### `GET /api/boards/{id}`

Returns the **persisted current** state for the board (does not advance).

| HTTP | When |
|------|------|
| **200 OK** | Body: full `BoardStateDocument` (`width`, `height`, `liveCells`). |
| **404 Not Found** | Unknown `id`. |

### `POST /api/boards/{id}/next`

Advances **exactly one** Conway generation and **saves** the new state.

| HTTP | When |
|------|------|
| **200 OK** | Body: new `BoardStateDocument`. |
| **404 Not Found** | Unknown `id`. |

### `POST /api/boards/{id}/advance?generations={n}`

Advances **`n`** generations in one step and **saves**. **`n` = 0** returns the current state unchanged (still persisted as the same snapshot).

| HTTP | When |
|------|------|
| **200 OK** | Body: resulting `BoardStateDocument`. |
| **400 Bad Request** | `generations` negative or above configured max per request (default 10,000 in `appsettings.json` → `BoardGame:MaxGenerationsPerRequest`). |
| **404 Not Found** | Unknown `id`. |

### `POST /api/boards/{id}/final?maxIterations={n}`

Runs up to **`n`** steps looking for a **stable** board: **two consecutive generations identical** (still-life). If found, that stable state is **saved** and returned. If not found within the limit, the stored board is **left unchanged** and the API reports failure.

| HTTP | When |
|------|------|
| **200 OK** | Stable state reached; body: `BoardStateDocument`. |
| **400 Bad Request** | `maxIterations` &lt; 1 or above configured cap (`BoardGame:MaxFinalStateIterations`, default 100,000). |
| **404 Not Found** | Unknown `id`. |
| **422 Unprocessable Entity** | No stable state within `maxIterations` generations. Message notes that **oscillators are not treated as final** (only exact repeat of the immediately previous generation ends the search). |

## Configuration (`appsettings.json`)

- **`ConnectionStrings:Boards`** — SQLite database file for board JSON.
- **`BoardGame:MaxDimension`** — max width/height (default 256).
- **`BoardGame:MaxGenerationsPerRequest`** — cap for `advance` (default 10,000).
- **`BoardGame:MaxFinalStateIterations`** — cap for `final` (default 100,000).

## Quick check (PowerShell)

Replace the URL if your app uses a different port.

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

You should get the classic blinker oscillation: a vertical triple becomes horizontal after one step.
