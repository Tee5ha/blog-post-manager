import { http, HttpResponse } from 'msw'
import { authFor } from '@/test/fixtures'
import { api } from '@/test/handlers'
import { server } from '@/test/server'
import { request } from './client'
import { ApiError } from './errors'
import { session } from './session'

describe('api client', () => {
  afterEach(() => session.set(null))

  it('refreshes the session once after a 401 and retries', async () => {
    session.set({ ...authFor(), accessToken: 'expired' })
    const seen: (string | null)[] = []
    server.use(
      http.get(api('/auth/me'), ({ request: req }) => {
        seen.push(req.headers.get('Authorization'))
        return seen.length === 1 ? new HttpResponse(null, { status: 401 }) : HttpResponse.json(authFor().user)
      }),
      http.post(api('/auth/refresh'), () => HttpResponse.json({ ...authFor(), accessToken: 'fresh' })),
    )

    const result = await request('/v1/auth/me')
    expect(result.data).toEqual(authFor().user)
    expect(seen).toEqual(['Bearer expired', 'Bearer fresh'])
  })

  it('throws problem details as ApiError', async () => {
    server.use(
      http.get(api('/posts/x'), () =>
        HttpResponse.json({ status: 404, title: 'Not Found', detail: 'Gone.' }, { status: 404 }),
      ),
    )
    await expect(request('/v1/posts/x')).rejects.toSatisfy(
      (error) => error instanceof ApiError && error.message === 'Gone.',
    )
  })
})
