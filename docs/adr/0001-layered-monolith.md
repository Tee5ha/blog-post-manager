# 1. A layered monolith, not microservices

## Context

The brief asks for a CRUD API with validation, logging, a database and tests. There is one bounded context (posts, with users and tags around it) and one team. Microservices would add network hops, distributed transactions and deployment work without solving a problem this product has.

## Decision

One ASP.NET Core API split into four projects with dependencies pointing inward:

- `Domain`: entities and their rules, with no framework references.
- `Application`: use cases (`PostService`, `AuthService`, `AssistService`), interfaces, DTOs, validators and hand-written mapping.
- `Infrastructure`: EF Core, repositories, token and password services, content assistants.
- `Api`: controllers, middleware and composition.

There is no MediatR and no AutoMapper. A service method is a plain method call, and mapping is a few lines of code that the compiler checks.

## Consequences

- Business rules are unit-tested without a database or web host.
- Swapping PostgreSQL, the token format or the AI provider touches one project.
- Scaling is vertical, or horizontal behind a load balancer, which this workload allows. Splitting a service out later starts from a clean seam, because each layer already talks through interfaces.
