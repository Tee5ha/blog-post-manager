import { useCallback, useMemo, useReducer } from 'react'
import type { z } from 'zod'
import { postFields, postFormSchema, sameValues, type PostField, type PostFormValues } from './schema'

export type PostFormErrors = Partial<Record<PostField, string>>

interface FormState {
  baseline: PostFormValues
  values: PostFormValues
  errors: PostFormErrors
  submitted: boolean
}

type FormAction =
  | { type: 'change'; field: PostField; value: PostFormValues[PostField] }
  | { type: 'blur'; field: PostField }
  | { type: 'validated'; errors: PostFormErrors }
  | { type: 'serverErrors'; errors: PostFormErrors }
  | { type: 'reset'; values: PostFormValues }
  | { type: 'replace'; values: PostFormValues }

function validateField(values: PostFormValues, field: PostField): string | undefined {
  const result = postFormSchema.shape[field].safeParse(values[field])
  return result.success ? undefined : result.error.issues[0]?.message
}

export function validatePost(
  values: PostFormValues,
): { data: z.infer<typeof postFormSchema> } | { errors: PostFormErrors } {
  const result = postFormSchema.safeParse(values)
  if (result.success) return { data: result.data }
  const errors: PostFormErrors = {}
  for (const issue of result.error.issues) {
    const field = issue.path[0] as PostField | undefined
    if (field && !errors[field]) errors[field] = issue.message
  }
  return { errors }
}

function withFieldError(
  errors: PostFormErrors,
  field: PostField,
  message: string | undefined,
): PostFormErrors {
  if (errors[field] === message) return errors
  if (message) return { ...errors, [field]: message }
  return Object.fromEntries(Object.entries(errors).filter(([key]) => key !== field))
}

export function postFormReducer(state: FormState, action: FormAction): FormState {
  switch (action.type) {
    case 'change': {
      const values = { ...state.values, [action.field]: action.value }
      const shouldValidate = state.submitted || state.errors[action.field] !== undefined
      const errors = shouldValidate
        ? withFieldError(state.errors, action.field, validateField(values, action.field))
        : state.errors
      return { ...state, values, errors }
    }
    case 'blur':
      return {
        ...state,
        errors: withFieldError(state.errors, action.field, validateField(state.values, action.field)),
      }
    case 'validated':
      return { ...state, errors: action.errors, submitted: true }
    case 'serverErrors':
      return { ...state, errors: { ...state.errors, ...action.errors } }
    case 'reset':
      return { baseline: action.values, values: action.values, errors: {}, submitted: false }
    case 'replace':
      return { ...state, values: action.values, errors: {} }
  }
}

export function usePostForm(initial: PostFormValues) {
  const [state, dispatch] = useReducer(postFormReducer, {
    baseline: initial,
    values: initial,
    errors: {},
    submitted: false,
  })

  const setField = useCallback(
    <K extends PostField>(field: K, value: PostFormValues[K]) => dispatch({ type: 'change', field, value }),
    [],
  )
  const blurField = useCallback((field: PostField) => dispatch({ type: 'blur', field }), [])
  const reset = useCallback((values: PostFormValues) => dispatch({ type: 'reset', values }), [])
  const replace = useCallback((values: PostFormValues) => dispatch({ type: 'replace', values }), [])

  const validate = useCallback(() => {
    const result = validatePost(state.values)
    dispatch({ type: 'validated', errors: 'errors' in result ? result.errors : {} })
    return result
  }, [state.values])

  const applyServerErrors = useCallback((fieldErrors: Record<string, string>) => {
    const errors: PostFormErrors = {}
    for (const field of postFields) {
      const message = fieldErrors[field]
      if (message) errors[field] = message
    }
    dispatch({ type: 'serverErrors', errors })
    return errors
  }, [])

  const dirty = useMemo(() => !sameValues(state.baseline, state.values), [state.baseline, state.values])

  return { ...state, dirty, setField, blurField, validate, applyServerErrors, reset, replace }
}

export function firstInvalidField(errors: PostFormErrors): PostField | undefined {
  return postFields.find((field) => errors[field] !== undefined)
}
