import { useDocumentTitle } from '@/lib/hooks'
import { useAuth } from './auth-context'
import { AuthForm } from './AuthForm'
import { loginSchema } from './schemas'

export default function LoginPage() {
  const { login } = useAuth()
  useDocumentTitle('Sign in')

  return (
    <AuthForm
      title="Sign in"
      intro="Sign in to write, edit and publish posts."
      submitLabel="Sign in"
      pendingLabel="Signing in…"
      schema={loginSchema}
      onSubmit={(values) => login(values.email, values.password)}
      fields={[
        { name: 'email', label: 'Email', type: 'email', autoComplete: 'email' },
        { name: 'password', label: 'Password', type: 'password', autoComplete: 'current-password' },
      ]}
      footer={{ text: 'New to Folio?', linkLabel: 'Create an account', to: '/register' }}
    />
  )
}
