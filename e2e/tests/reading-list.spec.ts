import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Page } from '@playwright/test'
import { uniqueSuffix } from './support'

test.use({ reducedMotion: 'reduce' })

async function expectNoSeriousViolations(page: Page) {
  const results = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
    .analyze()
  const serious = results.violations
    .filter((v) => v.impact === 'serious' || v.impact === 'critical')
    .map((v) => v.id)
  expect(serious).toEqual([])
}

test('save a post, keep a private note, and find both in the library', async ({
  page,
}) => {
  await page.goto('/register')
  await page.getByLabel('Display name').fill('E2E Reader')
  await page.getByLabel('Email').fill(`reader-${uniqueSuffix()}@example.com`)
  await page.getByLabel('Password').fill('Correct-Horse-42')
  await page.getByRole('button', { name: 'Create account' }).click()
  await expect(page.getByRole('button', { name: /Account menu/ })).toBeVisible()

  await page
    .getByRole('link', { name: 'Why Idempotency Keys Matter in Payment APIs' })
    .first()
    .click()
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(
    'Why Idempotency Keys Matter in Payment APIs',
  )

  const save = page.getByRole('button', { name: 'Save', exact: true })
  await expect(save).toBeEnabled()
  await save.click()
  await expect(page.getByRole('button', { name: 'Saved' })).toHaveAttribute(
    'aria-pressed',
    'true',
  )

  await page
    .getByRole('textbox', { name: 'Private note on this post' })
    .fill('Use this pattern for the refunds endpoint.')
  await page.getByRole('button', { name: 'Save note' }).click()
  await expect(page.locator('#note-status')).toHaveText(/^Saved /)
  await expectNoSeriousViolations(page)

  await page.getByRole('button', { name: /Account menu/ }).click()
  await page.getByRole('menuitem', { name: 'Library' }).click()
  const saved = page
    .getByRole('main')
    .getByRole('link', { name: 'Why Idempotency Keys Matter in Payment APIs' })
  await expect(saved).toBeVisible()
  await expect(page.getByRole('link', { name: 'Has your note' })).toBeVisible()
  await expectNoSeriousViolations(page)

  await page
    .getByRole('navigation', { name: 'Library sections' })
    .getByRole('link', { name: 'Notes' })
    .click()
  await expect(
    page.getByText('Use this pattern for the refunds endpoint.'),
  ).toBeVisible()

  await page.reload()
  await expect(
    page.getByText('Use this pattern for the refunds endpoint.'),
  ).toBeVisible()
})
