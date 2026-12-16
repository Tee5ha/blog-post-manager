import { LayoutGrid, List, Search } from 'lucide-react'
import { ToggleGroup } from 'radix-ui'
import type { PostSort, TagCount } from '@/lib/api/types'
import { cn } from '@/lib/cn'

export type ViewMode = 'grid' | 'list'

interface ListToolbarProps {
  search: string
  onSearchChange: (value: string) => void
  sort: PostSort
  onSortChange: (sort: PostSort) => void
  view: ViewMode
  onViewChange: (view: ViewMode) => void
  tags: TagCount[]
  activeTag: string | undefined
  onTagChange: (tag: string | undefined) => void
}

const sortLabels: Record<PostSort, string> = {
  newest: 'Newest first',
  oldest: 'Oldest first',
  title: 'Title A to Z',
}

export function ListToolbar(props: ListToolbarProps) {
  const topTags = [...props.tags].sort((a, b) => b.postCount - a.postCount).slice(0, 10)

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center">
        <label className="border-rule focus-within:border-ink bg-surface flex h-10 flex-1 items-center gap-2 border px-3">
          <Search aria-hidden="true" className="text-muted size-4 shrink-0" />
          <input
            id="search"
            type="search"
            aria-label="Search posts"
            value={props.search}
            onChange={(event) => props.onSearchChange(event.target.value)}
            placeholder="Search titles and text…"
            maxLength={100}
            autoComplete="off"
            className="placeholder:text-muted/80 h-full w-full bg-transparent focus:outline-none"
          />
          <kbd
            aria-hidden="true"
            className="text-muted border-rule hidden border px-1.5 font-mono text-[11px] sm:inline"
          >
            /
          </kbd>
        </label>
        <div className="flex items-center gap-3">
          <label className="sr-only" htmlFor="sort">
            Sort posts
          </label>
          <select
            id="sort"
            value={props.sort}
            onChange={(event) => props.onSortChange(event.target.value as PostSort)}
            className="border-rule bg-surface text-ink hover:border-muted h-10 border px-2 text-sm"
          >
            {Object.entries(sortLabels).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </select>
          <ToggleGroup.Root
            type="single"
            value={props.view}
            onValueChange={(value) => {
              if (value === 'grid' || value === 'list') props.onViewChange(value)
            }}
            aria-label="Layout"
            className="border-rule flex h-10 border"
          >
            <ToggleGroup.Item
              value="grid"
              aria-label="Front page layout"
              className="data-[state=on]:bg-ink data-[state=on]:text-paper flex w-10 items-center justify-center"
            >
              <LayoutGrid aria-hidden="true" className="size-4" />
            </ToggleGroup.Item>
            <ToggleGroup.Item
              value="list"
              aria-label="Index layout"
              className="data-[state=on]:bg-ink data-[state=on]:text-paper flex w-10 items-center justify-center"
            >
              <List aria-hidden="true" className="size-4" />
            </ToggleGroup.Item>
          </ToggleGroup.Root>
        </div>
      </div>
      {topTags.length > 0 ? (
        <ul
          aria-label="Filter by tag"
          className="-mx-4 flex gap-2 overflow-x-auto px-4 pb-1 sm:mx-0 sm:flex-wrap sm:overflow-visible sm:px-0 sm:pb-0"
        >
          {topTags.map((tag) => {
            const active = props.activeTag === tag.name
            return (
              <li key={tag.name}>
                <button
                  type="button"
                  translate="no"
                  aria-pressed={active}
                  onClick={() => props.onTagChange(active ? undefined : tag.name)}
                  className={cn(
                    'h-8 border px-3 font-mono text-xs whitespace-nowrap transition-colors',
                    active ? 'border-ink bg-ink text-paper' : 'border-rule hover:border-ink',
                  )}
                >
                  {tag.name}
                  <span className={cn('ml-2 tabular-nums', active ? 'text-paper/70' : 'text-muted')}>
                    {tag.postCount}
                  </span>
                </button>
              </li>
            )
          })}
        </ul>
      ) : null}
    </div>
  )
}
