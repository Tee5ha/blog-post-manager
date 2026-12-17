import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { makePost, otherAuthor, writer } from '@/test/fixtures'
import { db } from '@/test/handlers'
import { renderRoute } from '@/test/render'

describe('writer profiles', () => {
  it('shows a writer with their bio and only their published posts', async () => {
    db.posts = [
      makePost({ title: 'Mine and public' }),
      makePost({ title: 'Mine but draft', status: 'draft' }),
      makePost({ title: 'Someone else', author: otherAuthor }),
    ]
    renderRoute(`/writers/${writer.id}`)

    expect(await screen.findByRole('heading', { level: 1, name: 'Theo Laurent' })).toBeInTheDocument()
    expect(screen.getByText('Engineer on ledgers and payment APIs.')).toBeInTheDocument()
    expect(await screen.findByRole('link', { name: 'Mine and public' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Mine but draft' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Someone else' })).not.toBeInTheDocument()
    expect(screen.getByText('1 published post')).toBeInTheDocument()
  })

  it('links bylines to the writer page', async () => {
    db.posts = [makePost({ title: 'Byline post', author: otherAuthor })]
    renderRoute('/posts/byline-post')

    const byline = await screen.findByRole('link', { name: 'Amara Mensah' })
    expect(byline).toHaveAttribute('href', `/writers/${otherAuthor.id}`)
  })

  it('shows not found for an unknown writer', async () => {
    renderRoute('/writers/0193f000-0000-7000-8000-00000000ffff')
    expect(await screen.findByRole('heading', { name: 'Page not found' })).toBeInTheDocument()
  })

  it('lets a signed-in writer edit their name and bio', async () => {
    db.signedIn = true
    renderRoute('/me/profile')

    const name = await screen.findByRole('textbox', { name: 'Display name' })
    await userEvent.clear(name)
    await userEvent.type(name, 'Theo L.')
    const bio = screen.getByRole('textbox', { name: 'Bio' })
    await userEvent.clear(bio)
    await userEvent.type(bio, 'Writes about settlement.')
    await userEvent.click(screen.getByRole('button', { name: 'Save profile' }))

    await waitFor(() =>
      expect(db.profile).toEqual({ displayName: 'Theo L.', bio: 'Writes about settlement.' }),
    )
    expect(await screen.findByText('Profile saved')).toBeInTheDocument()
  })

  it('validates the display name before saving', async () => {
    db.signedIn = true
    renderRoute('/me/profile')

    const name = await screen.findByRole('textbox', { name: 'Display name' })
    await userEvent.clear(name)
    await userEvent.type(name, 'T')
    await userEvent.click(screen.getByRole('button', { name: 'Save profile' }))

    expect(await screen.findByText('Display name must be between 2 and 60 characters.')).toBeInTheDocument()
    expect(db.profile.displayName).toBe('Theo Laurent')
  })
})
