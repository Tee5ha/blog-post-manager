import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { makePost } from '@/test/fixtures'
import { api, db } from '@/test/handlers'
import { renderRoute } from '@/test/render'
import { server } from '@/test/server'

describe('home page', () => {
  it('shows published posts with the newest as the lead story', async () => {
    db.posts = [makePost({ title: 'Rates hold steady' }), makePost({ title: 'Bond yields explained' })]
    renderRoute('/')

    expect(await screen.findByRole('heading', { level: 2, name: 'Rates hold steady' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { level: 3, name: 'Bond yields explained' })).toBeInTheDocument()
  })

  it('invites the reader to write when nothing is published', async () => {
    renderRoute('/')
    expect(await screen.findByRole('heading', { name: 'Nothing published yet' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Write the first post' })).toHaveAttribute('href', '/posts/new')
  })

  it('shows an error with a retry that recovers', async () => {
    let fail = true
    db.posts = [makePost({ title: 'Back online' })]
    server.use(
      http.get(api('/posts'), () => {
        if (!fail) return undefined
        return HttpResponse.json({ status: 500, title: 'Server error' }, { status: 500 })
      }),
    )
    renderRoute('/')

    expect(await screen.findByRole('alert')).toHaveTextContent("Posts didn't load")
    fail = false
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(await screen.findByText('Back online')).toBeInTheDocument()
  })

  it('filters by search text and offers to clear it', async () => {
    db.posts = [makePost({ title: 'Inflation notes' }), makePost({ title: 'Equity outlook' })]
    const { router } = renderRoute('/')
    await screen.findByText('Inflation notes')

    await userEvent.type(screen.getByRole('searchbox', { name: 'Search posts' }), 'zzz')
    expect(await screen.findByRole('heading', { name: 'No posts match' })).toBeInTheDocument()
    expect(router.state.location.search).toBe('?q=zzz')

    await userEvent.click(screen.getByRole('button', { name: 'Clear search and tag' }))
    await waitFor(() => expect(screen.getByText('Inflation notes')).toBeInTheDocument())
  })
})
