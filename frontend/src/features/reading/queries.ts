import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { readingApi } from '@/lib/api/endpoints'
import type { ReadingState } from '@/lib/api/types'

export const readingKeys = {
  all: ['reading'] as const,
  state: (postId: string) => [...readingKeys.all, 'state', postId] as const,
  bookmarks: (page: number) => [...readingKeys.all, 'bookmarks', page] as const,
  notes: (page: number) => [...readingKeys.all, 'notes', page] as const,
}

export function useReadingState(postId: string, enabled: boolean) {
  return useQuery({
    queryKey: readingKeys.state(postId),
    queryFn: ({ signal }) => readingApi.state(postId, signal),
    enabled,
  })
}

export function useBookmarks(page: number) {
  return useQuery({
    queryKey: readingKeys.bookmarks(page),
    queryFn: ({ signal }) => readingApi.bookmarks(page, signal),
    placeholderData: keepPreviousData,
  })
}

export function useNotes(page: number) {
  return useQuery({
    queryKey: readingKeys.notes(page),
    queryFn: ({ signal }) => readingApi.notes(page, signal),
    placeholderData: keepPreviousData,
  })
}

function useListRefresh() {
  const client = useQueryClient()
  return () =>
    Promise.all([
      client.invalidateQueries({ queryKey: [...readingKeys.all, 'bookmarks'] }),
      client.invalidateQueries({ queryKey: [...readingKeys.all, 'notes'] }),
    ])
}

export function useToggleBookmark(postId: string) {
  const client = useQueryClient()
  const refreshLists = useListRefresh()
  const key = readingKeys.state(postId)

  return useMutation({
    mutationFn: (save: boolean) => (save ? readingApi.bookmark(postId) : readingApi.unbookmark(postId)),
    onMutate: async (save): Promise<{ previous: ReadingState | undefined }> => {
      await client.cancelQueries({ queryKey: key })
      const previous = client.getQueryData<ReadingState>(key)
      if (previous) {
        client.setQueryData<ReadingState>(key, {
          ...previous,
          isBookmarked: save,
          bookmarkedAt: save ? new Date().toISOString() : null,
        })
      }
      return { previous }
    },
    onError: (_error, _save, context) => {
      if (context?.previous) client.setQueryData(key, context.previous)
    },
    onSettled: () => Promise.all([client.invalidateQueries({ queryKey: key }), refreshLists()]),
  })
}

export function useSaveNote(postId: string) {
  const client = useQueryClient()
  const refreshLists = useListRefresh()
  return useMutation({
    mutationFn: (body: string) => readingApi.saveNote(postId, body),
    onSuccess: async (note) => {
      client.setQueryData<ReadingState>(readingKeys.state(postId), (state) =>
        state ? { ...state, note } : state,
      )
      await refreshLists()
    },
  })
}

export function useDeleteNote(postId: string) {
  const client = useQueryClient()
  const refreshLists = useListRefresh()
  return useMutation({
    mutationFn: () => readingApi.deleteNote(postId),
    onSuccess: async () => {
      client.setQueryData<ReadingState>(readingKeys.state(postId), (state) =>
        state ? { ...state, note: null } : state,
      )
      await refreshLists()
    },
  })
}
