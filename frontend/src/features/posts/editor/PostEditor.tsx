import { useMutation } from '@tanstack/react-query'
import { Maximize2, Minimize2, Sparkles } from 'lucide-react'
import { ToggleGroup } from 'radix-ui'
import { useEffect, useEffectEvent, useRef, useState, type SubmitEvent } from 'react'
import { useBlocker, useNavigate } from 'react-router'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { ConfirmDialog } from '@/components/ui/dialog'
import { Field, Input, Textarea } from '@/components/ui/field'
import { assistApi } from '@/lib/api/endpoints'
import { errorMessage, isApiError } from '@/lib/api/errors'
import type { ContentSuggestions, Post, SavePostInput } from '@/lib/api/types'
import { cn } from '@/lib/cn'
import { readStorage, removeStorage, writeStorage } from '@/lib/storage'
import { Markdown } from '../components/Markdown'
import {
  isPostFormValues,
  normalizeTag,
  postRules,
  sameValues,
  toSaveInput,
  type PostField,
  type PostFormValues,
} from './schema'
import { SuggestionsPanel } from './SuggestionsPanel'
import { TagInput } from './TagInput'
import { firstInvalidField, usePostForm, type PostFormErrors } from './usePostForm'

type EditorView = 'write' | 'preview' | 'split'

interface StoredDraft {
  values: PostFormValues
  savedAt: number
}

function parseDraft(value: unknown): StoredDraft | null {
  if (typeof value !== 'object' || value === null) return null
  const candidate = value as Record<string, unknown>
  return isPostFormValues(candidate.values) && typeof candidate.savedAt === 'number'
    ? { values: candidate.values, savedAt: candidate.savedAt }
    : null
}

export interface ConflictHandlers {
  reload: () => Promise<PostFormValues>
  overwrite: (input: SavePostInput) => Promise<Post>
}

interface PostEditorProps {
  mode: 'create' | 'edit'
  heading: string
  initial: PostFormValues
  draftKey: string
  save: (input: SavePostInput) => Promise<Post>
  conflict?: ConflictHandlers
}

