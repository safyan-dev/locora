import { MapPin, Plus } from 'lucide-react'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatTime } from '@locora/utils'
import {
  Button,
  EmptyState,
  ErrorState,
  FormDialog,
  Input,
  Label,
  LoadingState,
  OpenStatusBadge,
  PageHeader,
} from '@locora/ui'
import { useCreateStore, useMerchantStores } from '../hooks/useMerchants'

export function StoresPage() {
  const { merchantId = '' } = useParams()
  const stores = useMerchantStores(merchantId)
  const createStore = useCreateStore(merchantId)
  const [open, setOpen] = useState(false)

  const [name, setName] = useState('')
  const [address, setAddress] = useState('')
  const [openingTime, setOpeningTime] = useState('')
  const [closingTime, setClosingTime] = useState('')

  const submit = () => {
    createStore.mutate(
      {
        name,
        address,
        latitude: null,
        longitude: null,
        // <input type="time"> yields HH:mm; the API wants TimeOnly.
        openingTime: openingTime ? `${openingTime}:00` : null,
        closingTime: closingTime ? `${closingTime}:00` : null,
      },
      {
        onSuccess: () => {
          setOpen(false)
          setName('')
          setAddress('')
          toast.success('Store created')
        },
        onError: (error) => toast.error(errorMessage(error)),
      },
    )
  }

  if (stores.isLoading) {
    return <LoadingState label="Loading stores…" />
  }

  if (stores.error) {
    return <ErrorState message={errorMessage(stores.error)} onRetry={() => void stores.refetch()} />
  }

  return (
    <>
      <PageHeader
        title="Stores"
        description="Locations for this merchant."
        breadcrumb={
          <Link to={`/merchants/${merchantId}`} className="hover:text-foreground">
            Merchant
          </Link>
        }
        actions={
          <FormDialog
            trigger={
              <Button size="sm">
                <Plus className="size-4" />
                New store
              </Button>
            }
            title="Create a store"
            submitLabel="Create"
            isSubmitting={createStore.isPending}
            open={open}
            onOpenChange={setOpen}
            onSubmit={submit}
          >
            <div className="space-y-1.5">
              <Label htmlFor="store-name">Name</Label>
              <Input id="store-name" value={name} onChange={(event) => setName(event.target.value)} />
            </div>
            <div className="space-y-1.5">
              <Label htmlFor="store-address">Address</Label>
              <Input
                id="store-address"
                value={address}
                onChange={(event) => setAddress(event.target.value)}
              />
            </div>
            <div className="grid gap-3 sm:grid-cols-2">
              <div className="space-y-1.5">
                <Label htmlFor="open-time">Opens</Label>
                <Input
                  id="open-time"
                  type="time"
                  value={openingTime}
                  onChange={(event) => setOpeningTime(event.target.value)}
                />
              </div>
              <div className="space-y-1.5">
                <Label htmlFor="close-time">Closes</Label>
                <Input
                  id="close-time"
                  type="time"
                  value={closingTime}
                  onChange={(event) => setClosingTime(event.target.value)}
                />
              </div>
            </div>
          </FormDialog>
        }
      />

      {stores.data && stores.data.length === 0 ? (
        <EmptyState icon={MapPin} title="No stores" description="Add this merchant's first store." />
      ) : (
        <div className="grid gap-3 sm:grid-cols-2">
          {(stores.data ?? []).map((store) => (
            <article key={store.id} className="rounded-lg border border-border bg-card p-4">
              <div className="flex items-center justify-between gap-2">
                <Link to={`/stores/${store.id}`} className="font-medium hover:text-primary">
                  {store.name}
                </Link>
                <OpenStatusBadge isOpen={store.isOpen} />
              </div>
              <p className="mt-1 text-sm text-muted-foreground">{store.address}</p>
              <p className="mt-1 text-xs text-muted-foreground">
                {formatTime(store.openingTime)} – {formatTime(store.closingTime)}
              </p>
              <div className="mt-3 flex gap-2">
                <Button size="sm" variant="outline" asChild>
                  <Link to={`/stores/${store.id}/catalog`}>Catalog</Link>
                </Button>
                <Button size="sm" variant="outline" asChild>
                  <Link to={`/stores/${store.id}/orders`}>Orders</Link>
                </Button>
              </div>
            </article>
          ))}
        </div>
      )}
    </>
  )
}
