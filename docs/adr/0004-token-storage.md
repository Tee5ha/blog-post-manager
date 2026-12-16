# 4. Access token in memory, refresh token in an httpOnly cookie

## Context

The SPA needs to stay signed in across reloads without exposing long-lived credentials to JavaScript, where any XSS bug could read them.

## Decision

- The access token is a 15-minute JWT returned in the response body and kept **only in memory**.
- The refresh token is a random 256-bit value in an `httpOnly`, `SameSite=Strict`, `Secure` (outside local HTTP) cookie, scoped to `/api/v1/auth`. The database stores only its SHA-256 hash.
- Every refresh rotates the token. Each token belongs to a family, and reusing a rotated token revokes the whole family, which signs out a stolen copy too.
- On load, the app calls `/auth/refresh` once. Any `401` triggers one shared refresh and one retry.
- Logins lock for 15 minutes after five failures. Error messages never reveal whether an email exists, and unknown emails still pay the password-hash cost.

## Consequences

- XSS cannot steal a token that outlives the page. CSRF cannot use the cookie, because it is `SameSite=Strict` and only the refresh endpoint reads it.
- A reload costs one extra request.
- The access token cannot be revoked before it expires. Fifteen minutes is the accepted window.
