import { Link } from 'react-router-dom'
import { Store as StoreIcon } from 'lucide-react'
import { errorMessage } from '@locora/api-client'
import { EmptyState, ErrorState, LoadingState, PageHeader } from '@locora/ui'
import { useMyMerchant, useMerchantStores } from '@/features/merchants/hooks/useMerchants'

/** Entry point for catalogue work: jump straight into a store's catalog. */
export function CatalogLandingPage() {
  const mine = useMyMerchant()
  const stores = useMerchantStores(mine.data?.id ?? '')

  if (mine.isLoading || stores.isLoading) {
    return (
      <>
        <PageHeader
          title="Catalog"
          description="Pick a store to manage its categories and products."
        />
        <LoadingState label="Loading stores…" />
      </>
    )
  }

  if (mine.error) {
    return (
      <>
        <PageHeader
          title="Catalog"
          description="Pick a store to manage its categories and products."
        />
        <ErrorState
          title="Could not load your merchant profile"
          message={errorMessage(mine.error)}
          onRetry={() => void mine.refetch()}
        />
      </>
    )
  }

  if (stores.error) {
    return (
      <>
        <PageHeader
          title="Catalog"
          description="Pick a store to manage its categories and products."
        />
        <ErrorState
          title="Could not load your stores"
          message={errorMessage(stores.error)}
          onRetry={() => void stores.refetch()}
        />
      </>
    )
  }

  const list = stores.data ?? []

  return (
    <>
      <PageHeader
        title="Catalog"
        description="Pick a store to manage its categories and products."
      />

      {list.length === 0 ? (
        <EmptyState
          icon={StoreIcon}
          title="No stores yet"
          description="Create a store under your merchant in Merchants & Stores, then manage its catalog here."
        />
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2">
          {list.map((store) => (
            <li key={store.id} className="rounded-card border border-border bg-card p-4">
              <Link to={`/stores/${store.id}/catalog`} className="font-medium hover:text-primary">
                {store.name}
              </Link>
              <p className="mt-1 text-sm text-muted-foreground">{store.address}</p>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
