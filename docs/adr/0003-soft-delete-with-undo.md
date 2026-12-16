# 3. Soft delete with a short undo window

## Context

Deleting a post by mistake is easy and costly. A confirm dialog alone does not help much, because people click through confirmations.

## Decision

- `DELETE` sets `IsDeleted` and `DeletedAt` instead of removing the row. A global EF Core query filter hides deleted posts everywhere.
- `POST /api/v1/posts/{id}/restore` brings a post back. Only the owner or an admin can call it.
- The UI removes the post optimistically, then shows an eight-second toast with **Undo**. If the delete fails, the cached lists roll back.

## Consequences

- Mistakes are recoverable, and the data model keeps an audit trail.
- Slugs stay reserved by deleted posts, so restoring never collides with a newer post.
- A real product would add a scheduled purge for posts deleted long ago. That is listed under known limitations.
