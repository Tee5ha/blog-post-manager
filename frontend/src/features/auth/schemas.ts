import { z } from 'zod'
import { containsPersonalInfo, emailMaxLength, isValidEmail, passwordProblem } from './credentials'

const emailField = z
  .string()
  .trim()
  .min(1, 'Email is required.')
  .max(emailMaxLength, `Email must be at most ${emailMaxLength} characters.`)
  .refine(isValidEmail, 'Enter a valid email address, like name@example.com.')

export const loginSchema = z.object({
  email: emailField,
  password: z.string().min(1, 'Password is required.'),
})

const registerFields = z.object({
  displayName: z
    .string()
    .trim()
    .min(2, 'Display name must be between 2 and 60 characters.')
    .max(60, 'Display name must be between 2 and 60 characters.'),
  email: emailField,
  password: z.string().superRefine((password, ctx) => {
    const problem = passwordProblem(password)
    if (problem) ctx.addIssue({ code: 'custom', message: problem })
  }),
})

export const registerSchema = registerFields.refine(
  (values) => !containsPersonalInfo(values.password, values.email, values.displayName),
  {
    path: ['password'],
    error: 'Password must not contain your name or the start of your email address.',
    when: (payload) => payload.issues.every((issue) => issue.path?.[0] !== 'password'),
  },
)

export type LoginValues = z.infer<typeof loginSchema>
export type RegisterValues = z.infer<typeof registerSchema>

export function safeRedirect(from: string | null): string {
  return from?.startsWith('/') && !from.startsWith('//') ? from : '/'
}

export function issuesByField(error: z.ZodError): Record<string, string> {
  const result: Record<string, string> = {}
  for (const issue of error.issues) {
    const key = String(issue.path[0] ?? 'form')
    result[key] ??= issue.message
  }
  return result
}
