import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatTime } from '@locora/utils'
import { ErrorState, LoadingState, OpenStatusBadge, PageHeader, Switch } from '@locora/ui'
import { useChangeStoreStatus, useStore } from '../hooks/useMerchants'

export function StoreDetailPage() {
  const { storeId = '' } = useParams()
  const store = useStore(storeId)
  const changeStatus = useChangeStoreStatus(storeId)

  if (store.isLoading) {
    return <LoadingState label="Loading store…" />
  }

  if (store.error) {
    return <ErrorState message={errorMessage(store.error)} onRetry={() => void store.refetch()} />
  }

  if (!store.data) {
    return null
  }

  const data = store.data

  return (
    <>
      <PageHeader
        title={data.name}
        description={data.address}
        breadcrumb={
          <Link to={`/merchants/${data.merchantId}/stores`} className="hover:text-foreground">
            Stores
          </Link>
        }
        actions={<OpenStatusBadge isOpen={data.isOpen} />}
      />

      <div className="grid gap-4 sm:grid-cols-2">
        <div className="rounded-card border border-border bg-card p-4">
          <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
            Opening hours
          </p>
          <p className="mt-1 text-sm">
            {formatTime(data.openingTime)} – {formatTime(data.closingTime)}
          </p>
        </div>

        <div className="flex items-center justify-between rounded-control border border-border bg-card p-4">
          <div>
            <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
              Accepting orders
            </p>
            <p className="mt-1 text-sm">{data.isOpen ? 'Store is open' : 'Store is closed'}</p>
          </div>
          <Switch
            checked={data.isOpen}
            disabled={changeStatus.isPending}
            onCheckedChange={(checked) =>
              changeStatus.mutate(checked, {
                onSuccess: () => toast.success(checked ? 'Store opened' : 'Store closed'),
                onError: (error) => toast.error(errorMessage(error)),
              })
            }
            aria-label="Toggle store status"
          />
        </div>
      </div>

      <div className="flex flex-wrap gap-2">
        <Link to={`/stores/${data.id}/catalog`} className="text-sm text-primary hover:underline">
          Manage catalog →
        </Link>
        <Link to={`/stores/${data.id}/orders`} className="text-sm text-primary hover:underline">
          View orders →
        </Link>
      </div>
    </>
  )
}
