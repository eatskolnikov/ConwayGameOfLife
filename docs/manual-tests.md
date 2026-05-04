# Manual test plan — Conway Game of Life API

This document lists **happy-path** checks only: each case expects success (**2xx**) with concrete board payloads so you can verify behavior without hand-simulating Conway steps. It does **not** cover validation failures (`400`), missing boards (`404`), failed final resolution (`422`), configuration limits, persistence-after-restart drills, or exploratory Swagger UI flows — add separate cases if you need those.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) installed.
- From the repo root, run:

```powershell
dotnet run
```

- Default HTTP URL (see `Properties/launchSettings.json`): **`http://localhost:5154`**. If you use another host/port, set `$base` accordingly in the snippets below.

## Conventions

Each test case uses this shape:

| Field | Meaning |
|-------|---------|
| **ID** | Stable identifier (`TC-xx`). |
| **Goal** | What this step proves. |
| **Endpoint** | HTTP method and path (path parameters shown as `{id}` — substitute the GUID from the prior step). |
| **Request** | Example PowerShell you can paste (adjust `$base` / `$id`). |
| **Expected status** | HTTP status code. |
| **Expected body / headers** | What to assert on the response. |
| **Pass criteria** | Checkboxes you tick when satisfied. |
| **Result** | Record outcome when you run the suite. |

**JSON shape:** Board bodies use camelCase: `width`, `height`, `liveCells` where each cell is `{ "row": r, "column": c }` (zero-based).

## Glossary

**Still life (for `POST …/final`):** The API treats “stable” as **two identical consecutive generations** (period 1). Patterns that oscillate with period &gt; 1 (e.g. blinker) never satisfy that rule within `final`. See `TryAdvanceUntilStable` in `Services/ConwayEngine.cs`.

---

## Block — still life (2×2 live region on a 4×4 board)

Live cells: `(1,1)`, `(1,2)`, `(2,1)`, `(2,2)`.

### TC-01 — Pre-flight: OpenAPI document reachable

- **Goal:** Confirm the API is up and Swagger’s OpenAPI JSON is served.
- **Endpoint:** `GET /swagger/v1/swagger.json`
- **Request:**

```powershell
$base = "http://localhost:5154"
$r = Invoke-RestMethod -Uri "$base/swagger/v1/swagger.json" -Method Get
$r.info.title
```

- **Expected status:** `200`
- **Expected body / headers:** Parsed JSON has `info.title` equal to **`Conway Game of Life API`** (or contains that substring).
- **Pass criteria:**
  - [ ] Response succeeds without TLS/certificate errors (HTTP profile).
  - [ ] `info.title` matches expectation.
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

---

### TC-02 — Create board (block)

- **Goal:** Upload initial block; receive id and `Location`.
- **Endpoint:** `POST /api/boards`
- **Request:**

```powershell
$base = "http://localhost:5154"
$body = @{
  width = 4
  height = 4
  liveCells = @(
    @{ row = 1; column = 1 }
    @{ row = 1; column = 2 }
    @{ row = 2; column = 1 }
    @{ row = 2; column = 2 }
  )
} | ConvertTo-Json
$resp = Invoke-WebRequest -Uri "$base/api/boards" -Method Post -Body $body -ContentType "application/json"
$created = $resp.Content | ConvertFrom-Json
$blockId = $created.id
$blockId
$resp.Headers["Location"]
```

- **Expected status:** `201 Created`
- **Expected body / headers:** Body is `{ "id": "<guid>" }`. **`Location`** header is present and ends with **`/api/boards/<same-guid>`** (same host as `$base`).
- **Pass criteria:**
  - [ ] Status is 201.
  - [ ] `id` is a non-empty GUID string.
  - [ ] `Location` references `GET /api/boards/{id}` for that id.
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

Store **`$blockId`** for TC-03–TC-06.

---

### TC-03 — Get board (unchanged snapshot)

