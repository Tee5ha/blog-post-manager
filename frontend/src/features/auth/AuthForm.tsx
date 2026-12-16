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
  hint?: string
  assist?: (value: string) => ReactNode
}

interface AuthFormProps<T> {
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
    <section className="mx-auto w-full max-w-md py-10 sm:py-16">
      <h1 className="font-serif text-4xl font-semibold tracking-tight">{title}</h1>
      <p className="text-muted mt-2">{intro}</p>
      <form
        ref={formRef}
        noValidate
        onSubmit={handleSubmit}
        className="border-rule-strong mt-8 flex flex-col gap-5 border-t pt-6"
      >
        {formError ? (
          <p role="alert" className="border-danger text-danger border-l-2 py-1 pl-3 text-sm">
            {formError}
          </p>
        ) : null}
        {fields.map((field) => (
          <div key={field.name} className="flex flex-col gap-2">
            <Field label={field.label} error={errors[field.name]} hint={field.hint}>
              {({ id, describedBy, invalid }) => (
                <Input
                  id={id}
                  name={field.name}
                  type={field.type}
                  autoComplete={field.autoComplete}
                  aria-describedby={describedBy}
                  aria-invalid={invalid}
                  spellCheck={false}
                  onChange={
                    field.assist
                      ? (event) => {
                          const { value } = event.currentTarget
                          setAssistValues((current) => ({ ...current, [field.name]: value }))
                        }
                      : undefined
                  }
                />
              )}
            </Field>
            {field.assist?.(assistValues[field.name] ?? '')}
          </div>
        ))}
        <Button type="submit" disabled={pending} className="mt-2">
          {pending ? pendingLabel : submitLabel}
        </Button>
      </form>
      <p className="text-muted mt-6 text-sm">
        {footer.text}{' '}
        <Link to={footerTo} className="text-ink hover:text-accent underline underline-offset-4">
          {footer.linkLabel}
        </Link>
      </p>
    </section>
  )
}
