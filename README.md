# Chubb APAC Claims Platform — Backend

Take-home assessment submission (Backend track). A claims-processing backend
covering the core claimant and claims-staff workflows described in the brief.

## Running it locally

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
cd src/ChubbClaims.Api
dotnet restore
dotnet run
```

On first run this creates a local `chubbclaims.db` SQLite file and seeds two
sample claimants, one claims officer, and one sample claim, so the API is
demoable immediately.

Open `https://localhost:<port>/swagger` (the exact port is printed in the
console on startup) for an interactive UI to exercise every endpoint.

## Architecture

A single ASP.NET Core Web API ("modular monolith") rather than multiple
microservices — see [AI_JOURNAL.md](./AI_JOURNAL.md) for the reasoning.
Organised by responsibility:

```
Domain/       Claim, Claimant, ClaimsOfficer, ClaimDocument, ClaimEvent,
              ClaimStatus, ClaimType, ClaimStateMachine
Data/         ClaimsDbContext (EF Core), DevSeeder
Services/     IClaimsService / ClaimsService — all business logic
Dtos/         Request/response shapes exposed over the API
Controllers/  Thin REST endpoints — parse, call service, map errors to HTTP
```

### Core entities

```
Claimant 1───* Claim *───1 ClaimsOfficer (nullable until picked up)
                 │
                 ├──* ClaimDocument
                 └──* ClaimEvent   (audit trail of every status change)
```

### Claim lifecycle

```
Submitted → UnderReview ⇄ AdditionalInfoRequested
                │
                ├──→ Approved → Settled
                └──→ Rejected
```

Every transition is validated against a single source of truth,
`ClaimStateMachine.CanTransition`, and every successful transition writes an
immutable `ClaimEvent` — so illegal state changes are rejected (HTTP 409) and
every legal one is fully auditable.

### Why REST here, and where Kafka would fit

Every endpoint in this submission is synchronous REST — a claims officer
approving a claim needs an immediate success/failure response, and a claimant
checking status needs a direct answer, not an eventual one. Kafka is the
right fit for what happens *after* a state change: notifying a claimant their
claim moved, feeding a reporting/analytics pipeline, or triggering a payout
workflow — none of which need to block the request that caused them. The
`ClaimEvent` write inside `ClaimsService.Transition()` is the natural place a
Kafka producer would publish from; left out of this submission to prioritise
the core lifecycle logic within the time cap (see AI_JOURNAL.md).

### Liability exposure

`GET /api/claims/exposure` sums `EstimatedAmount` across every claim **not**
in a terminal state (`Rejected` or `Settled`) — those represent money no
longer at risk (either never paid, or already paid). This is the figure a
manager would watch in real time.

## API summary

| Method & path | Purpose |
|---|---|
| `POST /api/claims` | Claimant submits a new claim |
| `GET /api/claims/{id}` | Full detail + audit trail for one claim |
| `GET /api/claims?status=&officerId=` | Staff queue / workload view |
| `POST /api/claims/{id}/pickup` | Officer picks up an unassigned claim |
| `POST /api/claims/{id}/request-info` | Officer requests more info from claimant |
| `POST /api/claims/{id}/submit-info` | Claimant responds to an info request |
| `POST /api/claims/{id}/approve` | Officer approves |
| `POST /api/claims/{id}/reject` | Officer rejects (with reason) |
| `POST /api/claims/{id}/settle` | Officer marks a claim as paid out |
| `GET /api/claims/exposure` | Total outstanding liability exposure |
| `GET /api/officers/{id}/workload` | Claim counts by status for one officer |

## What was prioritised, and what was left out

**Built:** the full claim lifecycle with enforced state transitions, an
immutable audit trail, the staff queue/workload view, and liability exposure
reporting — the parts of the brief most tied to core business logic and data
modelling.

**Left out**, in order of what I'd add next (also in AI_JOURNAL.md):
Kafka event publishing, authentication (endpoints currently trust the caller
to pass a valid officer/claimant ID), EF Core migrations in place of
`EnsureCreated`, pagination on list endpoints, and automated tests.

## AI usage

See [AI_JOURNAL.md](./AI_JOURNAL.md) for the running log of what was asked,
accepted, challenged, and overridden throughout the build.
