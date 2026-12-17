import { expect, test } from '@playwright/test'
import { deleteOwnPosts, uniqueSuffix } from './support'

test.describe('as a new writer', () => {
  test.afterEach(async ({ page }) => {
    await deleteOwnPosts(page)
  })

  test('register, write, read, edit, delete and undo a post', async ({ page }) => {
    const suffix = uniqueSuffix()
    const title = `Notes on settlement ${suffix}`

    await page.goto('/register')
    await page.getByLabel('Display name').fill('E2E Writer')
    await page.getByLabel('Email').fill(`e2e-${suffix}@example.com`)
    await page.getByLabel('Password').fill('Correct-Horse-42')
    await page.getByRole('button', { name: 'Create account' }).click()
    await expect(page.getByRole('button', { name: /Account menu/ })).toBeVisible()

    await page.getByRole('link', { name: 'Write' }).click()
    await page.getByLabel('Title').fill(title)
    await page
      .getByRole('textbox', { name: 'Content' })
      .fill('## Why it matters\n\nSettlement is when money actually moves between banks.\n\n> Cash is a fact.')
    await page.getByLabel('Tags').fill('payments')
    await page.getByLabel('Tags').press('Enter')
    await page.getByLabel(/Published/).check()
    await page.getByRole('button', { name: 'Publish' }).click()

    await expect(page.getByRole('heading', { level: 1, name: title })).toBeVisible()
    await expect(page.getByRole('blockquote')).toContainText('Cash is a fact.')

    await page.getByRole('link', { name: 'Edit', exact: true }).click()
    const editedTitle = `${title} revised`
    await page.getByLabel('Title').fill(editedTitle)
    await page.getByRole('button', { name: 'Save changes' }).click()
    await expect(page.getByRole('heading', { level: 1, name: editedTitle })).toBeVisible()
    const postUrl = page.url()

    await page.getByRole('button', { name: 'Delete' }).click()
    await page.getByRole('alertdialog').getByRole('button', { name: 'Delete post' }).click()
    await expect(page).toHaveURL(/\/$/)
    await expect(page.getByRole('link', { name: editedTitle })).toHaveCount(0)

    await page.getByRole('button', { name: 'Undo' }).click()
    await expect(page.getByText('Post restored')).toBeVisible()
    await page.goto(postUrl)
    await expect(page.getByRole('heading', { level: 1, name: editedTitle })).toBeVisible()

    await page.getByRole('button', { name: 'Delete' }).click()
    await page.getByRole('alertdialog').getByRole('button', { name: 'Delete post' }).click()
    await expect(page).toHaveURL(/\/$/)
  })
})

test('protected pages send visitors to sign in and back', async ({ page }) => {
  await page.goto('/me/posts')
  await expect(page).toHaveURL(/\/login\?from=%2Fme%2Fposts/)
  await page.getByLabel('Email').fill('writer@example.com')
  await page.getByLabel('Password').fill('Writer#Demo2026')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('heading', { name: 'My posts' })).toBeVisible()
})
