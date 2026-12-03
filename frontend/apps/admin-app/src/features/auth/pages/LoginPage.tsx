import { useState } from 'react'
import { ArrowRight, ShoppingBag } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Roles, useAuth } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { FormError, TextField } from '@locora/forms'
import { BrandMark, Button, Card } from '@locora/ui'
import { routes } from '@/app/router/routes'
import { useRouteTitle } from '@/lib/pageTitle'
import { loginWithCredentials } from '@/lib/http'
import { adminLoginSchema, type AdminLoginValues } from '../schemas'

/**
 * Operations sign-in.
 *
 * Credentials are verified by the Identity service; the role comes from the account, and
 * the services enforce it, so staff sign in with their own accounts and land on their desk.
 */
export function LoginPage() {
  useRouteTitle()
  const { signIn, signOut } = useAuth()
  const navigate = useNavigate()
  const [formError, setFormError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<AdminLoginValues>({
    resolver: zodResolver(adminLoginSchema),
    defaultValues: { email: '', password: '' },
  })

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)

    try {
      const response = await loginWithCredentials(values)

      // The console is staff-only: a customer account signing in here is signed straight
      // back out with a pointer to the storefront app.
      const isStaff = response.roles.some((role) => role !== Roles.Customer)
      if (!isStaff) {
        signOut()
        setFormError('This console is for Locora staff. Customer accounts sign in from the storefront app.')
        return
      }

      signIn(response.accessToken)
      // Land each role on its own desk: couriers on their deliveries, staff on the overview.
      void navigate(response.roles.includes(Roles.Courier) ? routes.courier : routes.dashboard, {
        replace: true,
      })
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
          <h1 className="text-xl font-semibold tracking-tight">Locora Admin</h1>
          <p className="text-sm text-muted-foreground">
            Operations console for merchants and couriers.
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
            id="email"
            type="email"
            label="Email"
            placeholder="you@locora.dev"
            autoComplete="email"
            error={errors.email}
            {...register('email')}
          />

          <TextField
            id="password"
            type="password"
            label="Password"
            placeholder="••••••••"
            autoComplete="current-password"
            error={errors.password}
            {...register('password')}
          />

          <FormError message={formError ?? undefined} />

          <Button type="submit" className="w-full" isLoading={isSubmitting} loadingText="Signing in">
            Sign in
            <ArrowRight className="size-4" aria-hidden />
          </Button>
        </form>

        <div className="mt-6 space-y-2 border-t border-border pt-4">
          <p className="text-xs text-muted-foreground">Shopping instead?</p>

          <Button
            type="button"
            variant="outline"
            size="sm"
            className="w-full"
            onClick={() => window.location.assign(String(import.meta.env.VITE_CUSTOMER_APP_URL ?? 'http://localhost:5173'))}
          >
            <ShoppingBag className="size-4" aria-hidden />
            Go to the customer app
          </Button>
        </div>
      </Card>
    </div>
  )
}
