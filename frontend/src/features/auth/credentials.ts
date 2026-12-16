export const emailMaxLength = 254
const emailLocalPartMaxLength = 64
const emailPattern =
  /^[a-z0-9!#$%&'*+/=?^_`{|}~-]+(\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*@([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$/

export function isValidEmail(value: string): boolean {
  const email = value.trim().toLowerCase()
  const at = email.indexOf('@')
  return email.length <= emailMaxLength && at > 0 && at <= emailLocalPartMaxLength && emailPattern.test(email)
}

export const passwordMinLength = 10
export const passwordMaxLength = 128
const maxRepeatedCharacters = 3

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

const commonWords = new Set([
  'password',
  'passw',
  'pass',
  'qwerty',
  'qwertyuiop',
  'asdfgh',
  'asdfghjkl',
  'zxcvbn',
  'letmein',
  'welcome',
  'admin',
  'administrator',
  'iloveyou',
  'monkey',
  'dragon',
  'football',
  'baseball',
  'sunshine',
  'princess',
  'master',
  'shadow',
  'superman',
  'trustno',
  'abc',
  'abcdef',
  'login',
  'starwars',
  'whatever',
  'freedom',
  'hello',
  'secret',
  'changeme',
  'default',
  'folio',
])

function hasLongRepeat(password: string): boolean {
  let run = 1
  for (let i = 1; i < password.length; i++) {
    run = password[i] === password[i - 1] ? run + 1 : 1
    if (run > maxRepeatedCharacters) return true
  }
  return false
}

function isCommon(password: string): boolean {
  const letters = password.replace(/\P{L}/gu, '').toLowerCase()
  return letters.length === 0 || commonWords.has(letters)
}

export function containsPersonalInfo(password: string, email: string, displayName: string): boolean {
  const lowered = password.toLowerCase()
  const tokens = [...displayName.split(/\s+/), email.trim().split('@')[0] ?? '']
  return tokens
    .map((token) => token.toLowerCase())
    .filter((token) => token.length >= 3)
    .some((token) => lowered.includes(token))
}

export function passwordProblem(password: string): string | null {
  const missing = passwordRequirements.find((requirement) => !requirement.met(password))
  if (missing) {
    return missing.id === 'length'
      ? `Password must be between ${passwordMinLength} and ${passwordMaxLength} characters.`
      : `Password needs ${missing.label.charAt(0).toLowerCase()}${missing.label.slice(1)}.`
  }
  if (hasLongRepeat(password)) {
    return `Password must not repeat a character more than ${maxRepeatedCharacters} times in a row.`
  }
  if (isCommon(password)) return 'This password is too easy to guess. Try a phrase only you would know.'
  return null
}
