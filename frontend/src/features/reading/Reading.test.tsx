import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { makePost } from '@/test/fixtures'
import { db } from '@/test/handlers'
import { renderRoute } from '@/test/render'

describe('reading list', () => {
  it('invites visitors to sign in before saving or taking notes', async () => {
    db.posts = [makePost({ title: 'Public post' })]
    renderRoute('/posts/public-post')

    await screen.findByRole('heading', { level: 1, name: 'Public post' })
    expect(screen.getByRole('link', { name: 'Save' })).toHaveAttribute(
      'href',
      '/login?from=%2Fposts%2Fpublic-post',
    )
    expect(screen.queryByRole('textbox', { name: 'Private note on this post' })).not.toBeInTheDocument()
  })

  it('saves and unsaves a post', async () => {
    db.signedIn = true
    const post = makePost({ title: 'Keep me' })
    db.posts = [post]
    renderRoute('/posts/keep-me')

    const save = await screen.findByRole('button', { name: 'Save' })
    await waitFor(() => expect(save).toBeEnabled())
    await userEvent.click(save)

    await waitFor(() => expect(db.bookmarks.has(post.id)).toBe(true))
    const saved = await screen.findByRole('button', { name: 'Saved' })
    expect(saved).toHaveAttribute('aria-pressed', 'true')

    await userEvent.click(saved)
    await waitFor(() => expect(db.bookmarks.has(post.id)).toBe(false))
  })

  it('keeps a private note and can delete it', async () => {
    db.signedIn = true
    const post = makePost({ title: 'Noted post' })
    db.posts = [post]
    renderRoute('/posts/noted-post')

    const note = await screen.findByRole('textbox', { name: 'Private note on this post' })
    await userEvent.type(note, 'Convincing on settlement risk.')
    await userEvent.click(screen.getByRole('button', { name: 'Save note' }))

    await waitFor(() => expect(db.notes.get(post.id)?.body).toBe('Convincing on settlement risk.'))
    expect(await screen.findByText(/^Saved /)).toBeInTheDocument()
    expect(screen.getByText('Note saved')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Delete note' }))
    await waitFor(() => expect(db.notes.has(post.id)).toBe(false))
    expect(note).toHaveValue('')
  })

  it('lists saved posts and notes in the library', async () => {
    db.signedIn = true
    const saved = makePost({ title: 'Saved story' })
    const noted = makePost({
      id: '0193f000-0000-7000-8000-0000000000aa',
      slug: 'noted-story',
      title: 'Noted story',
    })
    db.posts = [saved, noted]
    db.bookmarks.set(saved.id, '2026-12-01T09:00:00Z')
    db.notes.set(noted.id, {
      postId: noted.id,
      body: 'Remember the part about float.',
      createdAt: '2026-12-01T09:00:00Z',
      updatedAt: '2026-12-01T09:00:00Z',
    })
    renderRoute('/me/library')

    expect(await screen.findByRole('link', { name: 'Saved story' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Noted story' })).not.toBeInTheDocument()

    await userEvent.click(
      within(screen.getByRole('navigation', { name: 'Library sections' })).getByRole('link', {
        name: 'Notes',
      }),
    )
    expect(await screen.findByText('Remember the part about float.')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Noted story' })).toBeInTheDocument()
  })

  it('removes a post from the saved list', async () => {
    db.signedIn = true
    const post = makePost({ title: 'Remove me' })
    db.posts = [post]
    db.bookmarks.set(post.id, '2026-12-01T09:00:00Z')
    renderRoute('/me/library')

    await userEvent.click(await screen.findByRole('button', { name: 'Remove' }))

    await waitFor(() => expect(db.bookmarks.has(post.id)).toBe(false))
    expect(await screen.findByText('Nothing saved yet')).toBeInTheDocument()
  })
})
