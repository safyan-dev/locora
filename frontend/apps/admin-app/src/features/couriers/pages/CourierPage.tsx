import { Bike, Pencil, Plus } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { toast } from 'sonner'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { errorMessage, isApiRequestError } from '@locora/api-client'
import { applyServerErrors, TextField } from '@locora/forms'
import { formatDateTime } from '@locora/utils'
import {
  Button,
  DataTable,
  DeliveryStatusBadge,
  EmptyState,
  ErrorState,
  FormDialog,
  LoadingState,
  PageHeader,
  Skeleton,
  Switch,
  type DataTableColumn,
} from '@locora/ui'
import type { Courier, Delivery } from '@locora/types'
import { courierSchema, type CourierValues } from '@/features/merchants/schemas'
import {
  useCourierAvailability,
  useMyCourier,
  useMyDeliveries,
  useRegisterCourier,
  useUpdateCourierProfile,
} from '@/features/deliveries/hooks/useDeliveries'
import { Roles, useAuth } from '@locora/auth'

export function CourierPage() {
  const { isAuthenticated, hasRole } = useAuth()
  const profile = useMyCourier(isAuthenticated)
  const deliveries = useMyDeliveries(isAuthenticated && profile.data !== null)

  const columns: DataTableColumn<Delivery>[] = [
    {
      key: 'order',
      header: 'Order',
      render: (delivery) => (
        <Link to={`/deliveries/${delivery.id}`} className="font-medium hover:text-primary">
          {delivery.orderId.slice(0, 8)}
        </Link>
      ),
    },
    {
      key: 'status',
      header: 'Status',
      render: (delivery) => <DeliveryStatusBadge status={delivery.status} />,
    },
    {
      key: 'address',
      header: 'Deliver to',
      hideOnMobile: true,
      render: (delivery) => delivery.deliveryAddress,
    },
    {
      key: 'updated',
      header: 'Updated',
      hideOnMobile: true,
      render: (delivery) => formatDateTime(delivery.updatedAt),
    },
  ]

  if (profile.isLoading) {
    return <LoadingState label="Loading your courier desk…" />
  }

  if (profile.error) {
    return <ErrorState message={errorMessage(profile.error)} onRetry={() => void profile.refetch()} />
  }

  const courier = profile.data

  if (!courier) {
    // Admins land here from a delivery detail page; they have no courier desk, so point
    // them at the dispatch surface instead of the registration prompt.
    if (hasRole([Roles.Admin])) {
      return (
        <>
          <PageHeader
            title="Courier"
            description="Your courier profile and assigned deliveries."
          />

          <EmptyState
            icon={Bike}
            title="Admins do not carry deliveries"
            description="The platform-wide delivery list lives under Couriers & Deliveries."
            action={{ label: 'Open Couriers & Deliveries', onClick: () => window.location.assign('/deliveries') }}
          />
        </>
      )
    }

    return (
      <>
        <PageHeader
          title="Courier"
          description="Your courier profile and assigned deliveries."
          actions={<RegisterCourierDialog />}
        />

        <ErrorState
          title="No courier profile"
          message="Register as a courier to receive deliveries."
        />
      </>
    )
  }

  return (
    <>
      <PageHeader
        title="Courier"
        description="Your courier profile and assigned deliveries."
        actions={<EditProfileDialog courier={courier} />}
      />

      <AvailabilityCard courier={courier} />

      {deliveries.isLoading ? (
        <div className="space-y-3" aria-hidden>
          {Array.from({ length: 4 }).map((_, index) => (
            <Skeleton key={index} className="h-12 w-full rounded-card" />
          ))}
        </div>
      ) : (deliveries.data ?? []).length === 0 ? (
        <EmptyState
          icon={Bike}
          title="No deliveries assigned"
          description="Assignments appear here once dispatch assigns you a delivery."
        />
      ) : (
        <DataTable
          columns={columns}
          rows={deliveries.data ?? []}
          rowKey={(delivery) => delivery.id}
          emptyTitle="No deliveries assigned"
        />
      )}
    </>
  )
}

