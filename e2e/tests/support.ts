import { expect, type Page } from '@playwright/test'

export const demoWriter = { email: 'writer@example.com', password: 'Ledger#Demo2026' }

export async function signIn(page: Page, user = demoWriter) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(user.email)
  await page.getByLabel('Password').fill(user.password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('button', { name: /Sign out/ })).toBeVisible()
}

export function uniqueSuffix(): string {
  return `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`
}
