import { Command } from 'cmdk'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { useAuth } from '@/features/auth/auth-context'
import { useTheme } from '@/features/theme/theme'

interface CommandPaletteProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  onShowShortcuts: () => void
}

const itemClasses =
  'flex cursor-pointer items-center justify-between gap-3 px-3 py-2.5 text-sm data-[selected=true]:bg-ink data-[selected=true]:text-paper'

export function CommandPalette({ open, onOpenChange, onShowShortcuts }: CommandPaletteProps) {
  const navigate = useNavigate()
  const { status, logout } = useAuth()
  const { theme, toggle } = useTheme()
  const [search, setSearch] = useState('')

  const run = (action: () => void) => {
    onOpenChange(false)
    setSearch('')
    action()
  }

  const go = (to: string) => run(() => void navigate(to))

  return (
    <Command.Dialog
      open={open}
      onOpenChange={onOpenChange}
      label="Search"
      overlayClassName="fixed inset-0 z-40 bg-ink/40"
      contentClassName="fixed top-[12vh] left-1/2 z-50 w-[min(92vw,36rem)] -translate-x-1/2 border border-rule-strong bg-paper"
    >
      <Command.Input
        value={search}
        onValueChange={setSearch}
        placeholder="Search posts or jump to a page…"
        className="border-rule placeholder:text-muted/80 h-12 w-full border-b bg-transparent px-4 focus:outline-none"
      />
      <Command.List className="max-h-80 overflow-y-auto overscroll-contain p-1">
        <Command.Empty className="text-muted px-3 py-6 text-sm">No posts or actions match.</Command.Empty>
        {search.trim() ? (
          <Command.Group heading="Search" className="text-muted px-2 pt-2 text-xs">
            <Command.Item
              value={`search posts ${search}`}
              onSelect={() => go(`/?q=${encodeURIComponent(search.trim())}`)}
              className={itemClasses}
            >
              Search posts for “{search.trim()}”
            </Command.Item>
          </Command.Group>
        ) : null}
        <Command.Group heading="Go to" className="text-muted px-2 pt-2 text-xs">
          <Command.Item onSelect={() => go('/')} className={itemClasses}>
            Front page
          </Command.Item>
          {status === 'authenticated' ? (
            <>
              <Command.Item onSelect={() => go('/posts/new')} className={itemClasses}>
                Write a new post
              </Command.Item>
              <Command.Item onSelect={() => go('/me/posts')} className={itemClasses}>
                My posts
              </Command.Item>
              <Command.Item onSelect={() => go('/me/profile')} className={itemClasses}>
                Your profile
              </Command.Item>
              <Command.Item onSelect={() => go('/me/library')} className={itemClasses}>
                Library: saved posts and notes
              </Command.Item>
            </>
          ) : (
            <>
              <Command.Item onSelect={() => go('/login')} className={itemClasses}>
                Sign in
              </Command.Item>
              <Command.Item onSelect={() => go('/register')} className={itemClasses}>
                Create an account
              </Command.Item>
            </>
          )}
        </Command.Group>
        <Command.Group heading="Settings" className="text-muted px-2 pt-2 text-xs">
          <Command.Item onSelect={() => run(toggle)} className={itemClasses}>
            {theme === 'dark' ? 'Switch to the day edition' : 'Switch to the night edition'}
          </Command.Item>
          <Command.Item onSelect={() => run(onShowShortcuts)} className={itemClasses}>
            Keyboard shortcuts
          </Command.Item>
          {status === 'authenticated' ? (
            <Command.Item onSelect={() => run(() => void logout())} className={itemClasses}>
              Sign out
            </Command.Item>
          ) : null}
        </Command.Group>
      </Command.List>
    </Command.Dialog>
  )
}