/** Availability + contact details. The switch is server-driven: the PATCH echoes the profile. */
function AvailabilityCard({ courier }: { courier: Courier }) {
  const availability = useCourierAvailability()

  return (
    <div className="rounded-control border border-border bg-card p-4">
      <div className="flex items-center justify-between gap-4">
        <div>
          <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
            Availability
          </p>
          <p className="mt-1 text-sm">Toggle to receive new assignments.</p>
        </div>
        <Switch
          checked={courier.isAvailable}
          disabled={availability.isPending}
          onCheckedChange={(checked) =>
            availability.mutate(checked, {
              onSuccess: () => toast.success(checked ? 'Available' : 'Unavailable'),
              onError: (error) => toast.error(errorMessage(error)),
            })
          }
          aria-label="Toggle availability"
        />
      </div>

      <dl className="mt-4 grid gap-3 border-t border-border pt-4 sm:grid-cols-2">
        <div>
          <dt className="text-xs font-medium uppercase tracking-wide text-muted-foreground">Name</dt>
          <dd className="mt-0.5 text-sm">{courier.name}</dd>
        </div>
        <div>
          <dt className="text-xs font-medium uppercase tracking-wide text-muted-foreground">Phone</dt>
          <dd className="mt-0.5 text-sm">{courier.phoneNumber}</dd>
        </div>
      </dl>
    </div>
  )
}

function RegisterCourierDialog() {
  const register = useRegisterCourier()
  const [open, setOpen] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)

  const {
    register: field,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<CourierValues>({
    resolver: zodResolver(courierSchema),
    defaultValues: { name: '', phoneNumber: '' },
  })

  const submit = handleSubmit(async (values) => {
    setFormError(null)

    try {
      await register.mutateAsync(values)
      setOpen(false)
      reset()
      toast.success('Courier profile created')
    } catch (error) {
      const details = isApiRequestError(error) ? error.details : undefined

      if (!applyServerErrors(details, setError)) {
        setFormError(errorMessage(error))
      }
    }
  })

  return (
    <FormDialog
      trigger={
        <Button size="sm">
          <Plus className="size-4" />
          Register courier
        </Button>
      }
      title="Register as a courier"
      description="Each identity can hold one courier profile."
      submitLabel="Register"
      isSubmitting={isSubmitting}
      error={formError}
      open={open}
      onOpenChange={setOpen}
      onSubmit={() => void submit()}
    >
      <TextField id="courier-name" label="Name" error={errors.name} {...field('name')} />
      <TextField id="courier-phone" label="Phone" error={errors.phoneNumber} {...field('phoneNumber')} />
    </FormDialog>
  )
}

function EditProfileDialog({ courier }: { courier: Courier }) {
  const update = useUpdateCourierProfile()
  const [open, setOpen] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)

  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<CourierValues>({
    resolver: zodResolver(courierSchema),
    defaultValues: { name: courier.name, phoneNumber: courier.phoneNumber },
  })

  const submit = handleSubmit(async (values) => {
    setFormError(null)

    try {
      await update.mutateAsync(values)
      setOpen(false)
      toast.success('Profile updated')
    } catch (error) {
      const details = isApiRequestError(error) ? error.details : undefined

      if (!applyServerErrors(details, setError)) {
        setFormError(errorMessage(error))
      }
    }
  })

  return (
    <FormDialog
      trigger={
        <Button size="sm" variant="outline">
          <Pencil className="size-4" />
          Edit profile
        </Button>
      }
      title="Edit courier profile"
      description="Customers see this name and number on their deliveries."
      submitLabel="Save changes"
      isSubmitting={isSubmitting}
      error={formError}
      open={open}
      onOpenChange={setOpen}
      onSubmit={() => void submit()}
    >
      <TextField id="courier-edit-name" label="Name" error={errors.name} {...field('name')} />
      <TextField id="courier-edit-phone" label="Phone" error={errors.phoneNumber} {...field('phoneNumber')} />
    </FormDialog>
  )
}
