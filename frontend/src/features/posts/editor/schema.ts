import { z } from 'zod'
import type { Post, PostStatus, SavePostInput } from '@/lib/api/types'

export const postRules = {
  titleMin: 3,
  titleMax: 150,
  contentMin: 20,
  contentMax: 50_000,
  excerptMax: 300,
  maxTags: 5,
  tagMin: 2,
  tagMax: 30,
} as const

const tagPattern = /^[a-z0-9]+(?:-[a-z0-9]+)*$/

const between = (label: string, min: number, max: number) =>
  `${label} must be between ${min} and ${max} characters.`

export const tagSchema = z
  .string()
  .refine(
    (tag) => tag.length >= postRules.tagMin && tag.length <= postRules.tagMax && tagPattern.test(tag),
    `Tags must be ${postRules.tagMin}-${postRules.tagMax} characters of letters, digits or hyphens.`,
  )

export const postFormSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, 'Title is required.')
    .min(postRules.titleMin, between('Title', postRules.titleMin, postRules.titleMax))
    .max(postRules.titleMax, between('Title', postRules.titleMin, postRules.titleMax)),
  content: z
    .string()
    .trim()
    .min(1, 'Content is required.')
    .min(postRules.contentMin, between('Content', postRules.contentMin, postRules.contentMax))
    .max(postRules.contentMax, between('Content', postRules.contentMin, postRules.contentMax)),
  excerpt: z
    .string()
    .trim()
    .max(postRules.excerptMax, `Excerpt must be at most ${postRules.excerptMax} characters.`),
  tags: z.array(tagSchema).max(postRules.maxTags, `A post can have at most ${postRules.maxTags} tags.`),
  status: z.enum(['draft', 'published']),
})

export interface PostFormValues {
  title: string
  content: string
  excerpt: string
  tags: string[]
  status: PostStatus
}

export type PostField = keyof PostFormValues

export const postFields: PostField[] = ['title', 'excerpt', 'tags', 'content', 'status']

export const emptyPost: PostFormValues = { title: '', content: '', excerpt: '', tags: [], status: 'draft' }

export function normalizeTag(raw: string): string {
  return raw
    .trim()
    .toLowerCase()
    .replace(/^#/, '')
    .replace(/[\s_]+/g, '-')
    .replace(/-+/g, '-')
}

export function valuesFromPost(post: Post): PostFormValues {
  return {
    title: post.title,
    content: post.content,
    excerpt: post.excerptIsGenerated ? '' : post.excerpt,
    tags: [...post.tags],
    status: post.status,
  }
}

export function toSaveInput(values: z.infer<typeof postFormSchema>): SavePostInput {
  return {
    title: values.title,
    content: values.content,
    excerpt: values.excerpt === '' ? null : values.excerpt,
    tags: values.tags,
    status: values.status,
  }
}

export function sameValues(a: PostFormValues, b: PostFormValues): boolean {
  return (
    a.title === b.title &&
    a.content === b.content &&
    a.excerpt === b.excerpt &&
    a.status === b.status &&
    a.tags.length === b.tags.length &&
    a.tags.every((tag, index) => tag === b.tags[index])
  )
}

export function isPostFormValues(value: unknown): value is PostFormValues {
  if (typeof value !== 'object' || value === null) return false
  const candidate = value as Record<string, unknown>
  return (
    typeof candidate.title === 'string' &&
    typeof candidate.content === 'string' &&
    typeof candidate.excerpt === 'string' &&
    Array.isArray(candidate.tags) &&
    candidate.tags.every((tag) => typeof tag === 'string') &&
    (candidate.status === 'draft' || candidate.status === 'published')
  )
}
