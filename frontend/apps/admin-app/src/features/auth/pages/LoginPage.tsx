import { useState } from 'react'
import { ArrowRight, ShoppingBag } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Roles, staffRoleOptions, useAuth } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { FormError, TextField } from '@locora/forms'
import {
  BrandMark,
  Button,
  Card,
  Label,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@locora/ui'
import { routes } from '@/app/router/routes'
import { useRouteTitle } from '@/lib/pageTitle'
import { requestDevToken } from '@/lib/http'
import { adminLoginSchema, type AdminLoginValues } from '../schemas'

/**
 * Operations sign-in.
 *
 * Only staff roles are offered: a customer token has no access to any admin surface, and the
 * services enforce that, so offering it here would only produce a console full of 403s.
 */
export function LoginPage() {
  useRouteTitle()
  const { signIn } = useAuth()
  const navigate = useNavigate()
  const [formError, setFormError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    setValue,
    control,
    formState: { errors, isSubmitting },
  } = useForm<AdminLoginValues>({
    resolver: zodResolver(adminLoginSchema),
    defaultValues: { subject: crypto.randomUUID(), role: Roles.Merchant },
  })

  const role = useWatch({ control, name: 'role' })

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)

    try {
      const response = await requestDevToken({ subject: values.subject, roles: [values.role] })
      signIn(response.accessToken)
      void navigate(routes.dashboard, { replace: true })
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
            id="subject"
            label="Subject identifier"
            placeholder="subject GUID"
            autoComplete="off"
            hint="The account the services see. Merchant and courier profiles are linked to it."
            error={errors.subject}
            {...register('subject')}
          />

          <div className="space-y-1.5">
            <Label htmlFor="role">Role</Label>
            <Select
              value={role}
              onValueChange={(value) =>
                setValue('role', value as AdminLoginValues['role'], { shouldValidate: true })
              }
            >
              <SelectTrigger id="role">
                <SelectValue placeholder="Choose a role" />
              </SelectTrigger>
              <SelectContent>
                {staffRoleOptions.map((option) => (
                  <SelectItem key={option.value} value={option.value}>
                    {option.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
            <p className="text-xs text-muted-foreground">
              Merchant manages stores, catalog and orders. Courier handles deliveries.
            </p>
          </div>

          <FormError message={formError ?? errors.role?.message} />

          <Button type="submit" className="w-full" isLoading={isSubmitting} loadingText="Signing in">
            Continue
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
