import type { PostSummary } from '@/lib/api/types'
import { cn } from '@/lib/cn'
import { formatShortDate, readingTime } from '@/lib/format'

export function PostMeta({ post, className }: { post: PostSummary; className?: string }) {
  const date = post.publishedAt ?? post.updatedAt
  return (
    <p className={cn('text-muted flex flex-wrap items-baseline gap-x-4 gap-y-1 text-sm', className)}>
      <span className="text-ink">{post.author.displayName}</span>
      <time dateTime={date} className="font-mono text-xs tabular-nums">
        {formatShortDate(date)}
      </time>
      <span className="font-mono text-xs">{readingTime(post.readingTimeMinutes)}</span>
      {post.status === 'draft' ? <span className="text-accent font-medium">Draft</span> : null}
    </p>
  )
}