- **Goal:** Read persisted current generation; matches upload.
- **Endpoint:** `GET /api/boards/{id}`
- **Request:**

```powershell
$base = "http://localhost:5154"
# $blockId from TC-02
Invoke-RestMethod -Uri "$base/api/boards/$blockId" -Method Get
```

- **Expected status:** `200 OK`
- **Expected body:** `width=4`, `height=4`, `liveCells` has exactly four entries: `(1,1)`, `(1,2)`, `(2,1)`, `(2,2)` (order may vary).
- **Pass criteria:**
  - [ ] Dimensions are 4×4.
  - [ ] Live cell set matches the block exactly.
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

---

### TC-04 — Next generation (still life invariant)

- **Goal:** One Conway step leaves a still-life unchanged.
- **Endpoint:** `POST /api/boards/{id}/next`
- **Request:**

```powershell
$base = "http://localhost:5154"
Invoke-RestMethod -Uri "$base/api/boards/$blockId/next" -Method Post
```

- **Expected status:** `200 OK`
- **Expected body:** Same live set as TC-03 (still the 2×2 block).
- **Pass criteria:**
  - [ ] Response body matches TC-03 `liveCells` set (ignoring order).
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

---

### TC-05 — Advance many generations

- **Goal:** Multi-step advance keeps still-life fixed.
- **Endpoint:** `POST /api/boards/{id}/advance?generations=10`
- **Request:**

```powershell
$base = "http://localhost:5154"
Invoke-RestMethod -Uri "$base/api/boards/$blockId/advance?generations=10" -Method Post
```

- **Expected status:** `200 OK`
- **Expected body:** Same block as TC-03.
- **Pass criteria:**
  - [ ] Live cells still exactly `(1,1)`, `(1,2)`, `(2,1)`, `(2,2)`.
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

---

### TC-06 — Final (already stable)

- **Goal:** `final` finds stable state immediately and persists it.
- **Endpoint:** `POST /api/boards/{id}/final?maxIterations=5`
- **Request:**

```powershell
$base = "http://localhost:5154"
Invoke-RestMethod -Uri "$base/api/boards/$blockId/final?maxIterations=5" -Method Post
```

- **Expected status:** `200 OK`
- **Expected body:** Same block pattern as TC-03.
- **Pass criteria:**
  - [ ] Status 200 (not 422).
  - [ ] Body matches the block still-life.
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

---

## Blinker — period-2 oscillator (3×3 board)

Vertical phase: column 1, rows 0–2. After one step: horizontal middle row.

### TC-07 — Create board (vertical blinker)

- **Goal:** Upload vertical blinker; capture new id.
- **Endpoint:** `POST /api/boards`
- **Request:**

```powershell
$base = "http://localhost:5154"
$body = @{
  width = 3
  height = 3
  liveCells = @(
    @{ row = 0; column = 1 }
    @{ row = 1; column = 1 }
    @{ row = 2; column = 1 }
  )
} | ConvertTo-Json
$r = Invoke-RestMethod -Uri "$base/api/boards" -Method Post -Body $body -ContentType "application/json"
$blinkerId = $r.id
$blinkerId
```

- **Expected status:** `201 Created`
- **Expected body:** `{ "id": "<guid>" }`
- **Pass criteria:**
  - [ ] 201 and valid GUID.
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

Use **`$blinkerId`** for TC-08–TC-09.

---

### TC-08 — Next (vertical → horizontal)

- **Goal:** Single step flips blinker to horizontal phase.
- **Endpoint:** `POST /api/boards/{id}/next`
- **Request:**

```powershell
$base = "http://localhost:5154"
$h = Invoke-RestMethod -Uri "$base/api/boards/$blinkerId/next" -Method Post
$h.liveCells
```

- **Expected status:** `200 OK`
- **Expected body:** Three live cells: **`(1,0)`**, **`(1,1)`**, **`(1,2)`** (middle row).
- **Pass criteria:**
  - [ ] Exactly three cells on row 1, columns 0–2.
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

