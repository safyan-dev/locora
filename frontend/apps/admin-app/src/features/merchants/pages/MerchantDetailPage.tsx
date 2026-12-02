import { Link, useParams } from 'react-router-dom'
import { errorMessage } from '@locora/api-client'
import { merchantTypeLabels } from '@locora/types'
import {
  Button,
  ErrorState,
  LoadingState,
  MerchantStatusBadge,
  PageHeader,
} from '@locora/ui'
import { useMerchant } from '../hooks/useMerchants'

export function MerchantDetailPage() {
  const { merchantId = '' } = useParams()
  const merchant = useMerchant(merchantId)

  if (merchant.isLoading) {
    return <LoadingState label="Loading merchant…" />
  }

  if (merchant.error) {
    return <ErrorState message={errorMessage(merchant.error)} onRetry={() => void merchant.refetch()} />
  }

  if (!merchant.data) {
    return null
  }

  const data = merchant.data

  return (
    <>
      <PageHeader
        title={data.name}
        description={data.description}
        breadcrumb={
          <Link to="/merchants" className="hover:text-foreground">
            Merchants
          </Link>
        }
        actions={
          <>
            <MerchantStatusBadge status={data.status} />
            <Button size="sm" variant="outline" asChild>
              <Link to={`/merchants/${data.id}/stores`}>Manage stores</Link>
            </Button>
          </>
        }
      />

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Info label="Type" value={merchantTypeLabels[data.merchantType]} />
        <Info label="Email" value={data.email} />
        <Info label="Phone" value={data.phoneNumber} />
        <Info label="Owner" value={data.ownerId} />
      </div>
    </>
  )
}

function Info({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-card border border-border bg-card p-4">
      <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">{label}</p>
      <p className="mt-1 truncate text-sm">{value}</p>
    </div>
  )
}
