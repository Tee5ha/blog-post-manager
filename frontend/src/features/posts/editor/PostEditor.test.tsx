import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { makePost } from '@/test/fixtures'
import { api, db } from '@/test/handlers'
import { renderRoute } from '@/test/render'
import { server } from '@/test/server'

const content = 'This is a body that is long enough to pass validation.'

describe('post editor', () => {
  beforeEach(() => {
    db.signedIn = true
  })

  it('redirects visitors to sign in', async () => {
    db.signedIn = false
    const { router } = renderRoute('/posts/new')
    await waitFor(() => expect(router.state.location.pathname).toBe('/login'), { timeout: 5000 })
    expect(router.state.location.search).toBe(`?from=${encodeURIComponent('/posts/new')}`)
  })

  it('validates on submit and focuses the first invalid field', async () => {
    renderRoute('/posts/new')
    await userEvent.click(await screen.findByRole('button', { name: 'Save draft' }))

    const title = screen.getByRole('textbox', { name: 'Title' })
    expect(title).toHaveAccessibleDescription('Title is required.')
    await waitFor(() => expect(title).toHaveFocus())
    expect(screen.getByText('Content is required.')).toBeInTheDocument()
  })

  it('validates a field when it loses focus', async () => {
    renderRoute('/posts/new')
    const title = await screen.findByRole('textbox', { name: 'Title' })
    await userEvent.type(title, 'Hi')
    await userEvent.tab()
    expect(title).toHaveAttribute('aria-invalid', 'true')
    expect(screen.getByText('Title must be between 3 and 150 characters.')).toBeInTheDocument()
  })

  it('maps server validation errors onto fields', async () => {
    server.use(
      http.post(api('/posts'), () =>
        HttpResponse.json(
          { status: 400, title: 'Validation failed', errors: { title: ['That title is already taken.'] } },
          { status: 400 },
        ),
      ),
    )
    renderRoute('/posts/new')
    await userEvent.type(await screen.findByRole('textbox', { name: 'Title' }), 'Duplicate title')
    await userEvent.type(screen.getByRole('textbox', { name: 'Content' }), content)
    await userEvent.click(screen.getByRole('button', { name: 'Save draft' }))

    expect(await screen.findByText('That title is already taken.')).toBeInTheDocument()
    await waitFor(() => expect(screen.getByRole('textbox', { name: 'Title' })).toHaveFocus())
  })

  it('creates a post and opens it', async () => {
    let body: unknown
    server.use(
      http.post(api('/posts'), async ({ request }) => {
        body = await request.json()
        const post = makePost({ title: 'Fresh post', status: 'published' })
        db.posts.push(post)
        return HttpResponse.json(post, { status: 201, headers: { ETag: '"1"' } })
      }),
    )
    const { router } = renderRoute('/posts/new')
    await userEvent.type(await screen.findByRole('textbox', { name: 'Title' }), 'Fresh post')
    await userEvent.type(screen.getByRole('textbox', { name: 'Content' }), content)
    await userEvent.type(screen.getByRole('textbox', { name: 'Tags' }), 'Rates{Enter}')
    await userEvent.click(screen.getByRole('radio', { name: /Published/ }))
    await userEvent.click(screen.getByRole('button', { name: 'Publish' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/posts/fresh-post'))
    expect(body).toEqual({
      title: 'Fresh post',
      content,
      excerpt: null,
      tags: ['rates'],
      status: 'published',
    })
  })

  it('offers reload or overwrite when the post changed elsewhere', async () => {
    const post = makePost({ title: 'Shared post', status: 'draft' })
    db.posts = [post]
    const ifMatch: (string | null)[] = []
    server.use(
      http.put(api('/posts/:id'), ({ request }) => {
        ifMatch.push(request.headers.get('If-Match'))
        if (ifMatch.length === 1) {
          db.versions.set(post.id, 2)
          return HttpResponse.json({ status: 412, title: 'Precondition Failed' }, { status: 412 })
        }
        return HttpResponse.json(post, { headers: { ETag: '"3"' } })
      }),
    )
    renderRoute(`/posts/${post.id}/edit`)
    const title = await screen.findByRole('textbox', { name: 'Title' })
    await userEvent.type(title, ' updated')
    await userEvent.click(screen.getByRole('button', { name: 'Save draft' }))

    expect(await screen.findByRole('alertdialog')).toHaveTextContent(
      'This post changed while you were editing',
    )
    await userEvent.click(screen.getByRole('button', { name: 'Overwrite with mine' }))

    await waitFor(() => expect(ifMatch).toEqual(['"1"', '"2"']))
  })
})
