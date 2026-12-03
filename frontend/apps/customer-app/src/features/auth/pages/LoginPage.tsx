import { useState } from 'react'
import { ArrowRight, LogIn, UserPlus } from 'lucide-react'
import { useLocation, useNavigate } from 'react-router-dom'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useAuth } from '@locora/auth'
import { errorMessage, isApiRequestError } from '@locora/api-client'
import { applyServerErrors, FormError, TextField } from '@locora/forms'
import { BrandMark, Button, Card, Tabs, TabsList, TabsTrigger } from '@locora/ui'
import { cn } from '@locora/utils'
import { routes } from '@/app/router/routes'
import { adminAppUrl } from '@/lib/apps'
import { useRouteTitle } from '@/lib/pageTitle'
import { loginWithCredentials, registerAccount } from '../api/identity.api'
import { loginSchema, signupSchema, type LoginValues, type SignupValues } from '../schemas'

/**
 * Customer sign-in and sign-up.
 *
 * Credentials are verified by the Identity service; every account created here is a customer.
 * Staff roles are not offered: an operator belongs in the admin app, and the services enforce
 * the same boundary, so signing them in here would only produce a storefront full of 403s.
 */
export function LoginPage() {
  const { signIn } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  useRouteTitle()
  const from = (location.state as { from?: string } | null)?.from
  const [mode, setMode] = useState<'signin' | 'signup'>('signin')
  const [formError, setFormError] = useState<string | null>(null)

  const afterAuth = (accessToken: string) => {
    signIn(accessToken)
    void navigate(from ?? routes.home, { replace: true })
  }

  const loginForm = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  })

  const signupForm = useForm<SignupValues>({
    resolver: zodResolver(signupSchema),
    defaultValues: { displayName: '', email: '', password: '' },
  })

  const onLogin = loginForm.handleSubmit(async (values) => {
    setFormError(null)

    try {
      const response = await loginWithCredentials(values)
      afterAuth(response.accessToken)
    } catch (error) {
      setFormError(errorMessage(error, 'Could not reach the Identity service.'))
    }
  })

  const onSignup = signupForm.handleSubmit(async (values) => {
    setFormError(null)

    try {
      const response = await registerAccount({
        email: values.email,
        password: values.password,
        ...(values.displayName ? { displayName: values.displayName } : {}),
      })
      afterAuth(response.accessToken)
    } catch (error) {
      // Field errors (e.g. password rules) land on the inputs; everything else on the form.
      const details = isApiRequestError(error) ? error.details : undefined

      if (!applyServerErrors(details, signupForm.setError)) {
        setFormError(errorMessage(error, 'Could not reach the Identity service.'))
      }
    }
  })

  return (
    <div className="flex min-h-screen items-center justify-center bg-muted/40 p-4">
      <Card className="w-full max-w-md p-6">
        <div className="mb-6 space-y-1">
          <div className="mb-3 flex size-10 items-center justify-center rounded-control bg-primary text-primary-foreground">
            <BrandMark className="size-5" />
          </div>
          <h1 className="text-xl font-semibold tracking-tight">Welcome to Locora</h1>
          <p className="text-sm text-muted-foreground">Your local favourites, delivered.</p>
        </div>

        <Tabs value={mode} onValueChange={(value) => {
          setMode(value as 'signin' | 'signup')
          setFormError(null)
        }}>
          <TabsList className="mb-4 grid w-full grid-cols-2">
            <TabsTrigger value="signin">Sign in</TabsTrigger>
            <TabsTrigger value="signup">Sign up</TabsTrigger>
          </TabsList>
        </Tabs>

        {/* Both forms stay mounted and stack in the same grid cell: the card height is the
            taller of the two, so switching tabs never reflows the page, and the cross-fade
            keeps the swap smooth. The hidden form is unfocusable and click-through free. */}
        <div className="grid">
          <form
            aria-hidden={mode !== 'signin'}
            className={cn(
              'col-start-1 row-start-1 space-y-4 transition-opacity duration-200',
              mode !== 'signin' && 'pointer-events-none invisible opacity-0',
            )}
            onSubmit={(event) => {
              event.preventDefault()
              void onLogin()
            }}
            noValidate
          >
            <TextField
              id="email"
              type="email"
              label="Email"
              placeholder="you@example.com"
              autoComplete="email"
              tabIndex={mode === 'signin' ? 0 : -1}
              error={loginForm.formState.errors.email}
              {...loginForm.register('email')}
            />

            <TextField
              id="password"
              type="password"
              label="Password"
              placeholder="••••••••"
              autoComplete="current-password"
              tabIndex={mode === 'signin' ? 0 : -1}
              error={loginForm.formState.errors.password}
              {...loginForm.register('password')}
            />

            <FormError message={formError ?? undefined} />

            <Button type="submit" className="w-full" isLoading={loginForm.formState.isSubmitting} loadingText="Signing in" tabIndex={mode === 'signin' ? 0 : -1}>
              Continue
              <ArrowRight className="size-4" aria-hidden />
            </Button>
          </form>

          <form
            aria-hidden={mode !== 'signup'}
            className={cn(
              'col-start-1 row-start-1 space-y-4 transition-opacity duration-200',
              mode !== 'signup' && 'pointer-events-none invisible opacity-0',
            )}
            onSubmit={(event) => {
              event.preventDefault()
              void onSignup()
            }}
            noValidate
          >
            <TextField
              id="displayName"
              label="Name"
              placeholder="Alex Smith"
              autoComplete="name"
              hint="Optional — used when a courier reaches out about a delivery."
              tabIndex={mode === 'signup' ? 0 : -1}
              error={signupForm.formState.errors.displayName}
              {...signupForm.register('displayName')}
            />

            <TextField
              id="signup-email"
              type="email"
              label="Email"
              placeholder="you@example.com"
              autoComplete="email"
              tabIndex={mode === 'signup' ? 0 : -1}
              error={signupForm.formState.errors.email}
              {...signupForm.register('email')}
            />

            <TextField
              id="signup-password"
              type="password"
              label="Password"
              placeholder="At least 8 characters"
              autoComplete="new-password"
              tabIndex={mode === 'signup' ? 0 : -1}
              error={signupForm.formState.errors.password}
              {...signupForm.register('password')}
            />

            <FormError message={formError ?? undefined} />

            <Button type="submit" className="w-full" isLoading={signupForm.formState.isSubmitting} loadingText="Creating account" tabIndex={mode === 'signup' ? 0 : -1}>
              Create account
              <UserPlus className="size-4" aria-hidden />
            </Button>
          </form>
        </div>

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
      </Card>
    </div>
  )
}
