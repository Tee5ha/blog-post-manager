import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { buttonClasses } from '@/components/ui/button-classes'
import { Skeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/ui/states'
import { errorMessage } from '@/lib/api/errors'
import type { PostSort, PostSummary } from '@/lib/api/types'
import { cn } from '@/lib/cn'
import { useDebouncedValue, useDocumentTitle } from '@/lib/hooks'
import { readStorage, writeStorage } from '@/lib/storage'
import { Pagination } from './components/Pagination'
import { ColumnStory, IndexRow, LeadStory, StoryCard } from './components/StoryCard'
import { ListToolbar, type ViewMode } from './components/ListToolbar'
import { splitFrontPage } from './layout'
import { usePostList, useTags } from './queries'

const sorts: PostSort[] = ['newest', 'oldest', 'title']
const viewKey = 'editique:view'

function parseSort(value: string | null): PostSort {
  return sorts.find((sort) => sort === value) ?? 'newest'
}

function parsePage(value: string | null): number {
  const page = Number(value)
  return Number.isInteger(page) && page > 0 ? page : 1
}

export default function HomePage() {
  const [params, setParams] = useSearchParams()
  const urlSearch = params.get('q') ?? ''
  const tag = params.get('tag') ?? undefined
  const sort = parseSort(params.get('sort'))
  const page = parsePage(params.get('page'))

  const [search, setSearch] = useState(urlSearch)
  const [seenUrlSearch, setSeenUrlSearch] = useState(urlSearch)
  if (urlSearch !== seenUrlSearch) {
    setSeenUrlSearch(urlSearch)
    if (urlSearch.trim() !== search.trim()) setSearch(urlSearch)
  }
  const debouncedSearch = useDebouncedValue(search.trim(), 300)

  const [view, setView] = useState<ViewMode>(
    () => readStorage(viewKey, (value) => (value === 'list' || value === 'grid' ? value : null)) ?? 'grid',
  )

  const updateParams = (changes: Record<string, string | undefined>) => {
    setParams(
      (current) => {
        const next = new URLSearchParams(current)
        for (const [key, value] of Object.entries(changes)) {
          if (value === undefined || value === '') next.delete(key)
          else next.set(key, value)
        }
        return next
      },
      { replace: true },
    )
  }

  useEffect(() => {
    if (debouncedSearch !== search.trim() || debouncedSearch === urlSearch.trim()) return
    setParams(
      (current) => {
        const next = new URLSearchParams(current)
        if (debouncedSearch) next.set('q', debouncedSearch)
        else next.delete('q')
        next.delete('page')
        return next
      },
      { replace: true },
    )
  }, [debouncedSearch, search, urlSearch, setParams])

  const listQuery = usePostList({ page, search: urlSearch.trim() || undefined, tag, sort })
  const tagsQuery = useTags()
  const filtered = Boolean(urlSearch.trim() || tag)
  useDocumentTitle(undefined)

  const changeView = (next: ViewMode) => {
    setView(next)
    writeStorage(viewKey, next)
  }

  const clearFilters = () => {
    setSearch('')
    updateParams({ q: undefined, tag: undefined, page: undefined })
  }

  return (
    <section aria-labelledby="home-heading" className="flex flex-col gap-8">
      <h1 id="home-heading" className="sr-only">
        Latest posts
      </h1>
      <ListToolbar
        search={search}
        onSearchChange={setSearch}
        sort={sort}
        onSortChange={(next) => updateParams({ sort: next === 'newest' ? undefined : next, page: undefined })}
        view={view}
        onViewChange={changeView}
        tags={tagsQuery.data ?? []}
        activeTag={tag}
        onTagChange={(next) => updateParams({ tag: next, page: undefined })}
      />

      {listQuery.isPending ? (
        <ListSkeleton view={view} />
      ) : listQuery.isError ? (
        <ErrorState
          title="Posts didn't load"
          message={errorMessage(listQuery.error)}
          onRetry={() => void listQuery.refetch()}
        />
      ) : listQuery.data.items.length === 0 ? (
        filtered ? (
          <EmptyState
            title="No posts match"
            action={
              <button type="button" onClick={clearFilters} className={buttonClasses('secondary')}>
                Clear search and tag
              </button>
            }
          >
            Try a different word, or clear the search and tag.
          </EmptyState>
        ) : (
          <EmptyState
            title="Nothing published yet"
            action={
              <Link to="/posts/new" className={buttonClasses('primary')}>
                Write the first post
              </Link>
            }
          >
            Published posts appear here, newest first.
          </EmptyState>
        )
      ) : (
        <div
          className={cn(
            'flex flex-col gap-10 transition-opacity',
            listQuery.isPlaceholderData && 'opacity-60',
          )}
        >
          <p className="sr-only" aria-live="polite">
            {listQuery.data.totalCount} posts found
          </p>
          {view === 'grid' ? (
            <StoryGrid items={listQuery.data.items} withLead={page === 1 && !filtered && sort === 'newest'} />
          ) : (
            <div className="border-rule-strong border-t">
              {listQuery.data.items.map((post, index) => (
                <IndexRow key={post.id} post={post} index={index} />
              ))}
            </div>
          )}
          <Pagination
            page={listQuery.data.page}
            totalPages={listQuery.data.totalPages}
            onChange={(next) => {
              updateParams({ page: next === 1 ? undefined : String(next) })
              window.scrollTo({ top: 0 })
            }}
          />
        </div>
      )}
    </section>
  )
}

function StoryGrid({ items, withLead }: { items: PostSummary[]; withLead: boolean }) {
  const [lead, ...rest] = items
  const { featured, columns } = splitFrontPage(withLead ? rest : items)
  const firstColumnIndex = (withLead ? 1 : 0) + featured.length
  return (
    <>
      {withLead && lead ? <LeadStory post={lead} index={0} /> : null}
      {featured.length > 0 ? (
        <div className="border-rule-strong grid gap-y-10 border-b pb-10 sm:grid-cols-2">
          {featured.map((post, index) => (
            <StoryCard
              key={post.id}
              post={post}
              index={index + (withLead ? 1 : 0)}
              className="sm:even:border-rule sm:odd:pr-8 sm:even:border-l sm:even:pl-8"
            />
          ))}
        </div>
      ) : null}
      {columns.length > 0 ? (
        <div className="grid sm:grid-cols-2 lg:grid-cols-3">
          {columns.map((post, index) => (
            <ColumnStory
              key={post.id}
              post={post}
              index={firstColumnIndex + index}
              className="border-rule border-b py-6 sm:max-lg:odd:pr-6 sm:max-lg:even:border-l sm:max-lg:even:pl-6 lg:px-6 lg:[&:not(:nth-child(3n+1))]:border-l lg:[&:nth-child(3n)]:pr-0 lg:[&:nth-child(3n+1)]:pl-0"
            />
          ))}
        </div>
      ) : null}
    </>
  )
}

function ListSkeleton({ view }: { view: ViewMode }) {
  return (
    <div aria-busy="true" aria-label="Loading posts" className="flex flex-col gap-10">
      {view === 'grid' ? (
        <div className="grid gap-x-8 gap-y-12 sm:grid-cols-2 lg:grid-cols-3">
          {Array.from({ length: 6 }, (_, index) => (
            <div key={index} className="flex flex-col gap-3">
              <Skeleton className="aspect-[8/5] w-full" />
              <Skeleton className="h-7 w-4/5" />
              <Skeleton className="h-4 w-full" />
              <Skeleton className="h-4 w-2/3" />
            </div>
          ))}
        </div>
      ) : (
        Array.from({ length: 6 }, (_, index) => <Skeleton key={index} className="h-20 w-full" />)
      )}
    </div>
  )
}
