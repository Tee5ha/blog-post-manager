import { X } from 'lucide-react'
import { useState, type KeyboardEvent } from 'react'
import { controlClasses } from '@/components/ui/field'
import { cn } from '@/lib/cn'
import { normalizeTag, postRules } from './schema'

interface TagInputProps {
  id: string
  tags: string[]
  onChange: (tags: string[]) => void
  onBlur: () => void
  describedBy: string | undefined
  invalid: boolean
}

export function TagInput({ id, tags, onChange, onBlur, describedBy, invalid }: TagInputProps) {
  const [draft, setDraft] = useState('')
  const full = tags.length >= postRules.maxTags

  const commit = () => {
    const tag = normalizeTag(draft)
    setDraft('')
    if (tag && !tags.includes(tag) && !full) onChange([...tags, tag])
  }

  const handleKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === 'Enter' || event.key === ',') {
      event.preventDefault()
      commit()
    } else if (event.key === 'Backspace' && draft === '' && tags.length > 0) {
      onChange(tags.slice(0, -1))
    }
  }

  return (
    <div
      className={cn(
        controlClasses,
        'focus-within:border-ink flex min-h-10 flex-wrap items-center gap-1.5 py-1.5',
        invalid && 'border-danger',
      )}
    >
      {tags.map((tag) => (
        <span
          key={tag}
          className="bg-ink text-paper inline-flex h-7 items-center gap-1 pr-1 pl-2 font-mono text-xs"
        >
          {tag}
          <button
            type="button"
            onClick={() => onChange(tags.filter((item) => item !== tag))}
            aria-label={`Remove tag ${tag}`}
            className="hover:text-accent flex size-5 items-center justify-center"
          >
            <X aria-hidden="true" className="size-3.5" />
          </button>
        </span>
      ))}
      <input
        id={id}
        value={draft}
        onChange={(event) => setDraft(event.target.value)}
        onKeyDown={handleKeyDown}
        onBlur={() => {
          commit()
          onBlur()
        }}
        disabled={full}
        placeholder={
          full ? 'Tag limit reached' : tags.length === 0 ? 'Add a tag and press Enter…' : 'Add another…'
        }
        aria-describedby={describedBy}
        aria-invalid={invalid}
        autoComplete="off"
        spellCheck={false}
        className="placeholder:text-muted/80 h-7 min-w-32 flex-1 bg-transparent font-mono text-sm focus:outline-none disabled:cursor-not-allowed"
      />
    </div>
  )
}
