# Architecture — Talent Recruitment Platform

## Project overview

The Talent Recruitment Platform is an AI-powered recruitment and talent
management system. It is being built as a university Software Architecture group
assignment to demonstrate a clean, well-structured application design.

The system's eventual goal is to support the end-to-end hiring workflow —
publishing roles, receiving and screening candidates, and assisting recruiters
with AI-based matching and ranking. This document describes the **target
architecture** the codebase is being shaped toward, and clearly marks what is
actually implemented in the current stage.

The technology stack is:

- **Backend:** C# and ASP.NET Core 10 Web API (controller-based)
- **Frontend:** React, Vite, and TypeScript
- **Database (later stages):** Azure SQL / SQL Server with Entity Framework Core
- **API documentation:** Swagger / OpenAPI
- **Architecture style:** Layered modular monolith

## Layered modular monolith architecture

The platform is designed as a **layered modular monolith**: a single deployable
application internally organised into distinct, ordered layers and — as features
grow — into feature modules (for example: Jobs, Candidates, Applications,
Matching). Each layer has a single responsibility and depends only on the layer
directly beneath it. Modules are separated by clear boundaries so the monolith
stays maintainable and could, if ever needed, be decomposed later.

The intended dependency flow is top-to-bottom:

```
┌─────────────────────────────────────────────────────────┐
│  Frontend layer (React + Vite + TypeScript)              │
│  Browser SPA — calls the API over HTTP(S)                │
└───────────────────────────┬─────────────────────────────┘
                            │  JSON / REST
┌───────────────────────────▼─────────────────────────────┐
│  API / Controller layer (ASP.NET Core controllers)       │
│  HTTP concerns: routing, model binding, status codes     │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  Application / Service layer                              │
│  Use cases, orchestration, validation, business rules    │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  Domain layer                                            │
│  Entities, value objects, domain logic (no dependencies) │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  Infrastructure / Data-access layer                      │
│  EF Core repositories, external-service clients          │
└──────────────┬───────────────────────────┬──────────────┘
              │                           │
┌──────────────▼──────────┐   ┌────────────▼─────────────────┐
│  Database layer         │   │  External-service integration │
│  Azure SQL / SQL Server │   │  layer (AI, email, storage…)  │
└─────────────────────────┘   └───────────────────────────────┘
```

### Frontend layer

A React single-page application built with Vite and TypeScript. It is the user's
entry point and communicates with the backend exclusively over HTTP(S) using the
REST API. The backend base URL is supplied through the `VITE_API_BASE_URL`
environment variable rather than being hardcoded, so the same build can target
different environments. In the current stage this layer renders a landing page
and a health-check button that verifies backend connectivity.

### API / Controller layer

ASP.NET Core controllers form the HTTP boundary of the backend. This layer is
responsible strictly for web concerns: routing, model binding, content
negotiation, and translating results into HTTP responses and status codes. It
contains no business logic; it delegates downward to the application layer.
Controllers are attribute-routed (`[ApiController]`, `[Route("api/[controller]")]`),
and minimal-API endpoints are intentionally not used for business functionality.

### Application / Service layer

The application layer expresses the system's **use cases** — the operations the
platform offers (e.g. "publish a job", "screen a candidate"). It orchestrates
domain objects, enforces business rules and validation, and coordinates calls to
infrastructure. It depends on the domain layer and on abstractions
(interfaces) of infrastructure, never on concrete infrastructure. *Not yet
implemented in Stage 0.*

### Domain layer

The domain layer is the heart of the system: entities, value objects, and the
core business rules that are true regardless of database or framework. It has no
outward dependencies, which keeps the business model pure and testable. *Not yet
implemented in Stage 0.*

### Infrastructure / Data-access layer

This layer implements the abstractions defined higher up. It will host Entity
Framework Core `DbContext`, repositories, and clients for external services. It
is the only layer that knows about databases, HTTP clients to third parties, or
file storage, isolating those concerns from the rest of the system. *Not yet
implemented in Stage 0.*

### Database layer

Persistent storage using Azure SQL / SQL Server, accessed through Entity
Framework Core. Schema, migrations, and entities are deferred to a later stage.
The database is reached only via the infrastructure layer. *Not yet implemented
in Stage 0.*

### External-service integration layer

Integrations with services outside the application — AI/ML providers for
candidate matching and ranking, email/notification providers, and file/blob
storage for résumés. Each integration will sit behind an interface owned by the
application layer, so providers can be swapped or mocked. *Not yet implemented
in Stage 0.*

## Why this architecture was selected

- **Separation of concerns.** Each layer has one job, which makes the code easier
  to understand, test, and change. HTTP concerns, business rules, and data access
  do not bleed into one another.
- **Testability.** Because the domain and application layers depend on
  abstractions rather than concrete infrastructure, they can be unit-tested
  without a database or network.
- **Maintainability and onboarding.** A clear, conventional layering is easy for a
  student team to reason about and divide work across.
- **Right-sized for the problem.** A single deployable unit keeps local
  development, debugging, and deployment simple while still enforcing internal
  boundaries through modules and layers.
- **Evolvability.** Modular boundaries mean individual modules could later be
  extracted into separate services *if* real scaling pressure ever demanded it —
  without paying that cost up front.

## Why microservices were rejected for this prototype

- **Operational overhead.** Microservices require service discovery, inter-service
  networking, distributed configuration, independent deployment pipelines, and
  distributed monitoring — a large amount of infrastructure work unrelated to the
  assignment's learning goals.
- **Distributed-systems complexity.** Cross-service transactions, eventual
  consistency, retries, and network partitions add failure modes that are
  unnecessary for a prototype and would dominate development time.
- **Team size and timeframe.** A student group over an academic term is far more
  productive shipping one well-structured application than coordinating many
  independently deployed services.
- **Unknown boundaries.** Correct service boundaries emerge from understanding the
  domain. Committing to them prematurely risks expensive, chatty splits. A modular
  monolith lets boundaries firm up inside one codebase first.
- **Simple, reversible.** The modular monolith keeps the option open: if a genuine
  need appears, a module can be promoted to a service later. The reverse — merging
  premature microservices — is far harder.

## Current Stage 0 limitations

Stage 0 delivers only the project foundation. The following are intentionally
**not** implemented yet:

- No authentication or authorization.
- No Entity Framework Core, database entities, migrations, or connection strings.
- No application/service, domain, or infrastructure layers in code (they are
  described here as the target design only).
- No recruitment features (jobs, candidates, applications, matching).
- No AI/ML features or external-service integrations.
- No design patterns beyond the default controller structure.
- The only backend endpoint is `GET /api/health`, which returns a static status
  payload.
- The frontend provides a landing page and a backend connectivity check only.
- HTTPS redirection is enforced outside the Development environment; in
  Development the API is reachable over plain HTTP to avoid dev-certificate
  friction for the local SPA (HTTPS remains available via Kestrel).
