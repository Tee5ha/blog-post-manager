import { request, toQueryString } from './client'
import type {
  AuthResponse,
  ContentSuggestions,
  PagedPosts,
  Post,
  PostListParams,
  SavePostInput,
  TagCount,
  User,
  Versioned,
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
