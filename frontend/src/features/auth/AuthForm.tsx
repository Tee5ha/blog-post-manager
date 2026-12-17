import type { LucideIcon } from 'lucide-react'
import { useRef, useState, type ReactNode, type SubmitEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import type { z } from 'zod'
import { Button } from '@/components/ui/button'
import { Field, Input } from '@/components/ui/field'
import { errorMessage, isApiError } from '@/lib/api/errors'
import { issuesByField, safeRedirect } from './schemas'

interface FieldSpec {
  name: string
  label: string
  type: 'text' | 'email' | 'password'
  autoComplete: string
  icon: LucideIcon
  placeholder?: string
  hint?: string
  assist?: (value: string) => ReactNode
}

interface AuthFormProps<T> {
  icon: LucideIcon
  title: string
  intro: string
  submitLabel: string
  pendingLabel: string
  fields: FieldSpec[]
  schema: z.ZodType<T>
  onSubmit: (values: T) => Promise<void>
  footer: { text: string; linkLabel: string; to: string }
}

export function AuthForm<T>({
  icon: HeaderIcon,
  title,
  intro,
  submitLabel,
  pendingLabel,
  fields,
  schema,
  onSubmit,
  footer,
}: AuthFormProps<T>) {
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [pending, setPending] = useState(false)
  const [assistValues, setAssistValues] = useState<Record<string, string>>({})
  const formRef = useRef<HTMLFormElement>(null)
  const redirectTo = safeRedirect(params.get('from'))

  const focusFirstError = (fieldErrors: Record<string, string>) => {
    const first = fields.find((field) => field.name in fieldErrors)
    if (first) formRef.current?.querySelector<HTMLInputElement>(`[name="${first.name}"]`)?.focus()
  }

  const handleSubmit = async (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    setFormError(null)
    const parsed = schema.safeParse(Object.fromEntries(new FormData(event.currentTarget)))
    if (!parsed.success) {
      const fieldErrors = issuesByField(parsed.error)
      setErrors(fieldErrors)
      focusFirstError(fieldErrors)
      return
    }

    setErrors({})
    setPending(true)
    try {
      await onSubmit(parsed.data)
      await navigate(redirectTo, { replace: true })
    } catch (error) {
      if (isApiError(error, 400)) {
        setErrors(error.fieldErrors)
        focusFirstError(error.fieldErrors)
      }
      setFormError(isApiError(error, 400) ? null : errorMessage(error))
    } finally {
      setPending(false)
    }
  }

  const footerTo = params.has('from') ? `${footer.to}?from=${encodeURIComponent(redirectTo)}` : footer.to

  return (
    <section className="mx-auto w-full max-w-md py-10 sm:py-14">
      <div className="flex flex-col items-center text-center">
        <span className="bg-ink text-paper flex size-12 items-center justify-center rounded-xl">
          <HeaderIcon aria-hidden="true" className="size-5" />
        </span>
        <h1 className="mt-5 font-serif text-3xl font-semibold tracking-tight sm:text-4xl">{title}</h1>
        <p className="text-muted mt-2">{intro}</p>
      </div>
      <div className="border-rule bg-surface mt-8 rounded-xl border p-6 sm:p-8">
        <form ref={formRef} noValidate onSubmit={handleSubmit} className="flex flex-col gap-5">
          {formError ? (
            <p role="alert" className="border-danger text-danger border-l-2 py-1 pl-3 text-sm">
              {formError}
            </p>
          ) : null}
          {fields.map(({ icon: FieldIcon, ...field }) => (
            <div key={field.name} className="flex flex-col gap-2">
              <Field label={field.label} error={errors[field.name]} hint={field.hint}>
                {({ id, describedBy, invalid }) => (
                  <div className="relative">
                    <FieldIcon
                      aria-hidden="true"
                      className="text-muted pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2"
                    />
                    <Input
                      id={id}
                      name={field.name}
                      type={field.type}
                      autoComplete={field.autoComplete}
                      placeholder={field.placeholder}
                      aria-describedby={describedBy}
                      aria-invalid={invalid}
                      spellCheck={false}
                      className="bg-paper h-11 rounded-md pl-9"
                      onChange={
                        field.assist
                          ? (event) => {
                              const { value } = event.currentTarget
                              setAssistValues((current) => ({ ...current, [field.name]: value }))
                            }
                          : undefined
                      }
                    />
                  </div>
                )}
              </Field>
              {field.assist?.(assistValues[field.name] ?? '')}
            </div>
          ))}
          <Button type="submit" disabled={pending} className="mt-1 h-11 rounded-md">
            {pending ? pendingLabel : submitLabel}
          </Button>
        </form>
        <p className="text-muted mt-6 text-center text-sm">
          {footer.text}{' '}
          <Link
            to={footerTo}
            className="text-ink hover:text-accent font-medium underline-offset-4 hover:underline"
          >
            {footer.linkLabel}
          </Link>
        </p>
      </div>
    </section>
  )
}
