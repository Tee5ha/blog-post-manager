import type { AuthResponse, Post, PostSummary, User } from '@/lib/api/types'

export const writer: User = {
  id: '0193f000-0000-7000-8000-000000000001',
  email: 'writer@example.com',
  displayName: 'Theo Laurent',
  bio: 'Engineer on ledgers and payment APIs.',
  role: 'user',
}

export const otherAuthor = { id: '0193f000-0000-7000-8000-000000000002', displayName: 'Amara Mensah' }

let sequence = 0

export function makePost(overrides: Partial<Post> = {}): Post {
  sequence += 1
  const title = overrides.title ?? `Post number ${sequence}`
  return {
    id: `0193f000-0000-7000-9000-${String(sequence).padStart(12, '0')}`,
    title,
    slug: title.toLowerCase().replace(/[^a-z0-9]+/g, '-'),
    excerpt: 'A short summary of the post.',
    excerptIsGenerated: false,
    content: '## Opening\n\nThe body of the post goes here.\n\n## Closing\n\nThat is all.',
    tags: ['markets'],
    status: 'published',
    author: { id: writer.id, displayName: writer.displayName },
    publishedAt: '2026-12-01T09:00:00Z',
    createdAt: '2026-12-01T09:00:00Z',
    updatedAt: '2026-12-01T09:00:00Z',
    readingTimeMinutes: 3,
    ...overrides,
  }
}

export function toSummary(post: Post): PostSummary {
  return {
    id: post.id,
    title: post.title,
    slug: post.slug,
    excerpt: post.excerpt,
    tags: post.tags,
    status: post.status,
    author: post.author,
    publishedAt: post.publishedAt,
    createdAt: post.createdAt,
    updatedAt: post.updatedAt,
    readingTimeMinutes: post.readingTimeMinutes,
  }
}

export function authFor(user: User = writer): AuthResponse {
  return { accessToken: 'test-token', accessTokenExpiresAt: '2030-01-01T00:00:00Z', user }
}
