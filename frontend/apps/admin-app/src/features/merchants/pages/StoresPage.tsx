import { MapPin, Pencil, Plus } from 'lucide-react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatTime } from '@locora/utils'
import type { Store } from '@locora/types'
import {
  Button,
  EmptyState,
  ErrorState,
  LoadingState,
  OpenStatusBadge,
  PageHeader,
} from '@locora/ui'
import { StoreDialog } from '../components/StoreDialog'
import { useCreateStore, useMerchantStores, useUpdateStore } from '../hooks/useMerchants'

export function StoresPage() {
  const { merchantId = '' } = useParams()
  const stores = useMerchantStores(merchantId)
  const createStore = useCreateStore(merchantId)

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
          <StoreDialog
            title="Create a store"
            submitLabel="Create"
            trigger={
              <Button size="sm">
                <Plus className="size-4" />
                New store
              </Button>
            }
            onSubmit={async (values) => {
              await createStore.mutateAsync({ ...values, latitude: null, longitude: null })
              toast.success('Store created')
            }}
          />
        }
      />

      {stores.data && stores.data.length === 0 ? (
        <EmptyState icon={MapPin} title="No stores" description="Add this merchant's first store." />
      ) : (
        <div className="grid gap-3 sm:grid-cols-2">
          {(stores.data ?? []).map((store) => (
            <article key={store.id} className="rounded-card border border-border bg-card p-4">
              <div className="flex items-center justify-between gap-2">
                <Link to={`/stores/${store.id}`} className="font-medium hover:text-primary">
                  {store.name}
                </Link>
                <div className="flex items-center gap-1">
                  <OpenStatusBadge isOpen={store.isOpen} />
                  <EditStore store={store} />
                </div>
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

function EditStore({ store }: { store: Store }) {
  const update = useUpdateStore(store.id)

  return (
    <StoreDialog
      store={store}
      title={`Edit ${store.name}`}
      submitLabel="Save changes"
      trigger={
        <Button size="icon" variant="ghost" aria-label={`Edit ${store.name}`}>
          <Pencil className="size-4" />
        </Button>
      }
      onSubmit={async (values) => {
        await update.mutateAsync({
          ...values,
          latitude: store.latitude,
          longitude: store.longitude,
        })
        toast.success('Store updated')
      }}
    />
  )
}