Optional — capture expected set for TC-09:

```powershell
$horizontalPhase = $h.liveCells | Sort-Object row, column
```

---

### TC-09 — Advance by 2 (periodicity)

- **Goal:** From horizontal phase, advancing **2** generations returns to the **horizontal** phase again (period 2).
- **Endpoint:** `POST /api/boards/{id}/advance?generations=2`
- **Request:**

```powershell
$base = "http://localhost:5154"
$after = Invoke-RestMethod -Uri "$base/api/boards/$blinkerId/advance?generations=2" -Method Post
$after.liveCells | Sort-Object row, column
```

- **Expected status:** `200 OK`
- **Expected body:** Same live set as **TC-08** horizontal phase: `(1,0)`, `(1,1)`, `(1,2)`.
- **Pass criteria:**
  - [ ] Sorted `liveCells` match TC-08 (compare sets; order ignored).
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

---

## Glider — lightweight spaceship (6×6 board)

Canonical pattern (generation 0), top-left oriented:

`(0,1)`, `(1,2)`, `(2,0)`, `(2,1)`, `(2,2)`

After **4** generations the pattern translates by **(+1 row, +1 column)** on this finite board.

### TC-10 — Create board (glider)

- **Goal:** Upload glider; capture id.
- **Endpoint:** `POST /api/boards`
- **Request:**

```powershell
$base = "http://localhost:5154"
$body = @{
  width = 6
  height = 6
  liveCells = @(
    @{ row = 0; column = 1 }
    @{ row = 1; column = 2 }
    @{ row = 2; column = 0 }
    @{ row = 2; column = 1 }
    @{ row = 2; column = 2 }
  )
} | ConvertTo-Json
$r = Invoke-RestMethod -Uri "$base/api/boards" -Method Post -Body $body -ContentType "application/json"
$gliderId = $r.id
$gliderId
```

- **Expected status:** `201 Created`
- **Expected body:** `{ "id": "<guid>" }`
- **Pass criteria:**
  - [ ] 201 and valid GUID.
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

---

### TC-11 — Advance by 4 (glider translation)

- **Goal:** One full glider period moves the pattern diagonally by one cell on this grid.
- **Endpoint:** `POST /api/boards/{id}/advance?generations=4`
- **Request:**

```powershell
$base = "http://localhost:5154"
$g = Invoke-RestMethod -Uri "$base/api/boards/$gliderId/advance?generations=4" -Method Post
$g.liveCells.Count
$g.liveCells | Sort-Object row, column
```

- **Expected status:** `200 OK`
- **Expected body:** Exactly **5** live cells with coordinates:

| row | column |
|-----|--------|
| 1 | 2 |
| 2 | 3 |
| 3 | 1 |
| 3 | 2 |
| 3 | 3 |

- **Pass criteria:**
  - [ ] `liveCells.Count -eq 5`
  - [ ] Set matches the table above (order ignored).
- **Result:** `[ ] pass` / `[ ] fail` — Notes: ___________________

---

## Coverage checklist

After running TC-01–TC-11:

| Endpoint | Exercised (happy path) |
|----------|-------------------------|
| `GET /swagger/v1/swagger.json` | TC-01 |
| `POST /api/boards` | TC-02, TC-07, TC-10 |
| `GET /api/boards/{id}` | TC-03 |
| `POST /api/boards/{id}/next` | TC-04, TC-08 |
| `POST /api/boards/{id}/advance` | TC-05, TC-09, TC-11 |
| `POST /api/boards/{id}/final` | TC-06 |

---

## Out of scope (this revision)

- Negative tests and HTTP error codes (`400`, `404`, `422`).
- Limits from `appsettings.json` (`BoardGame:MaxDimension`, `MaxGenerationsPerRequest`, `MaxFinalStateIterations`).
- Restart/crash persistence drill (SQLite file survives — verify separately if needed).
- Swagger UI click-through (TC-01 only hits the JSON URL).
