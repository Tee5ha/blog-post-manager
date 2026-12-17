import { Link, useParams, useSearchParams } from 'react-router'
import { buttonClasses } from '@/components/ui/button-classes'
import { Skeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/ui/states'
import { NotFoundPage } from '@/app/NotFoundPage'
import { errorMessage, isApiError } from '@/lib/api/errors'
import type { WriterProfile } from '@/lib/api/types'
import { useDocumentTitle } from '@/lib/hooks'
import { useAuth } from '../auth/auth-context'
import { IndexRow } from '../posts/components/StoryCard'
import { Pagination } from '../posts/components/Pagination'
import { usePostList } from '../posts/queries'
import { useWriter } from './queries'

const memberSinceFormatter = new Intl.DateTimeFormat('en-GB', { month: 'long', year: 'numeric' })

export default function WriterPage() {
  const { id = '' } = useParams()
  const query = useWriter(id)
  useDocumentTitle(query.data?.displayName)

  if (query.isPending) return <WriterSkeleton />
  if (query.isError) {
    if (isApiError(query.error, 404) || isApiError(query.error, 400)) {
      return <NotFoundPage message="There's no writer at this address." />
    }
    return (
      <ErrorState
        title="This profile didn't load"
        message={errorMessage(query.error)}
        onRetry={() => void query.refetch()}
      />
    )
  }
  return <Writer writer={query.data} />
}

function Writer({ writer }: { writer: WriterProfile }) {
  const { user } = useAuth()
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const posts = usePostList({ page, pageSize: 10, authorId: writer.id, sort: 'newest' })
  const isMe = user?.id === writer.id
  const postCount = `${writer.publishedPostCount} published ${writer.publishedPostCount === 1 ? 'post' : 'posts'}`

  return (
    <div className="flex flex-col gap-10">
      <header className="border-rule-strong flex flex-col gap-4 border-b pb-8">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <h1 className="font-serif text-5xl leading-none font-semibold tracking-tight sm:text-6xl">
            {writer.displayName}
          </h1>
          {isMe ? (
            <Link to="/me/profile" className={buttonClasses('secondary', 'sm')}>
              Edit profile
            </Link>
          ) : null}
        </div>
        {writer.bio ? (
          <p className="text-ink max-w-2xl font-serif text-xl leading-relaxed text-pretty italic">
            {writer.bio}
          </p>
        ) : isMe ? (
          <p className="text-muted">
            Add a short bio so readers know what you write about.{' '}
            <Link to="/me/profile" className="text-ink hover:text-accent underline underline-offset-4">
              Add a bio
            </Link>
          </p>
        ) : null}
        <p className="text-muted flex flex-wrap gap-x-5 gap-y-1 font-mono text-xs">
          <span>Writing since {memberSinceFormatter.format(new Date(writer.memberSince))}</span>
          <span>{postCount}</span>
        </p>
      </header>

      <section aria-labelledby="writer-posts" className="flex flex-col gap-6">
        <h2 id="writer-posts" className="font-serif text-2xl font-semibold">
          Posts
        </h2>
        {posts.isPending ? (
          <div aria-busy="true" aria-label="Loading posts" className="flex flex-col gap-3">
            {Array.from({ length: 3 }, (_, index) => (
              <Skeleton key={index} className="h-20 w-full" />
            ))}
          </div>
        ) : posts.isError ? (
          <ErrorState
            title="Posts didn't load"
            message={errorMessage(posts.error)}
            onRetry={() => void posts.refetch()}
          />
        ) : posts.data.items.length === 0 ? (
          <EmptyState title="No published posts yet">
            {isMe ? 'Posts you publish will appear here.' : 'Check back later.'}
          </EmptyState>
        ) : (
          <>
            <div className="border-rule border-t">
              {posts.data.items.map((post, index) => (
                <IndexRow key={post.id} post={post} index={index} />
              ))}
            </div>
            <Pagination
              page={page}
              totalPages={posts.data.totalPages}
              onChange={(next) =>
                setParams((current) => {
                  const updated = new URLSearchParams(current)
                  if (next > 1) updated.set('page', String(next))
                  else updated.delete('page')
                  return updated
                })
              }
            />
          </>
        )}
      </section>
    </div>
  )
}

function WriterSkeleton() {
  return (
    <div aria-busy="true" aria-label="Loading profile" className="flex flex-col gap-4">
      <Skeleton className="h-14 w-2/3" />
      <Skeleton className="h-6 w-1/2" />
      <Skeleton className="h-4 w-40" />
    </div>
  )
}