export function PostEditor({ mode, heading, initial, draftKey, save, conflict }: PostEditorProps) {
  const navigate = useNavigate()
  const form = usePostForm(initial)
  const [view, setView] = useState<EditorView>('write')
  const [focusMode, setFocusMode] = useState(false)
  const [saving, setSaving] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)
  const [conflictInput, setConflictInput] = useState<SavePostInput | null>(null)
  const [suggestions, setSuggestions] = useState<ContentSuggestions | null>(null)
  const [recovered, setRecovered] = useState<StoredDraft | null>(() => {
    const stored = readStorage(draftKey, parseDraft)
    return stored && !sameValues(stored.values, initial) ? stored : null
  })
  const leavingRef = useRef(false)
  const { values, errors } = form

  const suggest = useMutation({
    mutationFn: () => assistApi.suggest(values.title, values.content),
    onSuccess: setSuggestions,
    onError: (error) => toast.error(`Suggestions aren't available right now. ${errorMessage(error)}`),
  })

  useEffect(() => {
    if (!form.dirty || recovered) return
    const id = window.setTimeout(() => writeStorage(draftKey, { values, savedAt: Date.now() }), 800)
    return () => window.clearTimeout(id)
  }, [values, form.dirty, draftKey, recovered])

  const blocker = useBlocker(
    ({ currentLocation, nextLocation }) =>
      form.dirty && !leavingRef.current && currentLocation.pathname !== nextLocation.pathname,
  )

  useEffect(() => {
    if (!form.dirty) return
    const warn = (event: BeforeUnloadEvent) => event.preventDefault()
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [form.dirty])

  useEffect(() => {
    const root = document.documentElement
    if (focusMode) root.dataset.focusMode = 'true'
    else delete root.dataset.focusMode
    return () => {
      delete root.dataset.focusMode
    }
  }, [focusMode])

  const focusField = (field: PostField) => {
    if (field === 'content' && view === 'preview') setView('write')
    const target = field === 'status' ? `post-status-${values.status}` : `post-${field}`
    requestAnimationFrame(() => document.getElementById(target)?.focus())
  }

  const showErrors = (fieldErrors: PostFormErrors) => {
    const first = firstInvalidField(fieldErrors)
    if (first) focusField(first)
  }

  const finishSave = async (post: Post) => {
    removeStorage(draftKey)
    form.reset(values)
    leavingRef.current = true
    toast.success(post.status === 'published' ? 'Post published' : 'Draft saved')
    await navigate(`/posts/${post.slug}`)
  }

  const handleSaveError = (error: unknown, input: SavePostInput) => {
    if (isApiError(error, 400)) {
      showErrors(form.applyServerErrors(error.fieldErrors))
      setFormError(Object.keys(error.fieldErrors).length === 0 ? error.message : null)
    } else if (isApiError(error, 412) && conflict) {
      setConflictInput(input)
    } else {
      setFormError(errorMessage(error))
    }
  }

  const submit = async () => {
    if (saving) return
    setFormError(null)
    const result = form.validate()
    if ('errors' in result) {
      showErrors(result.errors)
      return
    }
    const input = toSaveInput(result.data)
    setSaving(true)
    try {
      await finishSave(await save(input))
    } catch (error) {
      handleSaveError(error, input)
    } finally {
      setSaving(false)
    }
  }

  const onShortcut = useEffectEvent((event: KeyboardEvent) => {
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 's') {
      event.preventDefault()
      void submit()
    } else if (
      event.key === 'Escape' &&
      focusMode &&
      !document.querySelector('[role="alertdialog"], [role="dialog"]')
    ) {
      setFocusMode(false)
    }
  })

  useEffect(() => {
    const listener = (event: KeyboardEvent) => onShortcut(event)
    window.addEventListener('keydown', listener)
    return () => window.removeEventListener('keydown', listener)
  }, [])

  const overwrite = async () => {
    if (!conflict || !conflictInput) return
    setSaving(true)
    try {
      await finishSave(await conflict.overwrite(conflictInput))
    } catch (error) {
      setFormError(errorMessage(error))
    } finally {
      setSaving(false)
      setConflictInput(null)
    }
  }

  const reloadLatest = async () => {
    if (!conflict) return
    try {
      const latest = await conflict.reload()
      form.reset(latest)
      removeStorage(draftKey)
      toast('Loaded the latest version')
    } catch (error) {
      setFormError(errorMessage(error))
    } finally {
      setConflictInput(null)
    }
  }

  const requestSuggestions = () => {
    if (values.content.trim().length < postRules.contentMin) {
      toast(`Write at least ${postRules.contentMin} characters of content first.`)
      focusField('content')
      return
    }
    suggest.mutate()
  }

  const submitLabel =
    values.status === 'draft'
      ? 'Save draft'
      : mode === 'edit' && initial.status === 'published'
        ? 'Save changes'
        : 'Publish'

  const handleSubmit = (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    void submit()
  }

  return (
    <form noValidate onSubmit={handleSubmit} className="flex flex-col gap-6" aria-labelledby="editor-heading">
      <div className="bg-paper/95 border-rule-strong sticky top-0 z-20 -mx-4 flex flex-wrap items-center justify-between gap-3 border-b px-4 py-3 backdrop-blur sm:-mx-6 sm:px-6">
        <div className="flex items-baseline gap-4">
          <h1 id="editor-heading" className="font-serif text-2xl font-semibold">
            {heading}
          </h1>
          <p className="text-muted hidden font-mono text-xs sm:block" aria-live="polite">
            {form.dirty ? 'Unsaved changes' : 'All changes saved'}
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Button
            variant="ghost"
            size="sm"
            className="px-2 text-sm"
            aria-pressed={focusMode}
            onClick={() => setFocusMode((current) => !current)}
          >
            {focusMode ? (
              <Minimize2 aria-hidden="true" className="size-4" />
            ) : (
              <Maximize2 aria-hidden="true" className="size-4" />
            )}
            {focusMode ? 'Exit focus' : 'Focus'}
          </Button>
          <Button variant="secondary" size="sm" onClick={requestSuggestions} disabled={suggest.isPending}>
            <Sparkles aria-hidden="true" className="size-4" />
            {suggest.isPending ? 'Suggesting…' : 'Suggest'}
          </Button>
          <Button type="submit" size="sm" disabled={saving}>
            {saving ? 'Saving…' : submitLabel}
          </Button>
        </div>
      </div>

      {recovered ? (
        <div
          role="status"
          className="border-accent bg-surface flex flex-wrap items-center justify-between gap-3 border-l-2 px-4 py-3 text-sm"
        >
          <p>
            You have unsaved changes from{' '}
            {new Date(recovered.savedAt).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' })}
            .
          </p>
          <div className="flex gap-2">
            <Button
              size="sm"
              onClick={() => {
                form.replace(recovered.values)
                setRecovered(null)
              }}
            >
              Restore changes
            </Button>
            <Button
              variant="ghost"
              size="sm"
              className="px-2"
              onClick={() => {
                removeStorage(draftKey)
                setRecovered(null)
              }}
            >
              Discard
            </Button>
          </div>
        </div>
      ) : null}

      {formError ? (
        <p role="alert" className="border-danger text-danger border-l-2 py-1 pl-3 text-sm">
          {formError}
        </p>
      ) : null}

      {suggestions ? (
        <SuggestionsPanel
          suggestions={suggestions}
          currentTags={values.tags}
          onUseTitle={(title) => form.setField('title', title)}
          onUseExcerpt={(excerpt) => form.setField('excerpt', excerpt)}
          onAddTag={(tag) => {
            const normalized = normalizeTag(tag)
            if (!values.tags.includes(normalized) && values.tags.length < postRules.maxTags) {
              form.setField('tags', [...values.tags, normalized])
            }
          }}
          onDismiss={() => setSuggestions(null)}
        />
      ) : null}

      <div
        className={cn(
          'flex flex-col gap-6',
          !focusMode && 'lg:grid lg:grid-cols-[minmax(0,1fr)_18rem] lg:gap-10',
        )}
      >
        <div className="flex min-w-0 flex-col gap-6">
          <Field
            id="post-title"
            label="Title"
            error={errors.title}
            hint={`${values.title.trim().length} of ${postRules.titleMax} characters`}
          >
            {({ id, describedBy, invalid }) => (
              <Input
                id={id}
                value={values.title}
                onChange={(event) => form.setField('title', event.target.value)}
                onBlur={() => form.blurField('title')}
                aria-describedby={describedBy}
                aria-invalid={invalid}
                maxLength={postRules.titleMax + 20}
                placeholder="A headline that says what the post is about…"
                className="h-auto py-2 font-serif text-2xl font-semibold sm:text-3xl"
              />
            )}
          </Field>

          <div className="flex flex-col gap-2">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <label htmlFor="post-content" className="text-sm font-medium">
                Content
              </label>
              <ToggleGroup.Root
                type="single"
                value={view}
                onValueChange={(next) => {
                  if (next === 'write' || next === 'preview' || next === 'split') setView(next)
                }}
                aria-label="Editor view"
                className="border-rule flex border text-xs"
              >
                {(['write', 'preview', 'split'] as const).map((option) => (
                  <ToggleGroup.Item
                    key={option}
                    value={option}
                    className={cn(
                      'data-[state=on]:bg-ink data-[state=on]:text-paper h-8 px-3 capitalize',
                      option === 'split' && 'hidden md:block',
                    )}
                  >
                    {option}
                  </ToggleGroup.Item>
                ))}
              </ToggleGroup.Root>
            </div>
            <div className={cn('grid gap-4', view === 'split' && 'md:grid-cols-2')}>
              <Textarea
                id="post-content"
                value={values.content}
                onChange={(event) => form.setField('content', event.target.value)}
                onBlur={() => form.blurField('content')}
                aria-describedby={errors.content ? 'post-content-error' : 'post-content-hint'}
                aria-invalid={Boolean(errors.content)}
                placeholder="Write in Markdown. Use ## for section headings and > for a pull quote…"
                className={cn('min-h-[28rem] resize-y font-mono text-sm', view === 'preview' && 'hidden')}
              />
              {view !== 'write' ? (
                <div
                  className="border-rule min-h-[28rem] overflow-auto border px-5 py-4"
                  aria-label="Preview"
                >
                  {values.content.trim() ? (
                    <Markdown content={values.content} />
                  ) : (
                    <p className="text-muted text-sm">Nothing to preview yet.</p>
                  )}
                </div>
              ) : null}
            </div>
            {errors.content ? (
              <p id="post-content-error" className="text-danger text-sm">
                {errors.content}
              </p>
            ) : (
              <p id="post-content-hint" className="text-muted text-xs">
                Markdown supported. {values.content.trim().length.toLocaleString('en-GB')} characters. Press
                Ctrl+S to save.
              </p>
            )}
          </div>
        </div>

        <aside className={cn('flex flex-col gap-6', focusMode && 'hidden')}>
          <fieldset className="flex flex-col gap-2">
            <legend className="mb-2 text-sm font-medium">Visibility</legend>
            {(
              [
                ['draft', 'Draft', 'Only you can see it.'],
                ['published', 'Published', 'Everyone can read it.'],
              ] as const
            ).map(([value, label, description]) => (
              <label
                key={value}
                htmlFor={`post-status-${value}`}
                className="border-rule has-[:checked]:border-ink flex cursor-pointer items-start gap-3 border px-3 py-2.5"
              >
                <input
                  id={`post-status-${value}`}
                  type="radio"
                  name="status"
                  value={value}
                  checked={values.status === value}
                  onChange={() => form.setField('status', value)}
                  className="accent-accent mt-1"
                />
                <span className="flex flex-col">
                  <span className="text-sm font-medium">{label}</span>
                  <span className="text-muted text-xs">{description}</span>
                </span>
              </label>
            ))}
          </fieldset>

          <Field
            id="post-excerpt"
            label="Excerpt"
            error={errors.excerpt}
            hint={`Optional. Leave blank to use the opening paragraph. ${values.excerpt.trim().length} of ${postRules.excerptMax}.`}
          >
            {({ id, describedBy, invalid }) => (
              <Textarea
                id={id}
                value={values.excerpt}
                onChange={(event) => form.setField('excerpt', event.target.value)}
                onBlur={() => form.blurField('excerpt')}
                aria-describedby={describedBy}
                aria-invalid={invalid}
                rows={5}
                className="font-serif"
              />
            )}
          </Field>

          <Field
            id="post-tags"
            label="Tags"
            error={errors.tags}
            hint={`Up to ${postRules.maxTags}. Press Enter after each.`}
          >
            {({ id, describedBy, invalid }) => (
              <TagInput
                id={id}
                tags={values.tags}
                onChange={(tags) => form.setField('tags', tags)}
                onBlur={() => form.blurField('tags')}
                describedBy={describedBy}
                invalid={invalid}
              />
            )}
          </Field>
        </aside>
      </div>

      <ConfirmDialog
        open={blocker.state === 'blocked'}
        onOpenChange={() => undefined}
        onCancel={() => blocker.reset?.()}
        title="Leave without saving?"
        description="Your changes stay on this device, and you can restore them the next time you open this editor."
        confirmLabel="Leave"
        cancelLabel="Keep editing"
        onConfirm={() => {
          writeStorage(draftKey, { values, savedAt: Date.now() })
          blocker.proceed?.()
        }}
      />

      <ConfirmDialog
        open={conflictInput !== null}
        onOpenChange={() => undefined}
        onCancel={() => setConflictInput(null)}
        title="This post changed while you were editing"
        description="Someone saved a newer version. Reload it to see their changes, which discards yours, or overwrite it with your version."
        confirmLabel="Overwrite with mine"
        secondaryAction={{ label: 'Reload latest', onSelect: () => void reloadLatest() }}
        onConfirm={() => void overwrite()}
      />
    </form>
  )
}
