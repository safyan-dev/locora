import { Link } from 'react-router-dom'
import { PageHeader } from '@locora/ui'
import { useMyMerchant, useMerchantStores } from '@/features/merchants/hooks/useMerchants'

/** Entry point for catalogue work: jump straight into a store's catalog. */
export function CatalogLandingPage() {
  const mine = useMyMerchant()
  const stores = useMerchantStores(mine.data?.id ?? '')

  return (
    <>
      <PageHeader
        title="Catalog"
        description="Pick a store to manage its categories and products."
      />

      {stores.isLoading ? (
        <p className="text-sm text-muted-foreground">Loading stores…</p>
      ) : (stores.data ?? []).length === 0 ? (
        <p className="text-sm text-muted-foreground">
          No stores yet. Create a store under your merchant first.
        </p>
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2">
          {(stores.data ?? []).map((store) => (
            <li key={store.id} className="rounded-lg border border-border bg-card p-4">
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
