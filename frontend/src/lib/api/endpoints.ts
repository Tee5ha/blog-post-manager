import { request, toQueryString } from './client'
import type {
  AuthResponse,
  ContentSuggestions,
  Note,
  PagedBookmarks,
  PagedNotes,
  PagedPosts,
  Post,
  PostListParams,
  ReadingState,
  SavePostInput,
  TagCount,
  User,
  Versioned,
  WriterProfile,
} from './types'

function versioned(response: { data: Post; etag: string | null }): Versioned<Post> {
  if (!response.etag) throw new Error('The server did not return a version for this post.')
  return { data: response.data, etag: response.etag }
}

export const postsApi = {
  async list(params: PostListParams, signal?: AbortSignal): Promise<PagedPosts> {
    const query = toQueryString({
      page: params.page,
      pageSize: params.pageSize,
      search: params.search,
      tag: params.tag,
      sort: params.sort,
      author: params.author,
      authorId: params.authorId,
    })
    return (await request<PagedPosts>(`/v1/posts${query}`, { signal })).data
  },
  async bySlug(slug: string, signal?: AbortSignal): Promise<Versioned<Post>> {
    return versioned(await request<Post>(`/v1/posts/by-slug/${encodeURIComponent(slug)}`, { signal }))
  },
  async byId(id: string, signal?: AbortSignal): Promise<Versioned<Post>> {
    return versioned(await request<Post>(`/v1/posts/${id}`, { signal }))
  },
  async create(input: SavePostInput): Promise<Versioned<Post>> {
    return versioned(await request<Post>('/v1/posts', { method: 'POST', body: input }))
  },
  async update(id: string, input: SavePostInput, etag: string): Promise<Versioned<Post>> {
    return versioned(await request<Post>(`/v1/posts/${id}`, { method: 'PUT', body: input, ifMatch: etag }))
  },
  async remove(id: string): Promise<void> {
    await request<undefined>(`/v1/posts/${id}`, { method: 'DELETE' })
  },
  async restore(id: string): Promise<Versioned<Post>> {
    return versioned(await request<Post>(`/v1/posts/${id}/restore`, { method: 'POST' }))
  },
}

export const tagsApi = {
  async list(signal?: AbortSignal): Promise<TagCount[]> {
    return (await request<TagCount[]>('/v1/tags', { signal })).data
  },
}

export const authApi = {
  async login(email: string, password: string): Promise<AuthResponse> {
    return (
      await request<AuthResponse>('/v1/auth/login', {
        method: 'POST',
        body: { email, password },
        retryOnUnauthorized: false,
      })
    ).data
  },
  async register(email: string, password: string, displayName: string): Promise<AuthResponse> {
    return (
      await request<AuthResponse>('/v1/auth/register', {
        method: 'POST',
        body: { email, password, displayName },
        retryOnUnauthorized: false,
      })
    ).data
  },
  async logout(): Promise<void> {
    await request<undefined>('/v1/auth/logout', { method: 'POST', retryOnUnauthorized: false })
  },
  async me(): Promise<User> {
    return (await request<User>('/v1/auth/me')).data
  },
}

export const assistApi = {
  async suggest(title: string, content: string): Promise<ContentSuggestions> {
    return (
      await request<ContentSuggestions>('/v1/assist/suggestions', {
        method: 'POST',
        body: { title, content },
      })
    ).data
  },
}

export const readingApi = {
  async state(postId: string, signal?: AbortSignal): Promise<ReadingState> {
    return (await request<ReadingState>(`/v1/me/reading/${postId}`, { signal })).data
  },
  async bookmark(postId: string): Promise<void> {
    await request<undefined>(`/v1/me/bookmarks/${postId}`, { method: 'PUT' })
  },
  async unbookmark(postId: string): Promise<void> {
    await request<undefined>(`/v1/me/bookmarks/${postId}`, { method: 'DELETE' })
  },
  async bookmarks(page: number, signal?: AbortSignal): Promise<PagedBookmarks> {
    return (await request<PagedBookmarks>(`/v1/me/bookmarks${toQueryString({ page })}`, { signal })).data
  },
  async saveNote(postId: string, body: string): Promise<Note> {
    return (await request<Note>(`/v1/me/notes/${postId}`, { method: 'PUT', body: { body } })).data
  },
  async deleteNote(postId: string): Promise<void> {
    await request<undefined>(`/v1/me/notes/${postId}`, { method: 'DELETE' })
  },
  async notes(page: number, signal?: AbortSignal): Promise<PagedNotes> {
    return (await request<PagedNotes>(`/v1/me/notes${toQueryString({ page })}`, { signal })).data
  },
}

export const profilesApi = {
  async writer(id: string, signal?: AbortSignal): Promise<WriterProfile> {
    return (await request<WriterProfile>(`/v1/writers/${id}`, { signal })).data
  },
  async updateMine(displayName: string, bio: string | null): Promise<User> {
    return (await request<User>('/v1/me/profile', { method: 'PUT', body: { displayName, bio } })).data
  },
}
