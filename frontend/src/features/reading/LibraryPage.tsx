import type { ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { buttonClasses } from '@/components/ui/button-classes'
import { Skeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/ui/states'
import { errorMessage } from '@/lib/api/errors'
import type { Bookmark, NotedPost, PostSummary } from '@/lib/api/types'
import { cn } from '@/lib/cn'
import { formatShortDate } from '@/lib/format'
import { useDocumentTitle } from '@/lib/hooks'
import { AuthorLink } from '../posts/components/AuthorLink'
import { Pagination } from '../posts/components/Pagination'
import { useBookmarks, useNotes, useToggleBookmark } from './queries'

type Tab = 'saved' | 'notes'

const tabs: { id: Tab; label: string }[] = [
  { id: 'saved', label: 'Saved' },
  { id: 'notes', label: 'Notes' },
]

export default function LibraryPage() {
  const [params, setParams] = useSearchParams()
  const tab: Tab = params.get('tab') === 'notes' ? 'notes' : 'saved'
  const page = Math.max(1, Number(params.get('page')) || 1)
  useDocumentTitle('Library')

  const goToPage = (next: number) =>
    setParams((current) => {
      const updated = new URLSearchParams(current)
      if (next > 1) updated.set('page', String(next))
      else updated.delete('page')
      return updated
    })

  return (
    <section aria-labelledby="library-heading" className="flex flex-col gap-8">
      <div className="border-rule-strong flex flex-col gap-4 border-b">
        <div>
          <h1 id="library-heading" className="font-serif text-4xl font-semibold tracking-tight">
            Library
          </h1>
          <p className="text-muted mt-1">
            Posts you saved and the notes you kept. Only you can see this page.
          </p>
        </div>
        <nav aria-label="Library sections" className="-mb-px flex gap-6">
          {tabs.map((item) => (
            <Link
              key={item.id}
              to={item.id === 'saved' ? '/me/library' : '/me/library?tab=notes'}
              aria-current={tab === item.id ? 'page' : undefined}
              className={cn(
                'border-b-2 py-2 text-sm font-medium transition-colors',
                tab === item.id ? 'border-accent text-ink' : 'text-muted hover:text-ink border-transparent',
              )}
            >
              {item.label}
            </Link>
          ))}
        </nav>
      </div>

      {tab === 'saved' ? (
        <SavedList page={page} onPage={goToPage} />
      ) : (
        <NotesList page={page} onPage={goToPage} />
      )}
    </section>
  )
}

interface ListProps {
  page: number
  onPage: (page: number) => void
}

function SavedList({ page, onPage }: ListProps) {
  const query = useBookmarks(page)

  if (query.isPending) return <ListSkeleton label="Loading saved posts" />
  if (query.isError) {
    return (
      <ErrorState
        title="Your saved posts didn't load"
        message={errorMessage(query.error)}
        onRetry={() => void query.refetch()}
      />
    )
  }
  if (query.data.items.length === 0) {
    return (
      <EmptyState
        title="Nothing saved yet"
        action={
          <Link to="/" className={buttonClasses('primary')}>
            Browse posts
          </Link>
        }
      >
        Use Save on any post to keep it here for later.
      </EmptyState>
    )
  }

  return (
    <div className="flex flex-col gap-6">
      <ul className="flex flex-col">
        {query.data.items.map((item) => (
          <li key={item.post.id}>
            <SavedRow item={item} />
          </li>
        ))}
      </ul>
      <Pagination page={page} totalPages={query.data.totalPages} onChange={onPage} />
    </div>
  )
}

function SavedRow({ item }: { item: Bookmark }) {
  const toggle = useToggleBookmark(item.post.id)
  return (
    <article className="border-rule grid gap-3 border-b py-5 sm:grid-cols-[minmax(0,1fr)_auto] sm:items-start sm:gap-6">
      <PostHeading post={item.post}>
        <span className="font-mono">Saved {formatShortDate(item.savedAt)}</span>
        {item.hasNote ? (
          <Link
            to={`/posts/${item.post.slug}#note-heading`}
            className="text-accent font-medium hover:underline"
          >
            Has your note
          </Link>
        ) : null}
      </PostHeading>
      <Button
        variant="ghost"
        className="justify-self-start px-2 text-sm"
        disabled={toggle.isPending}
        onClick={() =>
          toggle.mutate(false, {
            onSuccess: () => toast.success(`Removed “${item.post.title}” from your library`),
            onError: (error) => toast.error(errorMessage(error)),
          })
        }
      >
        Remove
      </Button>
    </article>
  )
}

function NotesList({ page, onPage }: ListProps) {
  const query = useNotes(page)

  if (query.isPending) return <ListSkeleton label="Loading your notes" />
  if (query.isError) {
    return (
      <ErrorState
        title="Your notes didn't load"
        message={errorMessage(query.error)}
        onRetry={() => void query.refetch()}
      />
    )
  }
  if (query.data.items.length === 0) {
    return (
      <EmptyState
        title="No notes yet"
        action={
          <Link to="/" className={buttonClasses('primary')}>
            Find something to read
          </Link>
        }
      >
        Open any post and write in “Your notes” to keep track of what you thought.
      </EmptyState>
    )
  }

  return (
    <div className="flex flex-col gap-6">
      <ul className="flex flex-col">
        {query.data.items.map((item) => (
          <li key={item.post.id}>
            <NoteRow item={item} />
          </li>
        ))}
      </ul>
      <Pagination page={page} totalPages={query.data.totalPages} onChange={onPage} />
    </div>
  )
}

function NoteRow({ item }: { item: NotedPost }) {
  return (
    <article className="border-rule flex flex-col gap-3 border-b py-5">
      <PostHeading post={item.post}>
        <span className="font-mono">Edited {formatShortDate(item.note.updatedAt)}</span>
        {item.isBookmarked ? <span>Saved</span> : null}
      </PostHeading>
      <blockquote className="border-accent text-ink line-clamp-4 border-l-2 pl-4 text-sm leading-relaxed whitespace-pre-line">
        {item.note.body}
      </blockquote>
    </article>
  )
}

function PostHeading({ post, children }: { post: PostSummary; children: ReactNode }) {
  return (
    <div className="flex min-w-0 flex-col gap-1.5">
      <h2 className="font-serif text-xl leading-snug font-semibold">
        <Link to={`/posts/${post.slug}`} className="hover:text-accent transition-colors">
          {post.title}
        </Link>
      </h2>
      <p className="text-muted flex flex-wrap gap-x-4 gap-y-1 text-xs">
        <AuthorLink author={post.author} />
        <span className="font-mono">{post.readingTimeMinutes} min</span>
        {children}
      </p>
    </div>
  )
}

function ListSkeleton({ label }: { label: string }) {
  return (
    <div aria-busy="true" aria-label={label} className="flex flex-col gap-3">
      {Array.from({ length: 4 }, (_, index) => (
        <Skeleton key={index} className="h-16 w-full" />
      ))}
    </div>
  )
}
