import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Page } from '@playwright/test'
import { signIn } from './support'

test.use({ reducedMotion: 'reduce' })

async function seriousViolations(page: Page) {
  const results = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze()
  return results.violations
    .filter((violation) => violation.impact === 'serious' || violation.impact === 'critical')
    .map((violation) => `${violation.id}: ${violation.nodes.map((node) => node.target.join(' ')).join(', ')}`)
}

for (const theme of ['light', 'dark'] as const) {
  test.describe(`${theme} theme`, () => {
    test.beforeEach(async ({ page }) => {
      await page.addInitScript((value) => localStorage.setItem('editique:theme', value), theme)
    })

    test('home page has no serious accessibility violations', async ({ page }) => {
      await page.goto('/')
      await expect(page.getByRole('heading', { level: 2 }).first()).toBeVisible()
      expect(await seriousViolations(page)).toEqual([])
    })

    test('post page has no serious accessibility violations', async ({ page }) => {
      await page.goto('/posts/designing-ledgers-that-never-lose-a-cent')
      await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
      expect(await seriousViolations(page)).toEqual([])
    })

    test('editor has no serious accessibility violations, including errors', async ({ page }) => {
      await signIn(page)
      await page.goto('/posts/new')
      await page.getByRole('button', { name: 'Save draft' }).click()
      await expect(page.getByText('Title is required.')).toBeVisible()
      expect(await seriousViolations(page)).toEqual([])
    })
  })
}
