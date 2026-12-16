import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
  type QueryClient,
} from '@tanstack/react-query'
import { postsApi, tagsApi } from '@/lib/api/endpoints'
import type { PagedPosts, Post, PostListParams, SavePostInput, Versioned } from '@/lib/api/types'

export const postKeys = {
  all: ['posts'] as const,
  lists: () => [...postKeys.all, 'list'] as const,
  list: (params: PostListParams) => [...postKeys.lists(), params] as const,
  mine: (params: PostListParams) => [...postKeys.all, 'mine', params] as const,
  slug: (slug: string) => [...postKeys.all, 'slug', slug] as const,
  id: (id: string) => [...postKeys.all, 'id', id] as const,
}

export const tagKeys = { all: ['tags'] as const }

export function usePostList(params: PostListParams) {
  return useQuery({
    queryKey: params.author === 'me' ? postKeys.mine(params) : postKeys.list(params),
    queryFn: ({ signal }) => postsApi.list(params, signal),
    placeholderData: keepPreviousData,
  })
}

export function usePostBySlug(slug: string) {
  return useQuery({
    queryKey: postKeys.slug(slug),
    queryFn: ({ signal }) => postsApi.bySlug(slug, signal),
  })
}

export function usePostById(id: string) {
  return useQuery({
    queryKey: postKeys.id(id),
    queryFn: ({ signal }) => postsApi.byId(id, signal),
    refetchOnMount: 'always',
    refetchOnWindowFocus: false,
  })
}

export function useTags() {
  return useQuery({
    queryKey: tagKeys.all,
    queryFn: ({ signal }) => tagsApi.list(signal),
    staleTime: 5 * 60_000,
  })
}

function storePost(client: QueryClient, post: Versioned<Post>) {
  client.setQueryData(postKeys.id(post.data.id), post)
  client.setQueryData(postKeys.slug(post.data.slug), post)
}

function refreshCollections(client: QueryClient) {
  return Promise.all([
    client.invalidateQueries({ queryKey: postKeys.lists() }),
    client.invalidateQueries({ queryKey: [...postKeys.all, 'mine'] }),
    client.invalidateQueries({ queryKey: tagKeys.all }),
  ])
}

export function useCreatePost() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SavePostInput) => postsApi.create(input),
    onSuccess: async (post) => {
      storePost(client, post)
      await refreshCollections(client)
    },
  })
}

export function useUpdatePost(id: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ input, etag }: { input: SavePostInput; etag: string }) => postsApi.update(id, input, etag),
    onSuccess: async (post) => {
      storePost(client, post)
      await refreshCollections(client)
    },
  })
}

function isCollectionQuery(query: { queryKey: readonly unknown[] }): boolean {
  return query.queryKey[0] === 'posts' && (query.queryKey[1] === 'list' || query.queryKey[1] === 'mine')
}

type ListSnapshot = [readonly unknown[], PagedPosts | undefined][]

export function useDeletePost() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id }: Pick<Post, 'id' | 'slug'>) => postsApi.remove(id),
    onMutate: async ({ id }): Promise<{ snapshot: ListSnapshot }> => {
      await client.cancelQueries({ queryKey: postKeys.all })
      const snapshot = client.getQueriesData<PagedPosts>({ predicate: isCollectionQuery })
      for (const [key, data] of snapshot) {
        if (!data) continue
        client.setQueryData<PagedPosts>(key, {
          ...data,
          items: data.items.filter((item) => item.id !== id),
          totalCount: Math.max(0, data.totalCount - 1),
        })
      }
      return { snapshot }
    },
    onError: (_error, _post, context) => {
      for (const [key, data] of context?.snapshot ?? []) client.setQueryData(key, data)
    },
    onSuccess: (_data, { id, slug }) => {
      client.removeQueries({ queryKey: postKeys.id(id) })
      client.removeQueries({ queryKey: postKeys.slug(slug) })
    },
    onSettled: () => refreshCollections(client),
  })
}

export function useRestorePost() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => postsApi.restore(id),
    onSuccess: async (post) => {
      storePost(client, post)
      await refreshCollections(client)
    },
  })
}
