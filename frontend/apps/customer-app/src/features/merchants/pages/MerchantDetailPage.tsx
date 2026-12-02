import { Store as StoreIcon } from 'lucide-react'
import { Link, useParams } from 'react-router-dom'
import { merchantStatusLabels, merchantTypeLabels } from '@locora/types'
import { errorMessage } from '@locora/api-client'
import {
  EmptyState,
  ErrorState,
  LoadingState,
  MerchantStatusBadge,
  PageHeader,
} from '@locora/ui'
import { useMerchant, useMerchantStores } from '../hooks/useMerchants'
import { StoresList } from './MerchantsPage'

export function MerchantDetailPage() {
  const { merchantId = '' } = useParams()
  const merchant = useMerchant(merchantId)
  const stores = useMerchantStores(merchantId)

  if (merchant.isLoading) {
    return <LoadingState label="Loading merchant…" />
  }

  if (merchant.error) {
    return <ErrorState message={errorMessage(merchant.error)} onRetry={() => void merchant.refetch()} />
  }

  if (!merchant.data) {
    return null
  }

  return (
    <>
      <PageHeader
        title={merchant.data.name}
        description={merchant.data.description}
        breadcrumb={
          <Link to="/merchants" className="hover:text-foreground">
            Merchants
          </Link>
        }
        actions={<MerchantStatusBadge status={merchant.data.status} />}
      />

      <div className="grid gap-4 sm:grid-cols-3">
        <Info label="Type" value={merchantTypeLabels[merchant.data.merchantType]} />
        <Info label="Email" value={merchant.data.email} />
        <Info label="Phone" value={merchant.data.phoneNumber} />
      </div>

      <section className="space-y-3">
        <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">Stores</h2>

        {stores.isLoading ? (
          <LoadingState label="Loading stores…" />
        ) : stores.error ? (
          <ErrorState message={errorMessage(stores.error)} onRetry={() => void stores.refetch()} />
        ) : stores.data && stores.data.length > 0 ? (
          <StoresList stores={stores.data} />
        ) : (
          <EmptyState
            icon={StoreIcon}
            title="No stores yet"
            description={`This merchant is ${merchantStatusLabels[
              merchant.data.status
            ].toLowerCase()} and has not published a store.`}
          />
        )}
      </section>
    </>
  )
}

function Info({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-lg border border-border bg-card p-4">
      <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">{label}</p>
      <p className="mt-1 text-sm">{value}</p>
    </div>
  )
}
