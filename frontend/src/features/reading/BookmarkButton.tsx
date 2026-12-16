import { Bookmark, BookmarkCheck } from 'lucide-react'
import { Link, useLocation } from 'react-router'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { buttonClasses } from '@/components/ui/button-classes'
import { errorMessage } from '@/lib/api/errors'
import { useToggleBookmark } from './queries'

interface BookmarkButtonProps {
  postId: string
  signedIn: boolean
  isBookmarked: boolean | undefined
}

export function BookmarkButton({ postId, signedIn, isBookmarked }: BookmarkButtonProps) {
  const location = useLocation()
  const toggle = useToggleBookmark(postId)

  if (!signedIn) {
    const from = encodeURIComponent(location.pathname)
    return (
      <Link to={`/login?from=${from}`} className={buttonClasses('secondary', 'sm')}>
        <Bookmark aria-hidden="true" className="size-4" />
        Save
      </Link>
    )
  }

  const saved = isBookmarked === true
  const Icon = saved ? BookmarkCheck : Bookmark

  return (
    <Button
      variant="secondary"
      size="sm"
      aria-pressed={saved}
      disabled={isBookmarked === undefined}
      onClick={() =>
        toggle.mutate(!saved, {
          onSuccess: () => toast.success(saved ? 'Removed from your library' : 'Saved to your library'),
          onError: (error) => toast.error(errorMessage(error)),
        })
      }
      className={saved ? 'border-accent text-accent' : undefined}
    >
      <Icon aria-hidden="true" className="size-4" />
      {saved ? 'Saved' : 'Save'}
    </Button>
  )
}
