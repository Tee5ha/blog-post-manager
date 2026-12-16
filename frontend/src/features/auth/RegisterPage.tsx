import { useDocumentTitle } from '@/lib/hooks'
import { useAuth } from './auth-context'
import { AuthForm } from './AuthForm'
import { PasswordChecklist } from './PasswordChecklist'
import { registerSchema } from './schemas'

export default function RegisterPage() {
  const { register } = useAuth()
  useDocumentTitle('Create an account')

  return (
    <AuthForm
      title="Create an account"
      intro="Your name appears as the byline on everything you publish."
      submitLabel="Create account"
      pendingLabel="Creating account…"
      schema={registerSchema}
      onSubmit={(values) => register(values.email, values.password, values.displayName)}
      fields={[
        { name: 'displayName', label: 'Display name', type: 'text', autoComplete: 'name' },
        { name: 'email', label: 'Email', type: 'email', autoComplete: 'email' },
        {
          name: 'password',
          label: 'Password',
          type: 'password',
          autoComplete: 'new-password',
          hint: 'Avoid your name, your email and common words.',
          assist: (value) => <PasswordChecklist password={value} />,
        },
      ]}
      footer={{ text: 'Already have an account?', linkLabel: 'Sign in', to: '/login' }}
    />
  )
}
