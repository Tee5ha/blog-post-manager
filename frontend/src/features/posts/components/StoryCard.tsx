import { Link } from 'react-router'
import type { PostSummary } from '@/lib/api/types'
import { cn, revealStyle } from '@/lib/cn'
import { coverSeed } from '../guilloche'
import { AuthorLink } from './AuthorLink'
import { Cover } from './Cover'
import { PostMeta } from './PostMeta'

interface StoryProps {
  post: PostSummary
  index: number
  className?: string
}

export function LeadStory({ post, index }: StoryProps) {
  return (
    <article
      className="reveal border-rule-strong grid gap-6 border-b pb-10 md:grid-cols-[minmax(0,7fr)_minmax(0,5fr)] md:gap-10"
      style={revealStyle(index)}
    >
      <div className="flex flex-col justify-end gap-4 md:order-1">
        <h2 className="font-serif text-4xl leading-[1.05] font-semibold tracking-tight text-balance sm:text-5xl lg:text-6xl">
          <Link to={`/posts/${post.slug}`} className="hover:text-accent transition-colors">
            {post.title}
          </Link>
        </h2>
        <p className="text-muted max-w-prose font-serif text-lg leading-relaxed text-pretty sm:text-xl">
          {post.excerpt}
        </p>
        <PostMeta post={post} />
      </div>
      <Link to={`/posts/${post.slug}`} tabIndex={-1} aria-hidden="true" className="md:order-2">
        <Cover seed={coverSeed(post)} />
      </Link>
    </article>
  )
}

export function StoryCard({ post, index, className }: StoryProps) {
  return (
    <article className={cn('reveal group flex flex-col gap-3', className)} style={revealStyle(index)}>
      <Link to={`/posts/${post.slug}`} tabIndex={-1} aria-hidden="true">
        <Cover seed={coverSeed(post)} className="aspect-[5/2] sm:aspect-[8/5]" />
      </Link>
      <h3 className="font-serif text-2xl leading-tight font-semibold text-balance">
        <Link to={`/posts/${post.slug}`} className="group-hover:text-accent transition-colors">
          {post.title}
        </Link>
      </h3>
      <p className="text-muted line-clamp-3 font-serif text-base leading-relaxed text-pretty">
        {post.excerpt}
      </p>
      <PostMeta post={post} className="mt-auto" />
    </article>
  )
}

export function ColumnStory({ post, index, className }: StoryProps) {
  return (
    <article className={cn('reveal group flex gap-4', className)} style={revealStyle(index)}>
      <div className="flex min-w-0 flex-1 flex-col gap-2">
        <h3 className="font-serif text-xl leading-snug font-semibold text-balance">
          <Link to={`/posts/${post.slug}`} className="group-hover:text-accent transition-colors">
            {post.title}
          </Link>
        </h3>
        <p className="text-muted line-clamp-3 font-serif text-[15px] leading-relaxed text-pretty">
          {post.excerpt}
        </p>
        <PostMeta post={post} className="mt-auto pt-1" />
      </div>
      <Link to={`/posts/${post.slug}`} tabIndex={-1} aria-hidden="true" className="w-20 shrink-0 sm:hidden">
        <Cover seed={coverSeed(post)} className="aspect-square" />
      </Link>
    </article>
  )
}

export function IndexRow({ post, index }: StoryProps) {
  return (
    <article
      className="reveal border-rule grid gap-2 border-b py-5 sm:grid-cols-[8rem_minmax(0,1fr)] sm:gap-6"
      style={revealStyle(index)}
    >
      <time
        dateTime={post.publishedAt ?? post.updatedAt}
        className="text-muted pt-1.5 font-mono text-xs tabular-nums"
      >
        {new Date(post.publishedAt ?? post.updatedAt).toLocaleDateString('en-GB', {
          day: '2-digit',
          month: 'short',
          year: 'numeric',
        })}
      </time>
      <div className="flex flex-col gap-1.5">
        <h3 className="font-serif text-xl leading-snug font-semibold">
          <Link to={`/posts/${post.slug}`} className="hover:text-accent transition-colors">
            {post.title}
          </Link>
        </h3>
        <p className="text-muted line-clamp-2 text-sm leading-relaxed">{post.excerpt}</p>
        <p className="text-muted flex flex-wrap gap-x-4 text-xs">
          <AuthorLink author={post.author} />
          <span className="font-mono">{post.readingTimeMinutes} min</span>
          {post.tags.map((tag) => (
            <span key={tag} className="font-mono">
              #{tag}
            </span>
          ))}
          {post.status === 'draft' ? <span className="text-accent font-medium">Draft</span> : null}
        </p>
      </div>
    </article>
  )
}
