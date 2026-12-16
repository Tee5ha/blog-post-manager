import { Dialog } from '@/components/ui/dialog'

const shortcuts: [string, string][] = [
  ['Ctrl K', 'Open search and commands'],
  ['/', 'Search posts'],
  ['N', 'Write a new post'],
  ['Ctrl S', 'Save in the editor'],
  ['Esc', 'Leave focus mode or close a dialog'],
  ['?', 'Show this list'],
]

export function ShortcutsDialog({
  open,
  onOpenChange,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title="Keyboard shortcuts"
      description="On a Mac, use Cmd instead of Ctrl."
    >
      <dl className="divide-rule border-rule divide-y border-y text-sm">
        {shortcuts.map(([keys, action]) => (
          <div key={keys} className="flex items-center justify-between gap-4 py-2.5">
            <dt>{action}</dt>
            <dd>
              <kbd className="border-rule bg-surface border px-2 py-0.5 font-mono text-xs">{keys}</kbd>
            </dd>
          </div>
        ))}
      </dl>
    </Dialog>
  )
}
