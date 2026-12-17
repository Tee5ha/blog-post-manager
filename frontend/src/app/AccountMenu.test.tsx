import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { db } from '@/test/handlers'
import { renderRoute } from '@/test/render'

describe('account menu', () => {
  it('shows the signed-in writer and leads to their pages and sign out', async () => {
    db.signedIn = true
    renderRoute('/')
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: /Account menu for\s?Theo Laurent/ }))

    expect(screen.getByRole('menuitem', { name: 'Edit profile' })).toBeInTheDocument()
    expect(screen.getByRole('menuitem', { name: 'Library' })).toBeInTheDocument()
    expect(screen.queryByText(/Signed in as/)).not.toBeInTheDocument()

    await user.click(screen.getByRole('menuitem', { name: 'Sign out' }))
    expect(await screen.findByRole('link', { name: 'Sign in' })).toBeInTheDocument()
  })
})
