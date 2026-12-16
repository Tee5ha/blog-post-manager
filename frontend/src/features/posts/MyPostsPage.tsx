import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Button } from '@/components/ui/button'
import { buttonClasses } from '@/components/ui/button-classes'
import { ConfirmDialog } from '@/components/ui/dialog'
import { Skeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/ui/states'
import { errorMessage } from '@/lib/api/errors'
import type { PostSummary } from '@/lib/api/types'
import { formatShortDate } from '@/lib/format'
import { useDocumentTitle } from '@/lib/hooks'
import { Pagination } from './components/Pagination'
import { usePostList } from './queries'
import { useDeleteWithUndo } from './useDeleteWithUndo'

export default function MyPostsPage() {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const query = usePostList({ page, pageSize: 20, author: 'me', sort: 'newest' })
  const { deleteWithUndo } = useDeleteWithUndo()
  const [pendingDelete, setPendingDelete] = useState<PostSummary | null>(null)
  useDocumentTitle('My posts')

  return (
    <section aria-labelledby="mine-heading" className="flex flex-col gap-8">
      <div className="border-rule-strong flex flex-wrap items-end justify-between gap-4 border-b pb-5">
        <div>
          <h1 id="mine-heading" className="font-serif text-4xl font-semibold tracking-tight">
            My posts
          </h1>
          <p className="text-muted mt-1">Drafts and published posts you've written.</p>
        </div>
        <Link to="/posts/new" className={buttonClasses('primary')}>
          New post
        </Link>
      </div>

      {query.isPending ? (
        <div aria-busy="true" aria-label="Loading your posts" className="flex flex-col gap-3">
          {Array.from({ length: 5 }, (_, index) => (
            <Skeleton key={index} className="h-14 w-full" />
          ))}
        </div>
      ) : query.isError ? (
        <ErrorState
          title="Your posts didn't load"
          message={errorMessage(query.error)}
          onRetry={() => void query.refetch()}
        />
      ) : query.data.items.length === 0 ? (
        <EmptyState
          title="You haven't written anything yet"
          action={
            <Link to="/posts/new" className={buttonClasses('primary')}>
              Write your first post
            </Link>
          }
        >
          Drafts stay private until you publish them.
        </EmptyState>
      ) : (
        <>
          <div>
            <table className="w-full text-sm">
              <caption className="sr-only">Your posts, newest first</caption>
              <thead>
                <tr className="border-rule-strong text-muted border-b text-left">
                  <th scope="col" className="py-2 pr-4 font-medium">
                    Title
                  </th>
                  <th scope="col" className="py-2 pr-4 font-medium">
                    Status
                  </th>
                  <th scope="col" className="hidden py-2 pr-4 font-medium sm:table-cell">
                    Updated
                  </th>
                  <th scope="col" className="py-2 text-right font-medium">
                    <span className="sr-only">Actions</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {query.data.items.map((post) => (
                  <tr key={post.id} className="border-rule border-b">
                    <td className="py-3 pr-4">
                      <Link
                        to={`/posts/${post.slug}`}
                        className="hover:text-accent font-serif text-base font-semibold"
                      >
                        {post.title}
                      </Link>
                    </td>
                    <td className="py-3 pr-4">
                      <span className={post.status === 'draft' ? 'text-accent' : 'text-muted'}>
                        {post.status === 'draft' ? 'Draft' : 'Published'}
                      </span>
                    </td>
                    <td className="text-muted hidden py-3 pr-4 font-mono text-xs tabular-nums sm:table-cell">
                      <time dateTime={post.updatedAt}>{formatShortDate(post.updatedAt)}</time>
                    </td>
                    <td className="py-3 text-right">
                      <div className="flex flex-col items-end gap-1 sm:flex-row sm:justify-end sm:gap-3">
                        <Link
                          to={`/posts/${post.id}/edit`}
                          className={buttonClasses('ghost', 'md', 'px-2 text-sm')}
                        >
                          Edit<span className="sr-only"> {post.title}</span>
                        </Link>
                        <Button
                          variant="ghost"
                          className="px-2 text-sm"
                          onClick={() => setPendingDelete(post)}
                        >
                          Delete<span className="sr-only"> {post.title}</span>
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination
            page={query.data.page}
            totalPages={query.data.totalPages}
            onChange={(next) => setParams(next === 1 ? {} : { page: String(next) })}
          />
        </>
      )}

      <ConfirmDialog
        open={pendingDelete !== null}
        onOpenChange={(open) => {
          if (!open) setPendingDelete(null)
        }}
        title="Delete this post?"
        description={
          pendingDelete
            ? `“${pendingDelete.title}” will be removed. You can undo this for a few seconds.`
            : ''
        }
        confirmLabel="Delete post"
        destructive
        onConfirm={() => {
          if (pendingDelete) void deleteWithUndo(pendingDelete)
        }}
      />
    </section>
  )
}
