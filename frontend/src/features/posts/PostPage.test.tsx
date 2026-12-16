import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { makePost, otherAuthor } from '@/test/fixtures'
import { db } from '@/test/handlers'
import { renderRoute } from '@/test/render'

describe('post page', () => {
  it('renders sanitised markdown and hides actions from visitors', async () => {
    db.posts = [
      makePost({ title: 'Safe post', content: '## Heading\n\nHello <script>alert(1)</script> world' }),
    ]
    const { container } = renderRoute('/posts/safe-post')

    expect(await screen.findByRole('heading', { level: 1, name: 'Safe post' })).toBeInTheDocument()
    expect(container.querySelector('script')).toBeNull()
    expect(screen.queryByRole('link', { name: 'Edit' })).not.toBeInTheDocument()
  })

  it('shows not found for a missing post', async () => {
    renderRoute('/posts/missing')
    expect(await screen.findByRole('heading', { name: 'Page not found' })).toBeInTheDocument()
  })

  it('deletes a post and lets the author undo it', async () => {
    db.signedIn = true
    const post = makePost({ title: 'Delete me' })
    db.posts = [post]
    const { router } = renderRoute('/posts/delete-me')

    await userEvent.click(await screen.findByRole('button', { name: 'Delete' }))
    const dialog = await screen.findByRole('alertdialog')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Delete post' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/'))
    expect(db.deleted.has(post.id)).toBe(true)

    await userEvent.click(await screen.findByRole('button', { name: 'Undo' }))
    await waitFor(() => expect(db.deleted.has(post.id)).toBe(false))
    expect(await screen.findByText('Post restored')).toBeInTheDocument()
  })

  it("does not offer editing on someone else's post", async () => {
    db.signedIn = true
    db.posts = [makePost({ title: 'Not mine', author: otherAuthor })]
    renderRoute('/posts/not-mine')

    await screen.findByRole('heading', { level: 1, name: 'Not mine' })
    expect(screen.queryByRole('button', { name: 'Delete' })).not.toBeInTheDocument()
  })
})
