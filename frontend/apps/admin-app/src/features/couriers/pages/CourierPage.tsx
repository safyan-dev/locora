import { Bike, Plus } from 'lucide-react'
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
  Switch,
  type DataTableColumn,
} from '@locora/ui'
import type { Delivery } from '@locora/types'
import { courierSchema, type CourierValues } from '@/features/merchants/schemas'
import {
  useCourierAvailability,
  useMyDeliveries,
  useRegisterCourier,
} from '@/features/deliveries/hooks/useDeliveries'

export function CourierPage() {
  const deliveries = useMyDeliveries(true)
  const availability = useCourierAvailability()

  // There is no endpoint that returns a courier's current availability, so the switch
  // reflects what this session has set rather than guessing a stored value.
  const [available, setAvailable] = useState(false)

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

  // No "list couriers" endpoint exists, so a courier registers themselves here.
  const notRegistered = isApiRequestError(deliveries.error) && deliveries.error.status === 404

  return (
    <>
      <PageHeader
        title="Courier"
        description="Your courier profile and assigned deliveries."
        actions={<RegisterCourierDialog />}
      />

      {notRegistered ? (
        <ErrorState
          title="No courier profile"
          message="Register as a courier to receive deliveries."
        />
      ) : deliveries.isLoading ? (
        <LoadingState label="Loading your deliveries…" />
      ) : deliveries.error ? (
        <ErrorState
          message={errorMessage(deliveries.error)}
          onRetry={() => void deliveries.refetch()}
        />
      ) : (
        <>
          <div className="flex items-center justify-between rounded-control border border-border bg-card p-4">
            <div>
              <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
                Availability
              </p>
              <p className="mt-1 text-sm">Toggle to receive new assignments.</p>
            </div>
            <Switch
              checked={available}
              disabled={availability.isPending}
              onCheckedChange={(checked) =>
                availability.mutate(checked, {
                  onSuccess: () => {
                    setAvailable(checked)
                    toast.success(checked ? 'Available' : 'Unavailable')
                  },
                  onError: (error) => toast.error(errorMessage(error)),
                })
              }
              aria-label="Toggle availability"
            />
          </div>

          {(deliveries.data ?? []).length === 0 ? (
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
      )}
    </>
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
