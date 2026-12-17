import { useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { Button } from '@/components/ui/button'
import { buttonClasses } from '@/components/ui/button-classes'
import { ConfirmDialog } from '@/components/ui/dialog'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorState } from '@/components/ui/states'
import { errorMessage, isApiError } from '@/lib/api/errors'
import type { Post } from '@/lib/api/types'
import { formatDate, readingTime } from '@/lib/format'
import { useDocumentTitle } from '@/lib/hooks'
import { useAuth } from '../auth/auth-context'
import { BookmarkButton } from '../reading/BookmarkButton'
import { NotePanel, NoteSignInPrompt } from '../reading/NotePanel'
import { useReadingState } from '../reading/queries'
import { NotFoundPage } from '@/app/NotFoundPage'
import { AuthorLink } from './components/AuthorLink'
import { Cover } from './components/Cover'
import { Markdown } from './components/Markdown'
import { ReadingProgress } from './components/ReadingProgress'
import { TableOfContents } from './components/TableOfContents'
import { coverSeed } from './guilloche'
import { extractHeadings } from './markdown'
import { usePostBySlug } from './queries'
import { useDeleteWithUndo } from './useDeleteWithUndo'

export default function PostPage() {
  const { slug = '' } = useParams()
  const query = usePostBySlug(slug)
  useDocumentTitle(query.data?.data.title)

  if (query.isPending) return <PostSkeleton />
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
  return <Article post={query.data.data} />
}

function Article({ post }: { post: Post }) {
  const { canManage, status } = useAuth()
  const signedIn = status === 'authenticated'
  const reading = useReadingState(post.id, signedIn)
  const navigate = useNavigate()
  const { deleteWithUndo, isDeleting } = useDeleteWithUndo()
  const [confirming, setConfirming] = useState(false)
  const headings = useMemo(() => extractHeadings(post.content), [post.content])
  const date = post.publishedAt ?? post.updatedAt

  const handleDelete = async () => {
    if (await deleteWithUndo(post)) await navigate('/', { replace: true })
  }

  return (
    <article className="flex flex-col gap-10">
      <ReadingProgress targetId="post-body" />
      <header className="border-rule-strong flex flex-col gap-6 border-b pb-8">
        {post.tags.length > 0 ? (
          <ul aria-label="Tags" className="flex flex-wrap gap-x-4 gap-y-1 font-mono text-xs">
            {post.tags.map((tag) => (
              <li key={tag}>
                <Link to={`/?tag=${encodeURIComponent(tag)}`} className="text-accent hover:underline">
                  #{tag}
                </Link>
              </li>
            ))}
          </ul>
        ) : null}
        <h1 className="max-w-4xl font-serif text-4xl leading-[1.05] font-semibold tracking-tight text-balance sm:text-6xl">
          {post.title}
        </h1>
        <p className="text-muted max-w-3xl font-serif text-xl leading-relaxed text-pretty italic">
          {post.excerpt}
        </p>
        <div className="flex flex-wrap items-center justify-between gap-4">
          <p className="text-muted flex flex-wrap items-baseline gap-x-5 gap-y-1 text-sm">
            <span>
              By <AuthorLink author={post.author} className="font-medium" />
            </span>
            <time dateTime={date} className="font-mono text-xs">
              {formatDate(date)}
            </time>
            <span className="font-mono text-xs">{readingTime(post.readingTimeMinutes)}</span>
            {post.status === 'draft' ? (
              <span className="text-accent font-medium">Draft, only you can see this</span>
            ) : null}
          </p>
          <div className="flex flex-wrap items-center gap-2">
            <BookmarkButton postId={post.id} signedIn={signedIn} isBookmarked={reading.data?.isBookmarked} />
            {canManage(post.author.id) ? (
              <>
                <Link to={`/posts/${post.id}/edit`} className={buttonClasses('secondary', 'sm')}>
                  Edit
                </Link>
                <Button
                  variant="ghost"
                  className="px-2 text-sm"
                  disabled={isDeleting}
                  onClick={() => setConfirming(true)}
                >
                  Delete
                </Button>
              </>
            ) : null}
          </div>
        </div>
      </header>

      <Cover seed={coverSeed(post)} className="max-h-[22rem]" />

      <div id="post-body" className="grid gap-10 lg:grid-cols-[minmax(0,1fr)_18rem] lg:gap-16">
        <Markdown content={post.content} className="drop-cap mx-auto w-full max-w-[68ch] lg:mx-0" />
        <aside aria-label="Contents and notes" className="mx-auto w-full max-w-[68ch] lg:mx-0">
          <div className="flex flex-col gap-8 lg:sticky lg:top-8">
            <div className="hidden lg:block">
              <TableOfContents headings={headings} />
            </div>
            {!signedIn ? (
              <NoteSignInPrompt />
            ) : reading.isSuccess ? (
              <NotePanel key={post.id} postId={post.id} note={reading.data.note ?? null} />
            ) : reading.isPending ? (
              <Skeleton className="h-48 w-full" />
            ) : null}
          </div>
        </aside>
      </div>

      <ConfirmDialog
        open={confirming}
        onOpenChange={setConfirming}
        title="Delete this post?"
        description={`“${post.title}” will be removed from Editique. You can undo this for a few seconds afterwards.`}
        confirmLabel="Delete post"
        destructive
        onConfirm={() => void handleDelete()}
      />
    </article>
  )
}

function PostSkeleton() {
  return (
    <div aria-busy="true" aria-label="Loading post" className="flex flex-col gap-6">
      <Skeleton className="h-4 w-32" />
      <Skeleton className="h-14 w-4/5" />
      <Skeleton className="h-6 w-3/5" />
      <Skeleton className="aspect-[8/3] w-full" />
      <div className="flex max-w-[68ch] flex-col gap-3">
        {Array.from({ length: 8 }, (_, index) => (
          <Skeleton key={index} className="h-4 w-full" />
        ))}
      </div>
    </div>
  )
}
