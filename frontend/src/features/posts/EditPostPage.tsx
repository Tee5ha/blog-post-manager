import { useState } from 'react'
import { useParams } from 'react-router'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorState } from '@/components/ui/states'
import { postsApi } from '@/lib/api/endpoints'
import { errorMessage, isApiError } from '@/lib/api/errors'
import type { Post, SavePostInput } from '@/lib/api/types'
import { useDocumentTitle } from '@/lib/hooks'
import { NotFoundPage } from '@/app/NotFoundPage'
import { useAuth } from '../auth/auth-context'
import { PostEditor } from './editor/PostEditor'
import { valuesFromPost } from './editor/schema'
import { usePostById, useUpdatePost } from './queries'

export default function EditPostPage() {
  const { id = '' } = useParams()
  const query = usePostById(id)
  const { canManage } = useAuth()
  useDocumentTitle(query.data ? `Edit ${query.data.data.title}` : 'Edit post')

  if (query.isPending || (query.isFetching && !query.isFetchedAfterMount)) {
    return (
      <div aria-busy="true" aria-label="Loading post" className="flex flex-col gap-4">
        <Skeleton className="h-10 w-1/2" />
        <Skeleton className="h-12 w-full" />
        <Skeleton className="h-96 w-full" />
      </div>
    )
  }

  if (query.isError) {
    if (isApiError(query.error, 404))
      return <NotFoundPage message="This post doesn't exist, or it was deleted." />
    return (
      <ErrorState
        title="This post didn't load"
        message={errorMessage(query.error)}
        onRetry={() => void query.refetch()}
      />
    )
  }

  const { data: post, etag } = query.data
  if (!canManage(post.author.id)) {
    return <ErrorState title="You can't edit this post" message="Only the author or an admin can edit it." />
  }

  return <EditForm post={post} loadedEtag={etag} />
}

function EditForm({ post, loadedEtag }: { post: Post; loadedEtag: string }) {
  const update = useUpdatePost(post.id)
  const [etag, setEtag] = useState(loadedEtag)

  const fetchLatest = async () => {
    const latest = await postsApi.byId(post.id)
    setEtag(latest.etag)
    return latest
  }

  const saveWith = async (input: SavePostInput, version: string) =>
    (await update.mutateAsync({ input, etag: version })).data

  return (
    <PostEditor
      mode="edit"
      heading="Edit post"
      initial={valuesFromPost(post)}
      draftKey={`editique:draft:${post.id}`}
      save={(input) => saveWith(input, etag)}
      conflict={{
        reload: async () => valuesFromPost((await fetchLatest()).data),
        overwrite: async (input) => saveWith(input, (await fetchLatest()).etag),
      }}
    />
  )
}
