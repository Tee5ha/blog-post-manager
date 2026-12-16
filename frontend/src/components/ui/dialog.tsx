import { AlertDialog as AlertPrimitive, Dialog as DialogPrimitive } from 'radix-ui'
import { useRef, type ReactNode } from 'react'
import { cn } from '@/lib/cn'
import { Button } from './button'

const overlayClasses = 'fixed inset-0 z-40 bg-ink/40 backdrop-blur-[1px]'
const contentClasses =
  'fixed top-1/2 left-1/2 z-50 w-[min(92vw,32rem)] -translate-x-1/2 -translate-y-1/2 border border-rule-strong bg-paper p-6 overscroll-contain focus:outline-none'

interface DialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  description?: ReactNode
  children?: ReactNode
  className?: string
}

export function Dialog({ open, onOpenChange, title, description, children, className }: DialogProps) {
  return (
    <DialogPrimitive.Root open={open} onOpenChange={onOpenChange}>
      <DialogPrimitive.Portal>
        <DialogPrimitive.Overlay className={overlayClasses} />
        <DialogPrimitive.Content className={cn(contentClasses, className)}>
          <DialogPrimitive.Title className="font-serif text-2xl font-semibold">{title}</DialogPrimitive.Title>
          {description ? (
            <DialogPrimitive.Description className="text-muted mt-2 text-sm">
              {description}
            </DialogPrimitive.Description>
          ) : (
            <DialogPrimitive.Description className="sr-only">{title}</DialogPrimitive.Description>
          )}
          <div className="mt-5">{children}</div>
          <DialogPrimitive.Close asChild>
            <Button variant="ghost" className="absolute top-4 right-4 text-sm">
              Close
            </Button>
          </DialogPrimitive.Close>
        </DialogPrimitive.Content>
      </DialogPrimitive.Portal>
    </DialogPrimitive.Root>
  )
}

interface ConfirmDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  description: ReactNode
  confirmLabel: string
  cancelLabel?: string
  destructive?: boolean
  onConfirm: () => void
  onCancel?: () => void
  secondaryAction?: { label: string; onSelect: () => void }
}

export function ConfirmDialog({
  open,
  onOpenChange,
  title,
  description,
  confirmLabel,
  cancelLabel = 'Cancel',
  destructive = false,
  onConfirm,
  onCancel,
  secondaryAction,
}: ConfirmDialogProps) {
  const actedRef = useRef(false)
  const act = (handler: () => void) => () => {
    actedRef.current = true
    handler()
  }
  const handleOpenChange = (next: boolean) => {
    if (!next && !actedRef.current) onCancel?.()
    actedRef.current = false
    onOpenChange(next)
  }

  return (
    <AlertPrimitive.Root open={open} onOpenChange={handleOpenChange}>
      <AlertPrimitive.Portal>
        <AlertPrimitive.Overlay className={overlayClasses} />
        <AlertPrimitive.Content className={contentClasses}>
          <AlertPrimitive.Title className="font-serif text-2xl font-semibold">{title}</AlertPrimitive.Title>
          <AlertPrimitive.Description className="text-muted mt-2 text-sm leading-relaxed">
            {description}
          </AlertPrimitive.Description>
          <div className="mt-6 flex flex-wrap justify-end gap-2">
            <AlertPrimitive.Cancel asChild>
              <Button variant="ghost" className="px-2">
                {cancelLabel}
              </Button>
            </AlertPrimitive.Cancel>
            {secondaryAction ? (
              <AlertPrimitive.Action asChild>
                <Button variant="secondary" onClick={act(secondaryAction.onSelect)}>
                  {secondaryAction.label}
                </Button>
              </AlertPrimitive.Action>
            ) : null}
            <AlertPrimitive.Action asChild>
              <Button variant={destructive ? 'danger' : 'primary'} onClick={act(onConfirm)}>
                {confirmLabel}
              </Button>
            </AlertPrimitive.Action>
          </div>
        </AlertPrimitive.Content>
      </AlertPrimitive.Portal>
    </AlertPrimitive.Root>
  )
}
