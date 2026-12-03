import { Ban, CircleCheck } from 'lucide-react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { MerchantStatus, merchantTypeLabels } from '@locora/types'
import {
  Button,
  ErrorState,
  LoadingState,
  MerchantStatusBadge,
  PageHeader,
} from '@locora/ui'
import { useChangeMerchantStatus, useMerchant } from '../hooks/useMerchants'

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
            <StatusActions merchantId={data.id} status={data.status} />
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

/**
 * Platform review control: a Pending or suspended merchant can be activated, an active one
 * can be suspended. Activation puts the merchant back on the public storefront.
 */
function StatusActions({ merchantId, status }: { merchantId: string; status: MerchantStatus }) {
  const changeStatus = useChangeMerchantStatus(merchantId)
  const activating = status !== MerchantStatus.Active

  const target = activating ? MerchantStatus.Active : MerchantStatus.Suspended

  return (
    <Button
      size="sm"
      variant={activating ? 'default' : 'outline'}
      disabled={changeStatus.isPending}
      onClick={() =>
        changeStatus.mutate(target, {
          onSuccess: () =>
            toast.success(activating ? 'Merchant activated' : 'Merchant suspended', {
              description: activating
                ? 'It is now listed on the storefront.'
                : 'It has been removed from the storefront.',
            }),
          onError: (error) => toast.error(errorMessage(error)),
        })
      }
    >
      {activating ? <CircleCheck className="size-4" /> : <Ban className="size-4" />}
      {activating ? 'Activate' : 'Suspend'}
    </Button>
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
