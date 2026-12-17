import { Moon, Search, Sun } from 'lucide-react'
import { Link, NavLink, useMatch } from 'react-router'
import { useAuth } from '@/features/auth/auth-context'
import { useTheme } from '@/features/theme/theme'
import { cn } from '@/lib/cn'
import { formatEditionDate } from '@/lib/format'

const navLinkClasses = ({ isActive }: { isActive: boolean }) =>
  cn('hover:text-accent transition-colors', isActive && 'text-accent')

export function Masthead({ onOpenPalette }: { onOpenPalette: () => void }) {
  const isHome = useMatch('/') !== null
  const { status, user, logout } = useAuth()
  const { theme, toggle } = useTheme()

  return (
    <header data-chrome className="pt-3">
      <div className="text-muted flex flex-wrap items-center justify-between gap-x-6 gap-y-2 text-sm">
        <p className="font-mono text-xs">{formatEditionDate(new Date())}</p>
        <nav aria-label="Main" className="flex flex-wrap items-center gap-x-5 gap-y-2">
          <button
            type="button"
            onClick={onOpenPalette}
            className="hover:text-accent flex items-center gap-2 transition-colors"
            aria-keyshortcuts="Control+K Meta+K"
          >
            <Search aria-hidden="true" className="size-4" />
            <span className="sr-only sm:not-sr-only">Search</span>
            <kbd
              aria-hidden="true"
              className="border-rule hidden border px-1 font-mono text-[11px] sm:inline"
            >
              Ctrl K
            </kbd>
          </button>
          {status === 'authenticated' ? (
            <>
              <NavLink to="/posts/new" className={navLinkClasses}>
                Write
              </NavLink>
              <NavLink to="/me/posts" className={navLinkClasses}>
                My posts
              </NavLink>
              <NavLink to="/me/library" className={navLinkClasses}>
                Library
              </NavLink>
              <NavLink to="/me/profile" className={navLinkClasses}>
                Profile
              </NavLink>
              <button
                type="button"
                onClick={() => void logout()}
                className="hover:text-accent transition-colors"
              >
                Sign out<span className="sr-only"> {user?.displayName}</span>
              </button>
            </>
          ) : status === 'anonymous' ? (
            <>
              <NavLink to="/login" className={navLinkClasses}>
                Sign in
              </NavLink>
              <NavLink to="/register" className={navLinkClasses}>
                Create account
              </NavLink>
            </>
          ) : null}
          <button
            type="button"
            onClick={toggle}
            aria-label={theme === 'dark' ? 'Switch to the day edition' : 'Switch to the night edition'}
            className="hover:text-accent transition-colors"
          >
            {theme === 'dark' ? (
              <Sun aria-hidden="true" className="size-4" />
            ) : (
              <Moon aria-hidden="true" className="size-4" />
            )}
          </button>
        </nav>
      </div>

      <div className={cn('border-rule-strong mt-3 border-t-4 border-b', isHome ? 'py-6 sm:py-8' : 'py-3')}>
        <div className="flex flex-wrap items-end justify-between gap-x-8 gap-y-2">
          <Link
            to="/"
            translate="no"

            className={cn(
              'font-serif leading-none font-bold tracking-tight',
              isHome ? 'text-7xl sm:text-8xl lg:text-9xl' : 'text-4xl',
            )}
            style={{ fontVariationSettings: "'opsz' 72" }}
          >
            Folio
          </Link>
          {isHome ? (
            <p className="text-muted max-w-xs pb-2 font-serif text-lg leading-snug italic">
              Notes on markets, money and the systems underneath them.
            </p>
          ) : null}
        </div>
      </div>
      {user && isHome ? (
        <p className="text-muted mt-2 text-right text-sm">
          Signed in as{' '}
          <Link to={`/writers/${user.id}`} className="text-ink hover:text-accent">
            {user.displayName}
          </Link>
        </p>
      ) : null}
    </header>
  )
}
