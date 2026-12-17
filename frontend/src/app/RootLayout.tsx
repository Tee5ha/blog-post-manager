import { lazy, Suspense, useEffect, useRef, useState, ViewTransition } from 'react'
import { Outlet, ScrollRestoration, useLocation, useNavigate } from 'react-router'
import { Toaster } from 'sonner'
import { useTheme } from '@/features/theme/theme'
import { isTypingTarget } from '@/lib/hooks'
import { Masthead } from './Masthead'

const CommandPalette = lazy(() =>
  import('@/features/command/CommandPalette').then((module) => ({ default: module.CommandPalette })),
)
const ShortcutsDialog = lazy(() =>
  import('@/features/command/ShortcutsDialog').then((module) => ({ default: module.ShortcutsDialog })),
)

export function RootLayout() {
  const [paletteOpen, setPaletteOpen] = useState(false)
  const [shortcutsOpen, setShortcutsOpen] = useState(false)
  const [paletteUsed, setPaletteUsed] = useState(false)
  const [shortcutsUsed, setShortcutsUsed] = useState(false)
  if (paletteOpen && !paletteUsed) setPaletteUsed(true)
  if (shortcutsOpen && !shortcutsUsed) setShortcutsUsed(true)
  const { theme } = useTheme()
  const location = useLocation()
  const navigate = useNavigate()
  const mainRef = useRef<HTMLElement>(null)
  const firstRender = useRef(true)

  useEffect(() => {
    if (firstRender.current) {
      firstRender.current = false
      return
    }
    if (!location.hash) mainRef.current?.focus({ preventScroll: true })
  }, [location.pathname, location.hash])

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault()
        setPaletteOpen((open) => !open)
        return
      }
      if (event.ctrlKey || event.metaKey || event.altKey || isTypingTarget(event.target)) return
      if (document.querySelector('[role="dialog"], [role="alertdialog"]')) return
      if (event.key === '?') {
        event.preventDefault()
        setShortcutsOpen(true)
      } else if (event.key === '/') {
        const search = document.getElementById('search')
        event.preventDefault()
        if (search) search.focus()
        else
          void Promise.resolve(navigate('/')).then(() =>
            requestAnimationFrame(() => document.getElementById('search')?.focus()),
          )
      } else if (event.key === 'n') {
        void navigate('/posts/new')
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [navigate])

  return (
    <div className="mx-auto flex min-h-dvh w-full max-w-7xl flex-col px-4 sm:px-6">
      <a
        href="#main"
        data-chrome
        className="bg-ink text-paper sr-only z-50 px-3 py-2 focus:not-sr-only focus:fixed focus:top-3 focus:left-3"
      >
        Skip to content
      </a>
      <Masthead onOpenPalette={() => setPaletteOpen(true)} />
      <main id="main" ref={mainRef} tabIndex={-1} className="flex-1 py-8 focus:outline-none sm:py-10">
        <ViewTransition>
          <Outlet />
        </ViewTransition>
      </main>
      <footer
        data-chrome
        className="border-rule text-muted mt-10 flex flex-wrap justify-between gap-4 border-t py-6 text-sm"
      >
        <p>Editique. Written and edited by its contributors.</p>
        <button type="button" onClick={() => setShortcutsOpen(true)} className="hover:text-accent">
          Keyboard shortcuts <kbd className="border-rule ml-1 border px-1 font-mono text-[11px]">?</kbd>
        </button>
      </footer>
      <Suspense fallback={null}>
        {paletteUsed ? (
          <CommandPalette
            open={paletteOpen}
            onOpenChange={setPaletteOpen}
            onShowShortcuts={() => setShortcutsOpen(true)}
          />
        ) : null}
        {shortcutsUsed ? <ShortcutsDialog open={shortcutsOpen} onOpenChange={setShortcutsOpen} /> : null}
      </Suspense>
      <Toaster
        theme={theme}
        position="bottom-left"
        toastOptions={{
          classNames: {
            toast: '!rounded-none !border-rule-strong !bg-paper !text-ink !font-sans',
            actionButton: '!rounded-none !bg-ink !text-paper',
          },
        }}
      />
      <ScrollRestoration />
    </div>
  )
}
