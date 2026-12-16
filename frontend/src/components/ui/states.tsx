import type { ReactNode } from 'react'
import { Button } from './button'

interface MessageProps {
  title: string
  children?: ReactNode
  action?: ReactNode
}

export function EmptyState({ title, children, action }: MessageProps) {
  return (
    <div className="border-rule flex flex-col items-start gap-3 border-y py-12">
      <h2 className="font-serif text-2xl font-semibold">{title}</h2>
      {children ? <div className="text-muted max-w-prose">{children}</div> : null}
      {action}
    </div>
  )
}

export function ErrorState({
  title,
  message,
  onRetry,
}: {
  title: string
  message: string
  onRetry?: () => void
}) {
  return (
    <div role="alert" className="border-danger/60 flex flex-col items-start gap-3 border-y py-10">
      <h2 className="font-serif text-2xl font-semibold">{title}</h2>
      <p className="text-muted max-w-prose">{message}</p>
      {onRetry ? (
        <Button variant="secondary" onClick={onRetry}>
          Try again
        </Button>
      ) : null}
    </div>
  )
}
