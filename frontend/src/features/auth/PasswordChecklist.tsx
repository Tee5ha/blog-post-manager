import { Check, Circle } from 'lucide-react'
import { cn } from '@/lib/cn'
import { passwordRequirements } from './credentials'

export function PasswordChecklist({ password }: { password: string }) {
  return (
    <ul aria-label="Strength requirements" className="grid gap-1 text-xs sm:grid-cols-2">
      {passwordRequirements.map((requirement) => {
        const met = requirement.met(password)
        return (
          <li
            key={requirement.id}
            className={cn('flex items-center gap-1.5', met ? 'text-ink' : 'text-muted')}
          >
            {met ? (
              <Check aria-hidden="true" className="text-accent size-3.5" />
            ) : (
              <Circle aria-hidden="true" className="size-3" />
            )}
            {requirement.label}
            <span className="sr-only">{met ? ' (done)' : ' (not yet)'}</span>
          </li>
        )
      })}
    </ul>
  )
}
