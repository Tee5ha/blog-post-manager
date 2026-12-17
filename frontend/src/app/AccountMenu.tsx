import { BookMarked, ChevronDown, FileText, LogOut, UserRound, UserRoundPen } from 'lucide-react'
import { DropdownMenu } from 'radix-ui'
import type { ReactNode } from 'react'
import { useNavigate } from 'react-router'
import type { User } from '@/lib/api/types'

const itemClasses =
  'flex cursor-pointer items-center gap-2.5 rounded-sm px-2.5 py-2 text-sm text-ink outline-none data-highlighted:bg-ink/5 data-highlighted:text-accent'

export function AccountMenu({ user, onSignOut }: { user: User; onSignOut: () => void }) {
  const navigate = useNavigate()

  const item = (to: string, icon: ReactNode, label: string) => (
    <DropdownMenu.Item className={itemClasses} onSelect={() => void navigate(to)}>
      {icon}
      {label}
    </DropdownMenu.Item>
  )

  return (
    <DropdownMenu.Root modal={false}>
      <DropdownMenu.Trigger className="border-rule hover:border-muted data-[state=open]:border-ink flex items-center gap-2 rounded-full border py-0.5 pr-2.5 pl-0.5 transition-colors focus-visible:outline-2 focus-visible:outline-offset-2">
        <span
          aria-hidden="true"
          className="bg-ink text-paper flex size-7 items-center justify-center rounded-full text-xs font-semibold"
        >
          {user.displayName.trim().charAt(0).toUpperCase()}
        </span>
        <span className="text-ink max-w-[10rem] truncate text-sm font-medium">
          <span className="sr-only">Account menu for </span>
          {user.displayName}
        </span>
        <ChevronDown aria-hidden="true" className="text-muted size-3.5" />
      </DropdownMenu.Trigger>
      <DropdownMenu.Portal>
        <DropdownMenu.Content
          align="end"
          sideOffset={8}
          className="border-rule bg-paper z-50 w-60 rounded-md border p-1.5 shadow-lg shadow-black/10"
        >
          <div className="px-2.5 pt-1.5 pb-2">
            <p className="truncate text-sm font-medium">{user.displayName}</p>
            <p className="text-muted truncate text-xs">{user.email}</p>
          </div>
          <DropdownMenu.Separator className="bg-rule my-1 h-px" />
          {item(`/writers/${user.id}`, <UserRound aria-hidden="true" className="size-4" />, 'View profile')}
          {item('/me/profile', <UserRoundPen aria-hidden="true" className="size-4" />, 'Edit profile')}
          {item('/me/posts', <FileText aria-hidden="true" className="size-4" />, 'My posts')}
          {item('/me/library', <BookMarked aria-hidden="true" className="size-4" />, 'Library')}
          <DropdownMenu.Separator className="bg-rule my-1 h-px" />
          <DropdownMenu.Item className={itemClasses} onSelect={onSignOut}>
            <LogOut aria-hidden="true" className="size-4" />
            Sign out
          </DropdownMenu.Item>
        </DropdownMenu.Content>
      </DropdownMenu.Portal>
    </DropdownMenu.Root>
  )
}
