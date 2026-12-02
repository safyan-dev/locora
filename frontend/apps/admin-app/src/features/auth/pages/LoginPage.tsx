import { useState } from 'react'
import { ArrowRight, ShieldCheck } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { roleOptions, Roles, useAuth } from '@locora/auth'
import {
  Button,
  Card,
  Input,
  Label,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@locora/ui'
import { routes } from '@/app/router/routes'
import { requestDevToken } from '@/lib/http'

/** Development sign-in against the Identity service's dev token endpoint. */
export function LoginPage() {
  const { signIn } = useAuth()
  const navigate = useNavigate()

  const [subject, setSubject] = useState<string>(crypto.randomUUID())
  const [role, setRole] = useState<string>(Roles.Merchant)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const submit = async () => {
    const trimmed = subject.trim()

    if (!trimmed) {
      setError('A subject identifier is required.')
      return
    }

    setIsSubmitting(true)
    setError(null)

    try {
      const response = await requestDevToken({ subject: trimmed, roles: [role] })
      signIn(response.accessToken)
      void navigate(routes.dashboard)
    } catch {
      setError('Could not reach the Identity service. Is the backend running in Development?')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-muted/40 p-4">
      <Card className="w-full max-w-md p-6">
        <div className="mb-6 space-y-1">
          <div className="mb-3 flex size-10 items-center justify-center rounded-lg bg-primary/10 text-primary">
            <ShieldCheck className="size-5" />
          </div>
          <h1 className="text-xl font-semibold tracking-tight">Locora Admin</h1>
          <p className="text-sm text-muted-foreground">
            Sign in with the Identity service&apos;s development token endpoint.
          </p>
        </div>

        <form
          className="space-y-4"
          onSubmit={(event) => {
            event.preventDefault()
            void submit()
          }}
        >
          <div className="space-y-1.5">
            <Label htmlFor="subject">Subject identifier</Label>
            <Input
              id="subject"
              value={subject}
              onChange={(event) => setSubject(event.target.value)}
              placeholder="subject GUID"
              autoComplete="off"
            />
          </div>

          <div className="space-y-1.5">
            <Label htmlFor="role">Role</Label>
            <Select value={role} onValueChange={setRole}>
              <SelectTrigger id="role">
                <SelectValue placeholder="Choose a role" />
              </SelectTrigger>
              <SelectContent>
                {roleOptions.map((option) => (
                  <SelectItem key={option.value} value={option.value}>
                    {option.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
            <p className="text-xs text-muted-foreground">
              Merchant controls merchant data. Courier controls deliveries.
            </p>
          </div>

          {error ? (
            <p className="rounded-md bg-destructive/10 px-3 py-2 text-sm text-destructive" role="alert">
              {error}
            </p>
          ) : null}

          <Button type="submit" className="w-full" disabled={isSubmitting}>
            {isSubmitting ? 'Signing in…' : 'Continue'}
            <ArrowRight className="size-4" />
          </Button>
        </form>
      </Card>
    </div>
  )
}
