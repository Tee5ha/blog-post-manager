import { expect, test } from '@playwright/test'
import { fileURLToPath } from 'node:url'
import { signIn } from './support'

const output = (name: string) => fileURLToPath(new URL(`../../docs/screenshots/${name}.png`, import.meta.url))

test.use({ reducedMotion: 'reduce' })

test('front page', async ({ page }) => {
  await page.addInitScript(() => localStorage.setItem('editique:theme', 'light'))
  await page.goto('/')
  await expect(page.getByRole('heading', { level: 2 }).first()).toBeVisible()
  await page.screenshot({ path: output('home'), fullPage: false })
})

test('post view', async ({ page }) => {
  await page.addInitScript(() => localStorage.setItem('editique:theme', 'light'))
  await page.goto('/posts/designing-ledgers-that-never-lose-a-cent')
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
  await page.screenshot({ path: output('post') })
})

test('editor with validation errors', async ({ page }) => {
  await page.addInitScript(() => localStorage.setItem('editique:theme', 'light'))
  await signIn(page)
  await page.goto('/posts/new')
  await page.getByLabel('Title').fill('Hi')
  await page.getByRole('textbox', { name: 'Content' }).fill('Too short.')
  await page.getByRole('button', { name: 'Save draft' }).click()
  await expect(page.getByText('Content must be between 20 and 50000 characters.')).toBeVisible()
  await page.screenshot({ path: output('editor-validation') })
})

test('night edition', async ({ page }) => {
  await page.addInitScript(() => localStorage.setItem('editique:theme', 'dark'))
  await page.goto('/')
  await expect(page.getByRole('heading', { level: 2 }).first()).toBeVisible()
  await page.screenshot({ path: output('home-dark') })
})

test('mobile post view', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.addInitScript(() => localStorage.setItem('editique:theme', 'dark'))
  await page.goto('/posts/why-idempotency-keys-matter-in-payment-apis')
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
  await page.screenshot({ path: output('mobile-post-dark') })
})
