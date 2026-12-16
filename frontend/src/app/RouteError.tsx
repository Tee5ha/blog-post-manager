import { isRouteErrorResponse, Link, useRouteError } from 'react-router'
import { buttonClasses } from '@/components/ui/button-classes'
import { NotFoundPage } from './NotFoundPage'

export function RouteError() {
  const error = useRouteError()
  if (isRouteErrorResponse(error) && error.status === 404) return <NotFoundPage />

  return (
    <section role="alert" className="flex flex-col items-start gap-4 py-16">
      <h1 className="font-serif text-4xl font-semibold tracking-tight">This page ran into a problem</h1>
      <p className="text-muted max-w-prose">
        Reload the page to try again. If it keeps happening, go back to the front page.
      </p>
      <div className="flex gap-3">
        <button type="button" className={buttonClasses('primary')} onClick={() => window.location.reload()}>
          Reload page
        </button>
        <Link to="/" className={buttonClasses('secondary')}>
          Front page
        </Link>
      </div>
    </section>
  )
}
