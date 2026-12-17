import { http, HttpResponse } from 'msw'
import type { Note, Post } from '@/lib/api/types'
import { authFor, toSummary, writer } from './fixtures'

export const api = (path: string) => `http://localhost/api/v1${path}`

export const db = {
  posts: [] as Post[],
  deleted: new Set<string>(),
  signedIn: false,
  versions: new Map<string, number>(),
  bookmarks: new Map<string, string>(),
  notes: new Map<string, Note>(),
  profile: { displayName: writer.displayName, bio: writer.bio },
  reset() {
    this.profile = { displayName: writer.displayName, bio: writer.bio }
    this.bookmarks.clear()
    this.notes.clear()
    this.posts = []
    this.deleted.clear()
    this.signedIn = false
    this.versions.clear()
  },
  visible() {
    return this.posts.filter((post) => !this.deleted.has(post.id))
  },
  etag(id: string) {
    return `"${this.versions.get(id) ?? 1}"`
  },
}

const problem = (status: number, title: string, extra: Record<string, unknown> = {}) =>
  HttpResponse.json(
    { status, title, ...extra },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  )

const paged = (items: unknown[]) =>
  HttpResponse.json({
    items,
    page: 1,
    pageSize: 10,
    totalCount: items.length,
    totalPages: items.length ? 1 : 0,
  })

const readingHandlers = [
  http.get(api('/me/reading/:postId'), ({ params }) => {
    const id = String(params.postId)
    const savedAt = db.bookmarks.get(id) ?? null
    return HttpResponse.json({
      isBookmarked: savedAt !== null,
      bookmarkedAt: savedAt,
      note: db.notes.get(id) ?? null,
    })
  }),
  http.put(api('/me/bookmarks/:postId'), ({ params }) => {
    db.bookmarks.set(String(params.postId), '2026-12-01T09:00:00Z')
    return new HttpResponse(null, { status: 204 })
  }),
  http.delete(api('/me/bookmarks/:postId'), ({ params }) => {
    db.bookmarks.delete(String(params.postId))
    return new HttpResponse(null, { status: 204 })
  }),
  http.put(api('/me/notes/:postId'), async ({ params, request }) => {
    const { body } = (await request.json()) as { body: string }
    const note: Note = {
      postId: String(params.postId),
      body,
      createdAt: '2026-12-01T09:00:00Z',
      updatedAt: '2026-12-02T09:00:00Z',
    }
    db.notes.set(note.postId, note)
    return HttpResponse.json(note)
  }),
  http.delete(api('/me/notes/:postId'), ({ params }) => {
    db.notes.delete(String(params.postId))
    return new HttpResponse(null, { status: 204 })
  }),
  http.get(api('/me/bookmarks'), () =>
    paged(
      db
        .visible()
        .filter((post) => db.bookmarks.has(post.id))
        .map((post) => ({
          post: toSummary(post),
          savedAt: db.bookmarks.get(post.id)!,
          hasNote: db.notes.has(post.id),
        })),
    ),
  ),
  http.get(api('/me/notes'), () =>
    paged(
      db
        .visible()
        .filter((post) => db.notes.has(post.id))
        .map((post) => ({
          post: toSummary(post),
          note: db.notes.get(post.id)!,
          isBookmarked: db.bookmarks.has(post.id),
        })),
    ),
  ),
]

const profileHandlers = [
  http.get(api('/writers/:id'), ({ params }) => {
    const author = db.posts.find((post) => post.author.id === params.id)?.author
    if (!author && params.id !== writer.id) return problem(404, 'Not Found')
    const name = author?.displayName ?? writer.displayName
    return HttpResponse.json({
      id: String(params.id),
      displayName: params.id === writer.id ? db.profile.displayName : name,
      bio: params.id === writer.id ? db.profile.bio : null,
      memberSince: '2026-10-01T09:00:00Z',
      publishedPostCount: db
        .visible()
        .filter((post) => post.author.id === params.id && post.status === 'published').length,
    })
  }),
  http.put(api('/me/profile'), async ({ request }) => {
    const body = (await request.json()) as { displayName: string; bio: string | null }
    if (body.displayName.trim().length < 2) {
      return problem(400, 'Validation failed', {
        errors: { displayName: ['Display name must be between 2 and 60 characters.'] },
      })
    }
    db.profile = { displayName: body.displayName, bio: body.bio }
    return HttpResponse.json({ ...writer, ...db.profile })
  }),
]

export const handlers = [
  ...readingHandlers,
  ...profileHandlers,
  http.post(api('/auth/refresh'), () =>
    db.signedIn ? HttpResponse.json(authFor()) : problem(401, 'Unauthorized', { detail: 'Sign in again.' }),
  ),
  http.post(api('/auth/logout'), () => {
    db.signedIn = false
    return new HttpResponse(null, { status: 204 })
  }),
  http.get(api('/posts'), ({ request }) => {
    const url = new URL(request.url)
    const page = Number(url.searchParams.get('page') ?? 1)
    const pageSize = Number(url.searchParams.get('pageSize') ?? 9)
    const search = url.searchParams.get('search')?.toLowerCase()
    const tag = url.searchParams.get('tag')
    const items = db
      .visible()
      .filter((post) => (url.searchParams.get('author') === 'me' ? true : post.status === 'published'))
      .filter(
        (post) => !url.searchParams.get('authorId') || post.author.id === url.searchParams.get('authorId'),
      )
      .filter((post) => !search || post.title.toLowerCase().includes(search))
      .filter((post) => !tag || post.tags.includes(tag))
    const slice = items.slice((page - 1) * pageSize, page * pageSize)
    return HttpResponse.json({
      items: slice.map(toSummary),
      page,
      pageSize,
      totalCount: items.length,
      totalPages: Math.max(1, Math.ceil(items.length / pageSize)),
    })
  }),
  http.get(api('/tags'), () => HttpResponse.json([{ name: 'markets', postCount: db.visible().length }])),
  http.get(api('/posts/by-slug/:slug'), ({ params }) => {
    const post = db.visible().find((item) => item.slug === params.slug)
    return post ? HttpResponse.json(post, { headers: { ETag: db.etag(post.id) } }) : problem(404, 'Not Found')
  }),
  http.get(api('/posts/:id'), ({ params }) => {
    const post = db.visible().find((item) => item.id === params.id)
    return post ? HttpResponse.json(post, { headers: { ETag: db.etag(post.id) } }) : problem(404, 'Not Found')
  }),
  http.delete(api('/posts/:id'), ({ params }) => {
    db.deleted.add(String(params.id))
    return new HttpResponse(null, { status: 204 })
  }),
  http.post(api('/posts/:id/restore'), ({ params }) => {
    const id = String(params.id)
    db.deleted.delete(id)
    const post = db.posts.find((item) => item.id === id)
    return post ? HttpResponse.json(post, { headers: { ETag: db.etag(id) } }) : problem(404, 'Not Found')
  }),
]
