import { Bike, Plus } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatDateTime } from '@locora/utils'
import {
  Button,
  DataTable,
  EmptyState,
  ErrorState,
  FormDialog,
  Input,
  Label,
  LoadingState,
  DeliveryStatusBadge,
  PageHeader,
  Switch,
  type DataTableColumn,
} from '@locora/ui'
import type { Delivery } from '@locora/types'
import { useCourierAvailability, useMyDeliveries, useRegisterCourier } from '@/features/deliveries/hooks/useDeliveries'

export function CourierPage() {
  const deliveries = useMyDeliveries(true)
  const register = useRegisterCourier()
  const availability = useCourierAvailability()

  const [open, setOpen] = useState(false)
  const [name, setName] = useState('')
  const [phoneNumber, setPhoneNumber] = useState('')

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

  const submit = () => {
    register.mutate(
      { name, phoneNumber },
      {
        onSuccess: () => {
          setOpen(false)
          setName('')
          setPhoneNumber('')
          toast.success('Courier profile created')
        },
        onError: (error) => toast.error(errorMessage(error)),
      },
    )
  }

  // No "list couriers" endpoint exists, so a courier registers themselves here.
  const notRegistered =
    deliveries.error !== null &&
    deliveries.error !== undefined &&
    typeof deliveries.error === 'object' &&
    'status' in deliveries.error &&
    deliveries.error.status === 404

  return (
    <>
      <PageHeader
        title="Courier"
        description="Your courier profile and assigned deliveries."
        actions={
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
            isSubmitting={register.isPending}
            open={open}
            onOpenChange={setOpen}
            onSubmit={submit}
          >
            <div className="space-y-1.5">
              <Label htmlFor="courier-name">Name</Label>
              <Input id="courier-name" value={name} onChange={(event) => setName(event.target.value)} />
            </div>
            <div className="space-y-1.5">
              <Label htmlFor="courier-phone">Phone</Label>
              <Input
                id="courier-phone"
                value={phoneNumber}
                onChange={(event) => setPhoneNumber(event.target.value)}
              />
            </div>
          </FormDialog>
        }
      />

      {notRegistered ? (
        <ErrorState
          title="No courier profile"
          message="Register as a courier to receive deliveries."
        />
      ) : deliveries.isLoading ? (
        <LoadingState label="Loading your deliveries…" />
      ) : deliveries.error ? (
        <ErrorState message={errorMessage(deliveries.error)} onRetry={() => void deliveries.refetch()} />
      ) : (
        <>
          <div className="flex items-center justify-between rounded-lg border border-border bg-card p-4">
            <div>
              <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
                Availability
              </p>
              <p className="mt-1 text-sm">Toggle to receive new assignments.</p>
            </div>
            <Switch
              checked={(deliveries.data ?? []).length >= 0}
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
