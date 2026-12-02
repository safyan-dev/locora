import { useState } from 'react'
import { ArrowRight, LogIn } from 'lucide-react'
import { useLocation, useNavigate } from 'react-router-dom'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useAuth } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { FormError, TextField } from '@locora/forms'
import { BrandMark, Button, Card } from '@locora/ui'
import { routes } from '@/app/router/routes'
import { adminAppUrl } from '@/lib/apps'
import { useRouteTitle } from '@/lib/pageTitle'
import { requestDevToken } from '../api/identity.api'
import { loginSchema, type LoginValues } from '../schemas'

/**
 * Customer sign-in.
 *
 * The backend has no OIDC provider yet, so this exchanges a subject for a real JWT with the
 * customer role. Staff roles are not offered: an operator belongs in the admin app, and the
 * services enforce the same boundary, so signing them in here would only produce a storefront
 * full of 403s.
 */
export function LoginPage() {
  const { signIn } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  useRouteTitle()
  const from = (location.state as { from?: string } | null)?.from
  const [formError, setFormError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { subject: crypto.randomUUID() },
  })

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)

    try {
      const response = await requestDevToken({ subject: values.subject, roles: ['customer'] })
      signIn(response.accessToken)
      void navigate(from ?? routes.home, { replace: true })
    } catch (error) {
      setFormError(errorMessage(error, 'Could not reach the Identity service.'))
    }
  })

  return (
    <div className="flex min-h-screen items-center justify-center bg-muted/40 p-4">
      <Card className="w-full max-w-md p-6">
        <div className="mb-6 space-y-1">
          <div className="mb-3 flex size-10 items-center justify-center rounded-control bg-primary text-primary-foreground">
            <BrandMark className="size-5" />
          </div>
          <h1 className="text-xl font-semibold tracking-tight">Sign in to Locora</h1>
          <p className="text-sm text-muted-foreground">
            Shop from local restaurants, grocers and pharmacies.
          </p>
        </div>

        <form
          className="space-y-4"
          onSubmit={(event) => {
            event.preventDefault()
            void onSubmit()
          }}
          noValidate
        >
          <TextField
            id="subject"
            label="Subject identifier"
            placeholder="subject GUID"
            autoComplete="off"
            hint="The customer id the services see. Reuse the same value to keep your cart and orders."
            error={errors.subject}
            {...register('subject')}
          />

          <FormError message={formError ?? undefined} />

          <Button type="submit" className="w-full" isLoading={isSubmitting} loadingText="Signing in">
            Continue
            <ArrowRight className="size-4" aria-hidden />
          </Button>
        </form>

        <div className="mt-6 space-y-2 border-t border-border pt-4">
          <p className="text-xs text-muted-foreground">Managing a store or delivering orders?</p>

          <Button
            type="button"
            variant="outline"
            size="sm"
            className="w-full"
            onClick={() => window.location.assign(adminAppUrl)}
          >
            <LogIn className="size-4" aria-hidden />
            Go to the admin app
          </Button>
        </div>

        <p className="mt-4 text-xs text-muted-foreground">
          Development-only. A production deployment replaces this with the OIDC provider.
        </p>
      </Card>
    </div>
  )
}
