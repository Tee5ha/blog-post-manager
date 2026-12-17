import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { profilesApi } from '@/lib/api/endpoints'
import { session } from '@/lib/api/session'
import { postKeys } from '../posts/queries'

export const profileKeys = {
  writer: (id: string) => ['writers', id] as const,
}

export function useWriter(id: string) {
  return useQuery({
    queryKey: profileKeys.writer(id),
    queryFn: ({ signal }) => profilesApi.writer(id, signal),
  })
}

export function useUpdateProfile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ displayName, bio }: { displayName: string; bio: string | null }) =>
      profilesApi.updateMine(displayName, bio),
    onSuccess: async (user) => {
      session.updateUser(user)
      await Promise.all([
        client.invalidateQueries({ queryKey: profileKeys.writer(user.id) }),
        client.invalidateQueries({ queryKey: postKeys.all }),
        client.invalidateQueries({ queryKey: ['reading'] }),
      ])
    },
  })
}
