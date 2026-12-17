import { useCallback } from 'react'
import { toast } from 'sonner'
import { errorMessage } from '@/lib/api/errors'
import type { Post } from '@/lib/api/types'
import { useDeletePost, useRestorePost } from './queries'

export function useDeleteWithUndo() {
  const deletePost = useDeletePost()
  const restorePost = useRestorePost()
  const { mutateAsync: remove } = deletePost
  const { mutateAsync: restore } = restorePost

  const run = useCallback(
    async (post: Pick<Post, 'id' | 'slug' | 'title'>) => {
      try {
        await remove(post)
      } catch (error) {
        toast.error(`Couldn't delete the post. ${errorMessage(error)}`)
        return false
      }
      toast(`Deleted “${post.title}”`, {
        duration: 8000,
        action: {
          label: 'Undo',
          onClick: () => {
            restore(post.id).then(
              () => toast.success('Post restored'),
              (error: unknown) => toast.error(`Couldn't restore the post. ${errorMessage(error)}`),
            )
          },
        },
      })
      return true
    },
    [remove, restore],
  )

  return { deleteWithUndo: run, isDeleting: deletePost.isPending }
}
