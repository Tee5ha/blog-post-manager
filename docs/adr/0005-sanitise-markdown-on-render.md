# 5. Store Markdown as written, sanitise when rendering

## Context

Posts are written in Markdown. Markdown can contain raw HTML, which is an XSS vector.

## Decision

- The API stores the author's Markdown unchanged and validates only its length.
- The web app renders it with `react-markdown`, which builds React elements rather than injecting HTML, and runs `rehype-sanitize` with the GitHub allowlist before `rehype-slug` adds heading IDs. External links get `rel="noopener noreferrer"`.
- nginx sends a strict Content Security Policy (`script-src 'self'`, no inline scripts), so a sanitiser bug would still not run injected script.

## Consequences

- Authors never lose content to an overeager server-side filter, and the sanitiser can be upgraded without migrating data.
- Any future client that renders posts must sanitise too. This is documented here and in the API description.
