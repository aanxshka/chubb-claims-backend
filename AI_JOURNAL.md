# AI Working Journal

Working with Claude (Anthropic) throughout, primarily for code generation and
as a sounding board for architecture decisions. This log captures the real
decision points - not a transcript of every prompt.

## Setup & architecture

**Asked:** Whether to split the backend into multiple services or keep it as
one.
**Accepted:** A single "modular monolith" - one deployable app, internally
organised by responsibility (Domain / Data / Services / Controllers).
**Reasoning I agreed with:** Splitting into services under a 5-hour cap trades
demonstrable business logic for infrastructure plumbing (service discovery,
inter-service networking) that isn't what's being assessed. Kept the code
structured so module boundaries (Claims, Officers) could become service
boundaries later - noted this explicitly for the walkthrough.

## Claim lifecycle / state machine

**Asked:** To design the claim state machine given the brief's requirement
that claimants can "provide additional information when asked."
**Accepted:** Submitted -> UnderReview -> (AdditionalInfoRequested <->
UnderReview) -> Approved/Rejected -> Settled, implemented as a static lookup
table (`ClaimStateMachine`) rather than scattered if/else checks.
**Challenged:** The AI initially had transition rules inline in service methods; 
I asked for them centralized into one ClaimStateMachine class so the whole 
lifecycle is readable in one place.
**Overrode:** I kept the AI's proposed lifecycle as-is — 
it matched the brief's requirement for an 'additional info requested' state, 
so I didn't see a reason to change it.

## Data layer

**Asked:** For a persistence approach that requires zero external setup so the
app runs with a single `dotnet run`.
**Accepted:** SQLite via EF Core, `EnsureCreated()` instead of a full
migrations pipeline.
**Reasoning I agreed with:** Migrations are the "correct" production pattern,
but generating and reviewing them costs time this assessment doesn't reward
compared to demonstrating the business logic itself. Documented this
trade-off explicitly so it reads as a deliberate choice, not an oversight.
**What I'd change with more time:** Move to EF Core migrations + Postgres, so
schema evolution is tracked and the DB matches what Chubb would actually run
in production.

## Audit trail / events

**Asked:** How to represent "what happened to this claim and when" for audit
purposes, and how that would connect to Kafka given the brief mentions it as
a communication technology.
**Accepted:** A `ClaimEvent` table that's written automatically inside the
same `Transition()` method that changes status - so it's structurally
impossible to change a claim's status without an audit record. Left the
actual Kafka producer out of scope given the time cap, but structured
`RecordEvent` as the natural place to add a broker publish call.
**Overrode:** I decided not to implement a full Kafka producer given the time cap, 
and confirmed with the AI that documenting where it would plug in was a reasonable 
trade-off to state explicitly rather than leave unaddressed.

## API surface

**Asked:** For thin controllers with all business logic in a service layer.
**Accepted:** Controllers only parse requests, call `IClaimsService`, and map
exceptions to HTTP status codes (409 for illegal transitions, 404 for missing
records) via one shared `Handle()` helper.
**Reasoning I agreed with:** Keeps business rules testable independent of
HTTP, and keeps the controller code honest about what it is - routing, not
logic.

## What I'd tackle next with more time
- Real Kafka integration: publish a `ClaimStatusChanged` event on every
  transition, so downstream services (notifications, reporting) could
  subscribe without polling the claims API.
- Authentication/authorization - right now any caller can act as any officer
  by passing an ID; a real system would derive identity from a token.
- EF Core migrations instead of `EnsureCreated`, for real schema versioning.
- Pagination and filtering on `GET /api/claims` - currently returns
  everything matching a filter with no paging.
- Automated tests around `ClaimStateMachine` and `ClaimsService` - none were
  written given the time cap; this is the first thing I'd add.
