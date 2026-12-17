import type { components } from './schema'

type Schemas = components['schemas']

export type PostStatus = Schemas['PostStatus']
export type Author = Schemas['AuthorDto']
export type PostSummary = Schemas['PostSummaryDto']
export type Post = Schemas['PostDto']
export type PagedPosts = Schemas['PagedResponseOfPostSummaryDto']
export type TagCount = Schemas['TagDto']
export type User = Schemas['UserDto']
export type AuthResponse = Schemas['AuthResponse']
export type ContentSuggestions = Schemas['ContentSuggestions']
export type ReadingState = Schemas['ReadingStateDto']
export type WriterProfile = Schemas['WriterProfileDto']
export type Note = Schemas['NoteDto']
export type Bookmark = Schemas['BookmarkDto']
export type NotedPost = Schemas['NotedPostDto']
export type PagedBookmarks = Schemas['PagedResponseOfBookmarkDto']
export type PagedNotes = Schemas['PagedResponseOfNotedPostDto']

export interface SavePostInput {
  title: string
  content: string
  excerpt: string | null
  tags: string[]
  status: PostStatus
}

export type PostSort = 'newest' | 'oldest' | 'title'

export interface PostListParams {
  page: number
  pageSize?: number
  search?: string
  tag?: string
  sort?: PostSort
  author?: 'me'
  authorId?: string
}

export interface Versioned<T> {
  data: T
  etag: string
}
