import { Check, NotebookPen } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Link, useLocation } from 'react-router'
import { Button } from '@/components/ui/button'
import { Textarea } from '@/components/ui/field'
import { errorMessage } from '@/lib/api/errors'
import type { Note } from '@/lib/api/types'
import { formatShortDate } from '@/lib/format'
import { useDeleteNote, useSaveNote } from './queries'

export const noteMaxLength = 5000
const autosaveDelayMs = 1500

export function NotePanel({ postId, note }: { postId: string; note: Note | null }) {
  const [draft, setDraft] = useState(note?.body ?? '')
  const save = useSaveNote(postId)
  const remove = useDeleteNote(postId)
  const timer = useRef<number | undefined>(undefined)
  const lastSent = useRef<string | null>(note?.body ?? null)
  const savedBody = note?.body ?? ''
  const dirty = draft.trim() !== savedBody

  useEffect(() => () => window.clearTimeout(timer.current), [])

  const commit = (value: string) => {
    window.clearTimeout(timer.current)
    const body = value.trim()
    if (body.length === 0 || body === lastSent.current || body.length > noteMaxLength) return
    lastSent.current = body
    save.mutate(body, {
      onError: () => {
        lastSent.current = null
      },
    })
  }

  const status = save.isPending
    ? 'Saving…'
    : save.isError
      ? `Not saved. ${errorMessage(save.error)}`
      : dirty && draft.trim().length > 0
        ? 'Unsaved changes'
        : note
          ? `Saved ${formatShortDate(note.updatedAt)}`
          : ''

  return (
    <section aria-labelledby="note-heading" className="border-rule-strong flex flex-col gap-3 border-t pt-4">
      <div>
        <h2 id="note-heading" className="flex items-center gap-2 font-serif text-lg font-semibold">
          <NotebookPen aria-hidden="true" className="size-4" />
          Your notes
        </h2>
        <p className="text-muted text-xs">Private. Only you can see these.</p>
      </div>
      <label htmlFor="post-note" className="sr-only">
        Private note on this post
      </label>
      <Textarea
        id="post-note"
        rows={6}
        maxLength={noteMaxLength}
        value={draft}
        placeholder="What stayed with you? What do you disagree with?…"
        aria-describedby="note-status"
        onChange={(event) => {
          const { value } = event.currentTarget
          setDraft(value)
          window.clearTimeout(timer.current)
          timer.current = window.setTimeout(() => commit(value), autosaveDelayMs)
        }}
        onBlur={() => commit(draft)}
        onKeyDown={(event) => {
          if ((event.ctrlKey || event.metaKey) && event.key === 'Enter') {
            event.preventDefault()
            commit(draft)
          }
        }}
        className="resize-y text-sm"
      />
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p
          id="note-status"
          aria-live="polite"
          className={save.isError ? 'text-danger text-xs' : 'text-muted text-xs'}
        >
          {status}
        </p>
        <span className="text-muted font-mono text-xs tabular-nums">
          {draft.length}/{noteMaxLength}
        </span>
      </div>
      <div className="flex gap-2">
        {note && !dirty && !save.isPending ? (
          <span className="text-ink inline-flex h-8 items-center gap-1.5 text-sm font-medium">
            <Check aria-hidden="true" className="text-accent size-4" />
            Note saved
          </span>
        ) : (
          <Button
            size="sm"
            disabled={draft.trim().length === 0 || save.isPending}
            onClick={() => commit(draft)}
          >
            {save.isPending ? 'Saving…' : 'Save note'}
          </Button>
        )}
        {note ? (
          <Button
            variant="ghost"
            className="px-2 text-sm"
            disabled={remove.isPending}
            onClick={() => {
              window.clearTimeout(timer.current)
              remove.mutate(undefined, {
                onSuccess: () => {
                  lastSent.current = null
                  setDraft('')
                },
              })
            }}
          >
            Delete note
          </Button>
        ) : null}
      </div>
    </section>
  )
}

export function NoteSignInPrompt() {
  const location = useLocation()
  return (
    <p className="border-rule-strong text-muted border-t pt-4 text-sm">
      <Link
        to={`/login?from=${encodeURIComponent(location.pathname)}`}
        className="text-ink hover:text-accent underline underline-offset-4"
      >
        Sign in
      </Link>{' '}
      to save this post and keep private notes on it.
    </p>
  )
}
