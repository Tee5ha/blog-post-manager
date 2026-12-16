# 6. TanStack Query and Context instead of Redux

## Context

The brief asks for React state management. Most of this app's state is a cache of server data, and that is where most bugs in hand-rolled stores come from: stale lists, double fetching, forgetting to invalidate.

## Decision

Each kind of state gets the tool built for it:

| State | Tool |
| --- | --- |
| Server data (posts, tags) | TanStack Query: caching, invalidation after writes, optimistic delete with rollback |
| Session | React Context with `useReducer` (`features/auth`) |
| Forms | `usePostForm`, a `useReducer` hook validated by Zod schemas that mirror the API rules |
| UI | `useState`, plus URL search params for search, tag, sort and page, so filtered views are shareable links |

## Consequences

- Less code than a global store, and no hand-written cache logic.
- Each piece can be tested on its own. The form reducer and schemas have unit tests, and the pages are tested against MSW.
- A large app with complex client-only state might still want a store. This one has none.
