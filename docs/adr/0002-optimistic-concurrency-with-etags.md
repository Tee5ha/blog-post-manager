# 2. Optimistic concurrency with ETags and PostgreSQL `xmin`

## Context

Two people can edit the same post. Without a check, the second save silently overwrites the first ("lost update").

## Decision

- Every post response carries an `ETag` built from PostgreSQL's `xmin` system column, mapped in EF Core as a row version.
- `PUT /api/v1/posts/{id}` requires `If-Match`:
  - a missing header returns `428 Precondition Required`;
  - a stale or malformed value returns `412 Precondition Failed`.
- EF Core includes the version in the `UPDATE ... WHERE` clause, so a race between two requests that both pass the header check still ends in `412` (`DbUpdateConcurrencyException` is translated).
- The editor captures the ETag when it opens. On `412` it offers **Reload latest** (discard mine) or **Overwrite with mine** (refetch the new ETag and save again).

## Consequences

- No locks and no extra version column to maintain: `xmin` changes on every write.
- Clients that skip `If-Match` get a clear error instead of silently clobbering data.
- `xmin` is PostgreSQL-specific. Moving databases would mean adding an explicit version column.
