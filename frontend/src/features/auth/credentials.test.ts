import { describe, expect, it } from 'vitest'
import { isValidEmail, passwordProblem } from './credentials'
import { registerSchema } from './schemas'

describe('isValidEmail', () => {
  it.each(['first.last@example.co.uk', 'first+tag@sub.example.com', ' Mixed@Example.COM '])(
    'accepts %s',
    (email) => expect(isValidEmail(email)).toBe(true),
  )

  it.each([
    'name@domain',
    'name@@example.com',
    '.name@example.com',
    'na..me@example.com',
    'name@example.c',
    'na me@example.com',
  ])('rejects %s', (email) => expect(isValidEmail(email)).toBe(false))
})

describe('passwordProblem', () => {
  it('accepts a strong password', () => {
    expect(passwordProblem('Quiet-Harbour-42')).toBeNull()
  })

  it.each([
    ['Short-1a-xy', 'between 12 and 128'],
    ['quiet-harbour-42', 'uppercase'],
    ['Quiet-Harbour-xx', 'number'],
    ['QuietHarbour42xy', 'symbol'],
  ])('explains why %s is weak', (password, reason) => {
    expect(passwordProblem(password)).toContain(reason)
  })
})

describe('registerSchema', () => {
  it('reports password problems alongside other field errors', () => {
    const result = registerSchema.safeParse({ displayName: 'A', email: 'nope', password: 'weak' })
    const fields = result.error?.issues.map((issue) => issue.path[0])
    expect(fields).toEqual(expect.arrayContaining(['displayName', 'email', 'password']))
  })
})
