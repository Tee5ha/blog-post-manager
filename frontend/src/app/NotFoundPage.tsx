import { Link } from 'react-router'
import { buttonClasses } from '@/components/ui/button-classes'
import { useDocumentTitle } from '@/lib/hooks'

export function NotFoundPage({ message = "There's no page at this address." }: { message?: string }) {
  useDocumentTitle('Page not found')
  return (
    <section className="flex flex-col items-start gap-4 py-16">
      <p className="text-accent font-mono text-sm">404</p>
      <h1 className="font-serif text-5xl font-semibold tracking-tight">Page not found</h1>
      <p className="text-muted max-w-prose text-lg">{message}</p>
      <Link to="/" className={buttonClasses('secondary', 'md', 'mt-2')}>
        Back to the front page
      </Link>
    </section>
  )
}
