import { expect, type Page } from '@playwright/test'

export const demoWriter = { email: 'writer@example.com', password: 'Writer#Demo2026' }

export async function signIn(page: Page, user = demoWriter) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(user.email)
  await page.getByLabel('Password').fill(user.password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('button', { name: /Account menu/ })).toBeVisible()
}

export function uniqueSuffix(): string {
  return `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`
}

export async function deleteOwnPosts(page: Page) {
  const refresh = await page.request.post('/api/v1/auth/refresh')
  if (!refresh.ok()) return
  const { accessToken } = (await refresh.json()) as { accessToken: string }
  const headers = { Authorization: `Bearer ${accessToken}` }
  const list = await page.request.get('/api/v1/posts?author=me&pageSize=50', { headers })
  const { items } = (await list.json()) as { items: { id: string }[] }
  for (const post of items) {
    await page.request.delete(`/api/v1/posts/${post.id}`, { headers })
  }
}
