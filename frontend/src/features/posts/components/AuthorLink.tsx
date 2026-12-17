import { Link } from 'react-router'
import type { Author } from '@/lib/api/types'
import { cn } from '@/lib/cn'

export function AuthorLink({ author, className }: { author: Author; className?: string }) {
  return (
    <Link
      to={`/writers/${author.id}`}
      className={cn(
        'text-ink hover:text-accent underline-offset-4 transition-colors hover:underline',
        className,
      )}
    >
      {author.displayName}
    </Link>
  )
}
