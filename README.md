# Editique

[![CI](https://github.com/Tee5ha/blog-post-manager/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/Tee5ha/blog-post-manager/actions/workflows/ci.yml)

Editique is a full-stack blog post manager. An ASP.NET Core 10 REST API on PostgreSQL handles posts, accounts and concurrency. A React 19 + TypeScript app gives it the look of a financial newspaper. You can browse, search and filter posts, read them as long-form articles, and write them in a Markdown editor with validation, autosave and optional AI suggestions. Everything runs with one Docker command.

| Front page | Reading a post |
| --- | --- |
| ![Front page with a lead story and an asymmetric grid of posts](docs/screenshots/home.png) | ![A post with a drop cap, an engraved cover and a table of contents](docs/screenshots/post.png) |
| **Editor showing validation** | **Night edition** |
| ![The post editor with title and content errors](docs/screenshots/editor-validation.png) | ![The front page in the dark theme](docs/screenshots/home-dark.png) |

## Contents

1. [Quick start](#quick-start)
2. [Local development](#local-development)
3. [Requirements traceability](#requirements-traceability)
4. [Additional features](#additional-features)
5. [Architecture](#architecture)
6. [Design decisions and trade-offs](#design-decisions-and-trade-offs)
7. [Visual design](#visual-design)
8. [Security](#security)
9. [Testing](#testing)
10. [API summary](#api-summary)
11. [How I used AI tools](#how-i-used-ai-tools)
12. [Known limitations and next steps](#known-limitations-and-next-steps)

## Quick start

You need Docker Desktop (or Docker Engine with Compose v2).

```bash
git clone https://github.com/Tee5ha/blog-post-manager.git
cd blog-post-manager
docker compose up --build
```

When the three containers report healthy:

| What | URL |
| --- | --- |
| Web app | http://localhost:8080 |
| API reference (Scalar) | http://localhost:8080/scalar/v1 |
| OpenAPI document | http://localhost:8080/openapi/v1.json |
| Health | http://localhost:8080/health/live and `/health/ready` |

The database is migrated and seeded on first start with 12 posts (two of them drafts) and two accounts:

| Role | Email | Password |
| --- | --- | --- |
| Admin (can edit any post) | `admin@example.com` | `Admin#Demo2026` |
| Writer | `writer@example.com` | `Writer#Demo2026` |

You can also create your own account from the **Create account** link. To start from an empty database, run `docker compose down -v`.

## Local development

Prerequisites: .NET SDK 10, Node.js 24, Docker.

```bash
# 1. Database only (PostgreSQL on localhost:5433)
docker compose up -d db

# 2. API on http://localhost:5080 (migrates and seeds in Development)
cd backend
dotnet run --project src/BlogManager.Api --launch-profile http

# 3. Web app on http://localhost:5173 (proxies /api to the API)
cd frontend
npm install
npm run dev
```

In Development the API generates a temporary JWT signing key, so no secrets are needed. Useful scripts:

| Command | Where | What it does |
| --- | --- | --- |
| `dotnet test --project tests/BlogManager.UnitTests` | `backend` | Unit tests |
| `dotnet test --project tests/BlogManager.IntegrationTests` | `backend` | Integration tests (starts PostgreSQL in Docker) |
| `npm run lint`, `npm run typecheck`, `npm test` | `frontend` | ESLint, TypeScript, Vitest |
| `npm run gen:api` | `frontend` | Regenerates `src/lib/api/schema.d.ts` from the running API |
| `npx playwright test --project=chromium` | `e2e` | End-to-end and accessibility tests against `docker compose` |
| `npx playwright test --project=screenshots` | `e2e` | Regenerates the screenshots in this README |

### Configuration

The API reads configuration from `appsettings.json`, environment variables (use `__` for nesting) or user-secrets. Docker Compose reads overrides from a `.env` file; see [`.env.example`](.env.example).

| Variable | Default | Purpose |
| --- | --- | --- |
| `ConnectionStrings__Blog` | localhost:5433 in Development | PostgreSQL connection string |
| `Jwt__SigningKey` | generated in Development | HMAC key for access tokens, at least 32 bytes. Required outside Development |
| `Jwt__AccessTokenMinutes`, `Jwt__RefreshTokenDays` | `15`, `7` | Token lifetimes |
| `Database__MigrateOnStartup`, `Database__Seed` | `true` in Development and Docker | Apply migrations and seed demo data at startup |
| `Auth__RefreshCookieSecure` | `true` (`false` for local HTTP) | Marks the refresh cookie `Secure` |
| `Cors__AllowedOrigins__0` | `http://localhost:5173` in Development | Allowed browser origins (not needed behind nginx) |
| `RateLimiting__AuthPermitLimit`, `__WritePermitLimit`, `__AssistPermitLimit` | `10`, `60`, `10` per minute | Rate limits per user or IP |
| `AI__Provider`, `AI__ApiKey` | `heuristic`, empty | Set `anthropic` and a key to use the LLM assistant |
| `OpenApi__Enabled` | `false` (always on in Development) | Serve `/openapi/v1.json` and `/scalar/v1` |
| `Logging__Json` | `true` (`false` in Development) | Structured JSON logs instead of console text |
| `POSTGRES_PASSWORD`, `JWT_SIGNING_KEY`, `AI_PROVIDER`, `AI_API_KEY` | see `.env.example` | Compose-level overrides |
| `VITE_API_URL` | `/api` | API base URL for the web app build |

## Requirements traceability

Items marked **Bonus** were optional in the brief.

| Requirement | How it is met | Where |
| --- | --- | --- |
| **REST API in any language** | ASP.NET Core 10 Web API with versioned routes under `/api/v1` | [`backend/src/BlogManager.Api`](backend/src/BlogManager.Api) |
| CRUD for posts | `GET` list and detail, `POST`, `PUT`, `DELETE`, plus restore | [`PostsController.cs`](backend/src/BlogManager.Api/Controllers/PostsController.cs), [`PostService.cs`](backend/src/BlogManager.Application/Posts/PostService.cs) |
| Error handling | RFC 9457 problem details for every error, including validation, 404, 409, 412, 428 and 429. Each carries `traceId` and `correlationId`. Unhandled exceptions are logged and return a generic 500 | [`GlobalExceptionHandler.cs`](backend/src/BlogManager.Api/Http/GlobalExceptionHandler.cs), [`ProblemDetailsSetup.cs`](backend/src/BlogManager.Api/Http/ProblemDetailsSetup.cs) |
| Logging | Serilog request logging and structured JSON logs. A correlation ID is accepted or generated per request and attached to every log line. Passwords, tokens, cookies and post bodies are never logged | [`Program.cs`](backend/src/BlogManager.Api/Program.cs), [`CorrelationIdMiddleware.cs`](backend/src/BlogManager.Api/Http/CorrelationIdMiddleware.cs) |
| Input validation | FluentValidation for every request, with field-keyed error messages. Domain invariants are enforced again in the entities | [`Posts/Validators.cs`](backend/src/BlogManager.Application/Posts/Validators.cs), [`Post.cs`](backend/src/BlogManager.Domain/Posts/Post.cs) |
| SOLID principles | Layers depend inward through interfaces. Services have one job each. New AI providers plug in without changing callers (`IContentAssistant`). Resource-based authorization sits outside the services | [Architecture](#architecture), [ADR 1](docs/adr/0001-layered-monolith.md) |
| Database | PostgreSQL 17 with EF Core 10 migrations, snake_case naming, indexes, a soft-delete filter and `xmin` concurrency | [`Persistence/`](backend/src/BlogManager.Infrastructure/Persistence) |
| Unit tests | 192 xUnit tests over Domain and Application, with 92.5% line and 88.7% branch coverage | [`BlogManager.UnitTests`](backend/tests/BlogManager.UnitTests) |
| **Bonus:** Docker | Multi-stage, non-root images with health checks. Compose runs the database, API and nginx | [`docker-compose.yml`](docker-compose.yml), [`backend/Dockerfile`](backend/Dockerfile), [`frontend/Dockerfile`](frontend/Dockerfile) |
| **React UI** | React 19, TypeScript in strict mode, Vite | [`frontend/src`](frontend/src) |
| Form to add a post | One editor for create and edit, validated on blur and on submit | [`PostEditor.tsx`](frontend/src/features/posts/editor/PostEditor.tsx), [`NewPostPage.tsx`](frontend/src/features/posts/NewPostPage.tsx) |
| Form to update a post | The same editor, loaded with the post and its ETag, with conflict handling | [`EditPostPage.tsx`](frontend/src/features/posts/EditPostPage.tsx) |
| Delete a post | Confirm dialog, optimistic removal and an Undo toast | [`useDeleteWithUndo.ts`](frontend/src/features/posts/useDeleteWithUndo.ts), [`PostPage.tsx`](frontend/src/features/posts/PostPage.tsx) |
| Responsive list or grid | An asymmetric front-page grid with a lead story, or a compact index list. The choice is remembered. Layouts adapt from phone to desktop widths | [`HomePage.tsx`](frontend/src/features/posts/HomePage.tsx), [`StoryCard.tsx`](frontend/src/features/posts/components/StoryCard.tsx) |
| React state management | TanStack Query for server state, Context + `useReducer` for the session, a reducer-based form hook, URL params for filters | [ADR 6](docs/adr/0006-state-management.md), [`queries.ts`](frontend/src/features/posts/queries.ts), [`AuthProvider.tsx`](frontend/src/features/auth/AuthProvider.tsx), [`usePostForm.ts`](frontend/src/features/posts/editor/usePostForm.ts) |
| **Bonus:** React Router (home, add, view) | Data router with lazy routes: `/`, `/posts/new`, `/posts/:slug`, plus edit, my posts, sign in, register and 404 | [`router.tsx`](frontend/src/app/router.tsx) |
| **README:** how to run | [Quick start](#quick-start), [Local development](#local-development) | This file |
| README: design choices | [Design decisions](#design-decisions-and-trade-offs) and seven ADRs | [`docs/adr`](docs/adr) |
| README: additional features | [Additional features](#additional-features) | This file |

## Additional features

- **Accounts and ownership:** registration, sign-in, refresh-token rotation with reuse detection, lockout after repeated failures. Only the author or an admin can edit or delete a post.
- **Library of saved posts and private notes:** signed-in readers can save any post and keep a private note on it, written in a panel beside the article and saved automatically. **Library** lists saved posts and notes. Notes are visible only to the person who wrote them, admins included.
- **Writer profiles:** every byline links to the writer's page, with their bio and published posts. Signed-in users can change their display name and bio under **Profile**.
- **Drafts and publishing:** drafts are private to their author. **My posts** lists both drafts and published posts.
- **Search, tags, sorting and pagination**, all in the database, all reflected in the URL so views can be shared.
- **Safe concurrent editing:** ETag / `If-Match` with a dialog to reload or overwrite ([ADR 2](docs/adr/0002-optimistic-concurrency-with-etags.md)).
- **Soft delete with Undo** and a restore endpoint ([ADR 3](docs/adr/0003-soft-delete-with-undo.md)).
- **Writing assistant:** suggests titles, an excerpt and tags. It uses an LLM when configured and falls back to built-in rules ([ADR 7](docs/adr/0007-ai-assistant-with-fallback.md)).
- **Editor comforts:** Markdown with write, preview and split views; a focus mode; autosave to the browser with a restore prompt; a warning before leaving with unsaved changes; `Ctrl+S` to save.
- **Reading comforts:** a reading progress bar, a table of contents that tracks your position, reading time, and excerpts generated when the author leaves them blank.
- **Keyboard and command palette:** `Ctrl+K` to search posts and jump between pages, `/` to search, `N` for a new post, `?` for the shortcut list.
- **Light and dark editions**, following the system setting until you choose.
- **Operations:** liveness and readiness health checks, rate limiting, request size limits, OpenAPI with a Scalar UI, and CI on every push.

## Architecture

```mermaid
flowchart LR
  Browser -->|":8080"| Web["web: nginx<br/>static app + reverse proxy"]
  Web -->|"/api, /openapi, /scalar, /health"| Api["api: ASP.NET Core 10"]
  Api --> Db[("db: PostgreSQL 17")]
  Api -. optional .-> LLM["Anthropic API"]

  subgraph Api layers
    direction TB
    Controllers["Api: controllers, middleware"] --> Application["Application: services, validators, DTOs"]
    Application --> Domain["Domain: entities and rules"]
    Infrastructure["Infrastructure: EF Core, tokens, assistants"] --> Application
  end
```

**A request, end to end.** Take saving an edit:

1. The browser sends `PUT /api/v1/posts/{id}` with a bearer token and `If-Match`. nginx proxies it to the API.
2. Middleware assigns a correlation ID, logs the request, authenticates the token and applies the write rate limit.
3. `PostsController` passes the request and the parsed ETag to `PostService`.
4. The service validates the request, loads the post, checks ownership through `IPostAuthorization`, applies the change through the `Post` entity and saves.
5. EF Core's `UPDATE` includes the row version, so a concurrent change becomes a `412`. The response carries the new `ETag`, and TanStack Query updates its caches.

**Folder guide**

```
backend/
  src/BlogManager.Domain/          Post, Tag, User, RefreshToken and their rules
  src/BlogManager.Application/     PostService, AuthService, AssistService, validators, contracts
  src/BlogManager.Infrastructure/  AppDbContext, migrations, repositories, seed data, JWT, assistants
  src/BlogManager.Api/             controllers, problem details, correlation IDs, auth, rate limits
  tests/                           unit tests and Testcontainers integration tests
frontend/src/
  app/                             router, layout, masthead, providers
  features/posts/                  pages, editor, queries, covers, Markdown rendering
  features/auth/                   session context, sign-in and registration
  features/command/                command palette and shortcuts
  components/ui/                   buttons, fields, dialogs and states built on Radix
  lib/api/                         typed client generated from OpenAPI, errors, session refresh
e2e/                               Playwright end-to-end, accessibility and screenshot tests
docs/adr/                          architecture decision records
```

## Design decisions and trade-offs

- **.NET and PostgreSQL.** ASP.NET Core gives fast, typed APIs with first-class validation, problem details, rate limiting, health checks and OpenAPI, all built in. PostgreSQL is reliable and free, and its `xmin` column gives concurrency tokens with no extra schema.
- **A layered monolith rather than microservices.** There is one domain and one team. Clean layers give the testability people want from microservices without the network and deployment cost ([ADR 1](docs/adr/0001-layered-monolith.md)).
- **ETag concurrency.** Lost updates are prevented without locks. The UI turns the conflict into a clear choice ([ADR 2](docs/adr/0002-optimistic-concurrency-with-etags.md)).
- **Soft delete.** Deletes can be undone and the data keeps its history ([ADR 3](docs/adr/0003-soft-delete-with-undo.md)).
- **Token storage.** The access token lives in memory and the rotating refresh token in an httpOnly, SameSite=Strict cookie ([ADR 4](docs/adr/0004-token-storage.md)).
- **Sanitise Markdown on render.** Authors' text is stored unchanged. It is sanitised when shown, behind a strict CSP ([ADR 5](docs/adr/0005-sanitise-markdown-on-render.md)).
- **TanStack Query and Context instead of Redux.** Each kind of state uses the tool made for it ([ADR 6](docs/adr/0006-state-management.md)).
- **A rule-based fallback for AI.** The assistant works with no key and degrades gracefully ([ADR 7](docs/adr/0007-ai-assistant-with-fallback.md)).
- **No MediatR, AutoMapper or repository-of-everything.** Plain services and hand-written mapping keep the call path obvious and compiler-checked.
- **A typed API contract.** The web app's types are generated from the API's OpenAPI document, so a contract change breaks the frontend build rather than production.
- **Version pins.** TypeScript stays on 5.9 and ESLint on 9, because `typescript-eslint` and `eslint-plugin-jsx-a11y` do not yet support newer majors.

## Visual design

The brief is a blog manager, so Editique borrows from the financial press: a paper you read, not a dashboard.

- **Type:** Newsreader, an optical-size serif, for headlines and reading; Geist for the interface; Geist Mono for dates and metadata. All fonts are self-hosted.
- **Colour:** a pale ledger-green paper (`#EEF0E8`) with green-black ink (`#16201B`) and a single vermilion accent (`#C23A1E`). The night edition inverts this to `#0E1512`, `#E4E8DE` and `#FF7A59`. Body text meets WCAG AA contrast in both themes.
- **Layout:** a newspaper masthead, a lead story, then an asymmetric grid of two- and three-column rows. Thin rules separate stories instead of cards and shadows.
- **Signature:** every post gets a cover engraved like a banknote guilloche, generated as SVG from the post's ID and tags. It is the same every time and needs no image uploads.
- **Motion:** a single staggered reveal on the front page. It is switched off when the system asks for reduced motion.

## Security

- Passwords hashed with ASP.NET Core Identity's PBKDF2 hasher. A password policy on both server and client: 12–128 characters with upper and lower case, a number and a symbol. The sign-up form shows the requirements live. Emails are checked against a strict address pattern. Account lockout after five failures. Uniform error messages, and timing equalised for unknown emails.
- Short-lived JWT access tokens (HS256, validated issuer, audience, lifetime and key; 30-second clock skew). Rotating, hashed refresh tokens with reuse detection.
- Resource-based authorization: only the author or an admin can change a post. Other users' drafts return `404`, so their existence is not revealed.
- Rate limits on sign-in, writes and AI calls, with `429` problem details and `Retry-After`.
- Request bodies limited to 256 KB. All input validated server-side.
- A strict Content Security Policy, `X-Frame-Options: DENY`, `nosniff`, a referrer policy and a permissions policy from nginx. HSTS and HTTPS redirection outside Development when TLS terminates at the API.
- Markdown sanitised on render, and external links opened with `noopener`.
- Secrets read only from configuration or environment variables, never committed. `gitleaks` scans the repository. CI fails on vulnerable NuGet packages and on high-severity npm advisories.
- Containers run as non-root users.

## Testing

| Suite | Tools | Count | Notes |
| --- | --- | --- | --- |
| Backend unit | xUnit v3, NSubstitute, Shouldly | 192 | 92.5% line and 88.7% branch coverage of Domain + Application (coverlet) |
| Backend integration | xUnit v3, WebApplicationFactory, Testcontainers PostgreSQL | 51 | CRUD, validation and error shapes, auth flows, ownership, ETags, soft delete, search and paging, rate limits, health, bookmarks and notes including privacy and simultaneous saves, writer profiles |
| Frontend | Vitest, Testing Library, MSW | 49 | Lists and states, post view, sanitising, editor validation, server error mapping, conflicts, delete and undo, protected routes, saving and notes, the library, writer pages and profile settings, email and password rules |
| End-to-end | Playwright, axe-core | 9 | Register → write → read → edit → delete → undo, save a post and keep a note, sign-in redirects, and axe scans of the home, post, editor and library pages in both themes with zero serious or critical issues |

```bash
# backend (from backend/)
dotnet test --project tests/BlogManager.UnitTests
dotnet test --project tests/BlogManager.UnitTests -- --coverlet --coverlet-output-format cobertura \
  --coverlet-include "[BlogManager.Domain]*" --coverlet-include "[BlogManager.Application]*"
dotnet test --project tests/BlogManager.IntegrationTests     # needs Docker

# frontend (from frontend/)
npm test
npm run coverage

# end-to-end (from e2e/, with docker compose up)
npm ci && npx playwright install chromium
npx playwright test --project=chromium
```

CI ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) runs all of this on every push: build with warnings as errors, both backend suites, the vulnerability check, frontend format, lint, typecheck, tests, build and audit, then the Docker stack with the end-to-end tests.

## API summary

Interactive reference: http://localhost:8080/scalar/v1. All errors are `application/problem+json`.

| Method | Path | Auth | Notes |
| --- | --- | --- | --- |
| `GET` | `/api/v1/posts` | Optional | `page`, `pageSize` (max 50), `search`, `tag`, `sort` (`newest`, `oldest`, `title`), `author=me` (includes your drafts) or `authorId` (published posts by one writer) |
| `GET` | `/api/v1/posts/{id}` | Optional | Returns `ETag` |
| `GET` | `/api/v1/posts/by-slug/{slug}` | Optional | Returns `ETag`. Drafts are visible only to their author or an admin |
| `POST` | `/api/v1/posts` | Required | `201` with `Location` and `ETag` |
| `PUT` | `/api/v1/posts/{id}` | Owner or admin | Requires `If-Match`: `428` if missing, `412` if stale |
| `DELETE` | `/api/v1/posts/{id}` | Owner or admin | Soft delete, `204` |
| `POST` | `/api/v1/posts/{id}/restore` | Owner or admin | Undo a delete |
| `GET` | `/api/v1/tags` | None | Tags with published post counts |
| `POST` | `/api/v1/auth/register`, `/login` | None | Returns an access token and sets the refresh cookie |
| `POST` | `/api/v1/auth/refresh`, `/logout` | Refresh cookie | Rotates or revokes the refresh token |
| `GET` | `/api/v1/auth/me` | Required | The current user |
| `GET` | `/api/v1/writers/{id}` | None | A writer's name, bio, join date and published post count |
| `PUT` | `/api/v1/me/profile` | Required | Change your display name and bio |
| `POST` | `/api/v1/assist/suggestions` | Required | Title, excerpt and tag suggestions, with their source |
| `GET` | `/api/v1/me/reading/{postId}` | Required | Whether you saved the post, and your note |
| `GET` | `/api/v1/me/bookmarks`, `/api/v1/me/notes` | Required | Your saved posts and your notes, paged |
| `PUT`, `DELETE` | `/api/v1/me/bookmarks/{postId}` | Required | Save or unsave a post. Idempotent, `204` |
| `PUT`, `DELETE` | `/api/v1/me/notes/{postId}` | Required | Create or replace your note (up to 5,000 characters), or delete it |
| `GET` | `/health/live`, `/health/ready` | None | Liveness, and readiness including the database |

## How I used AI tools

<!-- Teesha: write this section yourself -->

## Known limitations and next steps

- **No image uploads.** Covers are generated. Posts can link to images by URL.
- **Deleted posts are never purged.** A scheduled job should remove posts deleted more than 30 days ago.
- **No password reset or email verification.** Both need an email provider.
- **Access tokens cannot be revoked early.** They expire after 15 minutes. A deny-list would close that window if needed.
- **Search uses `ILIKE`.** It is fine at this size. PostgreSQL full-text search with a GIN index would scale further and rank results.
- **Rate limits are per instance.** Several API instances would need a shared store such as Redis.
- **Autosaved drafts live in one browser.** Server-side draft revisions would let authors switch devices.
- **Frontend coverage is 77% of lines.** The command palette, keyboard shortcuts and the editor's focus and split views have no automated tests yet.
