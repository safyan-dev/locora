import { useState } from 'react'
import { Link } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatDateTime } from '@locora/utils'
import { DeliveryStatus, type Delivery } from '@locora/types'
import {
  Button,
  DataTable,
  DeliveryStatusBadge,
  EmptyState,
  ErrorState,
  FormDialog,
  Label,
  PageHeader,
  Pagination,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Skeleton,
  Tabs,
  TabsList,
  TabsTrigger,
  type DataTableColumn,
} from '@locora/ui'
import {
  useAdminDeliveries,
  useCouriers,
  useDeliveryActions,
} from '../hooks/useDeliveries'

/** Dispatch surface: every delivery on the platform plus the courier roster. */
export function DeliveriesPage() {
  const [tab, setTab] = useState<'deliveries' | 'couriers'>('deliveries')

  return (
    <>
      <PageHeader
        title="Couriers & Deliveries"
        description="Every delivery on the platform and the courier roster that serves them."
      />

      <Tabs value={tab} onValueChange={(value) => setTab(value as 'deliveries' | 'couriers')}>
        <TabsList>
          <TabsTrigger value="deliveries">Deliveries</TabsTrigger>
          <TabsTrigger value="couriers">Couriers</TabsTrigger>
        </TabsList>
      </Tabs>

      <div className="mt-4">
        {tab === 'deliveries' ? <DeliveriesTable /> : <CouriersTable />}
      </div>
    </>
  )
}

function DeliveriesTable() {
  const [page, setPage] = useState(1)
  const [assigning, setAssigning] = useState<Delivery | null>(null)
  const deliveries = useAdminDeliveries(page)
  const rows = deliveries.data?.items ?? []

  const columns: DataTableColumn<Delivery>[] = [
    {
      key: 'order',
      header: 'Order',
      render: (delivery) => (
        <Link to={`/orders/${delivery.orderId}`} className="font-medium hover:text-primary">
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
      key: 'courier',
      header: 'Courier',
      render: (delivery) => delivery.courierName ?? 'Unassigned',
    },
    {
      key: 'pickup',
      header: 'Pickup',
      hideOnMobile: true,
      render: (delivery) => delivery.pickupAddress,
    },
    {
      key: 'destination',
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
    {
      key: 'actions',
      header: '',
      render: (delivery) => (
        <div className="flex items-center gap-2">
          {delivery.status === DeliveryStatus.Pending ? (
            <Button
              size="sm"
              variant="outline"
              onClick={() => setAssigning(delivery)}
              disabled={assigning?.id === delivery.id}
            >
              Assign
            </Button>
          ) : null}
          <Link
            to={`/deliveries/${delivery.id}`}
            className="text-sm font-medium text-primary hover:underline"
          >
            View
          </Link>
        </div>
      ),
    },
  ]

  if (deliveries.error) {
    return (
      <ErrorState
        title="Could not load deliveries"
        message={errorMessage(deliveries.error)}
        onRetry={() => void deliveries.refetch()}
      />
    )
  }

  return (
    <>
      {deliveries.isLoading ? (
        <div className="space-y-3" aria-hidden>
          {Array.from({ length: 5 }).map((_, index) => (
            <Skeleton key={index} className="h-12 w-full rounded-card" />
          ))}
        </div>
      ) : rows.length === 0 ? (
        <EmptyState
          title="No deliveries yet"
          description="Deliveries are created automatically when customers place orders."
        />
      ) : (
        <>
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {deliveries.data?.totalCount ?? 0} deliver
            {(deliveries.data?.totalCount ?? 0) === 1 ? 'y' : 'ies'}
          </p>

          <DataTable columns={columns} rows={rows} rowKey={(delivery) => delivery.id} />

          {(deliveries.data?.totalPages ?? 1) > 1 ? (
            <Pagination
              page={page}
              totalPages={deliveries.data?.totalPages ?? 1}
              totalCount={deliveries.data?.totalCount ?? 0}
              onPageChange={setPage}
            />
          ) : null}
        </>
      )}

      {assigning ? (
        <AssignCourierDialog
          delivery={assigning}
          open={assigning !== null}
          onOpenChange={(open) => {
            if (!open) {
              setAssigning(null)
            }
          }}
        />
      ) : null}
    </>
  )
}

/** Dispatch dialog: pick an available courier for a pending delivery. */
function AssignCourierDialog({
  delivery,
  open,
  onOpenChange,
}: {
  delivery: Delivery
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const [courierId, setCourierId] = useState('')
  const couriers = useCouriers(open)
  const actions = useDeliveryActions(delivery.id)

  const assign = () => {
    actions.assign.mutate(courierId, {
      onSuccess: () => {
        toast.success('Courier assigned')
        onOpenChange(false)
      },
      onError: (error) => toast.error(errorMessage(error)),
    })
  }

  return (
    <FormDialog
      trigger={<span />}
      title="Assign a courier"
      description={`Pick an available courier for the delivery to order ${delivery.orderId.slice(0, 8)}.`}
      submitLabel="Assign courier"
      isSubmitting={actions.assign.isPending}
      open={open}
      onOpenChange={onOpenChange}
      onSubmit={assign}
    >
      <div className="space-y-2">
        <Label htmlFor="assign-courier">Courier</Label>
        {couriers.isLoading ? (
          <Skeleton className="h-9 w-full" />
        ) : couriers.error ? (
          <p className="text-sm text-destructive">Couriers could not be loaded.</p>
        ) : (couriers.data ?? []).length === 0 ? (
          <p className="text-sm text-muted-foreground">
            No couriers registered yet. Couriers register from their own console.
          </p>
        ) : (
          <Select value={courierId} onValueChange={setCourierId}>
            <SelectTrigger id="assign-courier">
              <SelectValue placeholder="Choose a courier" />
            </SelectTrigger>
            <SelectContent>
              {(couriers.data ?? []).map((courier) => (
                <SelectItem key={courier.id} value={courier.id} disabled={!courier.isAvailable}>
                  {courier.name}
                  {courier.isAvailable ? '' : ' (unavailable)'}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        )}
      </div>
    </FormDialog>
  )
}

function CouriersTable() {
  const couriers = useCouriers(true)
  const rows = couriers.data ?? []

  const columns: DataTableColumn<(typeof rows)[number]>[] = [
    {
      key: 'name',
      header: 'Name',
      render: (courier) => <span className="font-medium">{courier.name}</span>,
    },
    {
      key: 'phone',
      header: 'Phone',
      hideOnMobile: true,
      render: (courier) => courier.phoneNumber,
    },
    {
      key: 'availability',
      header: 'Availability',
      render: (courier) => (
        <span
          className={
            courier.isAvailable
              ? 'text-sm font-medium text-emerald-600 dark:text-emerald-400'
              : 'text-sm font-medium text-muted-foreground'
          }
        >
          {courier.isAvailable ? 'Available' : 'Unavailable'}
        </span>
      ),
    },
  ]

  if (couriers.isLoading) {
    return (
      <div className="space-y-3" aria-hidden>
        {Array.from({ length: 4 }).map((_, index) => (
          <Skeleton key={index} className="h-12 w-full rounded-card" />
        ))}
      </div>
    )
  }

  if (couriers.error) {
    return (
      <ErrorState
        title="Could not load couriers"
        message={errorMessage(couriers.error)}
        onRetry={() => void couriers.refetch()}
      />
    )
  }

  return (
    <>
      <p className="text-sm text-muted-foreground" aria-live="polite">
        {rows.length} courier{rows.length === 1 ? '' : 's'}
      </p>

      <DataTable columns={columns} rows={rows} rowKey={(courier) => courier.id} />
    </>
  )
}
