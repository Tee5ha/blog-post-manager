import { useDocumentTitle } from '@/lib/hooks'
import { PostEditor } from './editor/PostEditor'
import { emptyPost } from './editor/schema'
import { useCreatePost } from './queries'

export default function NewPostPage() {
  const create = useCreatePost()
  useDocumentTitle('New post')

  return (
    <PostEditor
      mode="create"
      heading="New post"
      initial={emptyPost}
      draftKey="editique:draft:new"
      save={async (input) => (await create.mutateAsync(input)).data}
    />
  )
}
