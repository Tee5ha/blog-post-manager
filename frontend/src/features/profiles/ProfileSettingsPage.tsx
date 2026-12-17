import { useState, type SubmitEvent } from 'react'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { Field, Input, Textarea } from '@/components/ui/field'
import { errorMessage, isApiError } from '@/lib/api/errors'
import type { User } from '@/lib/api/types'
import { useDocumentTitle } from '@/lib/hooks'
import { useAuth } from '../auth/auth-context'
import { useUpdateProfile } from './queries'

export const bioMaxLength = 300
const displayNameMin = 2
const displayNameMax = 60

export default function ProfileSettingsPage() {
  const { user } = useAuth()
  useDocumentTitle('Your profile')
  if (!user) return null
  return <ProfileForm key={user.id} user={user} />
}

function ProfileForm({ user }: { user: User }) {
  const [displayName, setDisplayName] = useState(user.displayName)
  const [bio, setBio] = useState(user.bio ?? '')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const update = useUpdateProfile()
  const dirty = displayName.trim() !== user.displayName || bio.trim() !== (user.bio ?? '')

  const handleSubmit = (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const name = displayName.trim()
    const nextErrors: Record<string, string> = {}
    if (name.length < displayNameMin || name.length > displayNameMax) {
      nextErrors.displayName = `Display name must be between ${displayNameMin} and ${displayNameMax} characters.`
    }
    if (bio.trim().length > bioMaxLength) nextErrors.bio = `Bio must be at most ${bioMaxLength} characters.`
    setErrors(nextErrors)
    if (Object.keys(nextErrors).length > 0) return

    update.mutate(
      { displayName: name, bio: bio.trim() || null },
      {
        onSuccess: () => toast.success('Profile saved'),
        onError: (error) => {
          if (isApiError(error, 400)) setErrors(error.fieldErrors)
          else toast.error(errorMessage(error))
        },
      },
    )
  }

  return (
    <section aria-labelledby="profile-heading" className="mx-auto flex w-full max-w-xl flex-col gap-8">
      <div className="border-rule-strong border-b pb-5">
        <h1 id="profile-heading" className="font-serif text-4xl font-semibold tracking-tight">
          Your profile
        </h1>
        <p className="text-muted mt-1">
          Readers see this on your{' '}
          <Link
            to={`/writers/${user.id}`}
            className="text-ink hover:text-accent underline underline-offset-4"
          >
            public page
          </Link>{' '}
          and next to your posts.
        </p>
      </div>

      <form noValidate onSubmit={handleSubmit} className="flex flex-col gap-6">
        <Field label="Display name" error={errors.displayName} hint="Shown as the byline on your posts.">
          {({ id, describedBy, invalid }) => (
            <Input
              id={id}
              name="displayName"
              autoComplete="name"
              value={displayName}
              maxLength={displayNameMax}
              onChange={(event) => setDisplayName(event.currentTarget.value)}
              aria-describedby={describedBy}
              aria-invalid={invalid}
            />
          )}
        </Field>
        <Field
          label="Bio"
          error={errors.bio}
          hint={`${bio.length}/${bioMaxLength}. A sentence or two about what you write.`}
        >
          {({ id, describedBy, invalid }) => (
            <Textarea
              id={id}
              name="bio"
              rows={4}
              value={bio}
              maxLength={bioMaxLength}
              placeholder="What do you write about?…"
              onChange={(event) => setBio(event.currentTarget.value)}
              aria-describedby={describedBy}
              aria-invalid={invalid}
            />
          )}
        </Field>
        <div className="flex flex-wrap items-center gap-3">
          <Button type="submit" disabled={!dirty || update.isPending}>
            {update.isPending ? 'Saving…' : 'Save profile'}
          </Button>
          <Link to={`/writers/${user.id}`} className="text-muted hover:text-ink text-sm">
            View public page
          </Link>
        </div>
      </form>
      <p className="text-muted border-rule border-t pt-4 text-sm">
        Signed in as <span className="text-ink">{user.email}</span>
      </p>
    </section>
  )
}
