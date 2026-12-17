import type { ComponentType } from 'react'
import { createBrowserRouter } from 'react-router'
import { RequireAuth } from '@/features/auth/RequireAuth'
import { NotFoundPage } from './NotFoundPage'
import { RootLayout } from './RootLayout'
import { RouteError } from './RouteError'

function guarded(load: () => Promise<{ default: ComponentType }>) {
  return async () => {
    const { default: Page } = await load()
    return {
      Component: () => (
        <RequireAuth>
          <Page />
        </RequireAuth>
      ),
    }
  }
}

function page(load: () => Promise<{ default: ComponentType }>) {
  return async () => ({ Component: (await load()).default })
}

export const routes = [
  {
    path: '/',
    Component: RootLayout,
    HydrateFallback: () => null,
    children: [
      {
        errorElement: <RouteError />,
        children: [
          { index: true, lazy: page(() => import('@/features/posts/HomePage')) },
          { path: 'posts/new', lazy: guarded(() => import('@/features/posts/NewPostPage')) },
          { path: 'posts/:slug', lazy: page(() => import('@/features/posts/PostPage')) },
          { path: 'posts/:id/edit', lazy: guarded(() => import('@/features/posts/EditPostPage')) },
          { path: 'me/posts', lazy: guarded(() => import('@/features/posts/MyPostsPage')) },
          { path: 'me/profile', lazy: guarded(() => import('@/features/profiles/ProfileSettingsPage')) },
          { path: 'writers/:id', lazy: page(() => import('@/features/profiles/WriterPage')) },
          { path: 'me/library', lazy: guarded(() => import('@/features/reading/LibraryPage')) },
          { path: 'login', lazy: page(() => import('@/features/auth/LoginPage')) },
          { path: 'register', lazy: page(() => import('@/features/auth/RegisterPage')) },
          { path: '*', Component: NotFoundPage },
        ],
      },
    ],
  },
]

export function createRouter() {
  return createBrowserRouter(routes)
}
