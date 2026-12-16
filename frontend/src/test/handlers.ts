import { http, HttpResponse } from 'msw'
import type { Post } from '@/lib/api/types'
import { authFor, toSummary } from './fixtures'

export const api = (path: string) => `http://localhost/api/v1${path}`

export const db = {
  posts: [] as Post[],
  deleted: new Set<string>(),
  signedIn: false,
  versions: new Map<string, number>(),
  reset() {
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

export const handlers = [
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
