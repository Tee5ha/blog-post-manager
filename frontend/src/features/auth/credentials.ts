export const emailMaxLength = 254
const emailLocalPartMaxLength = 64
const emailPattern =
  /^[a-z0-9!#$%&'*+/=?^_`{|}~-]+(\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*@([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$/

export function isValidEmail(value: string): boolean {
  const email = value.trim().toLowerCase()
  const at = email.indexOf('@')
  return email.length <= emailMaxLength && at > 0 && at <= emailLocalPartMaxLength && emailPattern.test(email)
}

export const passwordMinLength = 12
export const passwordMaxLength = 128

export interface PasswordRequirement {
  id: string
  label: string
  met: (password: string) => boolean
}

export const passwordRequirements: PasswordRequirement[] = [
  {
    id: 'length',
    label: `${passwordMinLength} to ${passwordMaxLength} characters`,
    met: (p) => p.length >= passwordMinLength && p.length <= passwordMaxLength,
  },
  { id: 'lower', label: 'A lowercase letter', met: (p) => /\p{Ll}/u.test(p) },
  { id: 'upper', label: 'An uppercase letter', met: (p) => /\p{Lu}/u.test(p) },
  { id: 'digit', label: 'A number', met: (p) => /\p{Nd}/u.test(p) },
  { id: 'symbol', label: 'A symbol, such as ! or #', met: (p) => /[^\p{L}\p{Nd}\s]/u.test(p) },
]

export function passwordProblem(password: string): string | null {
  const missing = passwordRequirements.find((requirement) => !requirement.met(password))
  if (!missing) return null
  return missing.id === 'length'
    ? `Password must be between ${passwordMinLength} and ${passwordMaxLength} characters.`
    : `Password needs ${missing.label.charAt(0).toLowerCase()}${missing.label.slice(1)}.`
}
