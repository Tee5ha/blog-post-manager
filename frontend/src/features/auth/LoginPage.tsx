import { LogIn, Lock, Mail } from 'lucide-react'
import { useDocumentTitle } from '@/lib/hooks'
import { useAuth } from './auth-context'
import { AuthForm } from './AuthForm'
import { loginSchema } from './schemas'

export default function LoginPage() {
  const { login } = useAuth()
  useDocumentTitle('Sign in')

  return (
    <AuthForm
      icon={LogIn}
      title="Welcome back"
      intro="Sign in to your account"
      submitLabel="Sign in"
      pendingLabel="Signing in…"
      schema={loginSchema}
      onSubmit={(values) => login(values.email, values.password)}
      fields={[
        {
          name: 'email',
          label: 'Email',
          type: 'email',
          autoComplete: 'email',
          icon: Mail,
          placeholder: 'you@example.com',
        },
        {
          name: 'password',
          label: 'Password',
          type: 'password',
          autoComplete: 'current-password',
          icon: Lock,
        },
      ]}
      footer={{ text: 'Don’t have an account?', linkLabel: 'Create one', to: '/register' }}
    />
  )
}
