import { Pencil, Plus, Store as StoreIcon } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import {
  MerchantStatus,
  merchantStatusLabels,
  merchantTypeLabels,
  type Merchant,
} from '@locora/types'
import {
  Button,
  DataTable,
  EmptyState,
  MerchantStatusBadge,
  PageHeader,
  Pagination,
  type DataTableColumn,
} from '@locora/ui'
import { MerchantDialog } from '../components/MerchantDialog'
import { useCreateMerchant, useMerchants, useUpdateMerchant } from '../hooks/useMerchants'

export function MerchantsPage() {
  const [page, setPage] = useState(1)
  const merchants = useMerchants(page)
  const createMerchant = useCreateMerchant()

  const columns: DataTableColumn<Merchant>[] = [
    {
      key: 'name',
      header: 'Merchant',
      render: (merchant) => (
        <Link to={`/merchants/${merchant.id}`} className="font-medium hover:text-primary">
          {merchant.name}
        </Link>
      ),
    },
    { key: 'type', header: 'Type', render: (merchant) => merchantTypeLabels[merchant.merchantType] },
    {
      key: 'status',
      header: 'Status',
      render: (merchant) => <MerchantStatusBadge status={merchant.status} />,
    },
    {
      key: 'created',
      header: 'Created',
      hideOnMobile: true,
      render: (merchant) => new Date(merchant.createdAt).toLocaleDateString(),
    },
    {
      key: 'actions',
      header: '',
      render: (merchant) => <EditMerchant merchant={merchant} />,
    },
  ]

  return (
    <>
      <PageHeader
        title="Merchants"
        description="Merchant profiles and their current status."
        actions={
          <MerchantDialog
            title="Create a merchant"
            description="Merchants start Pending; the public list only shows Active merchants."
            submitLabel="Create"
            trigger={
              <Button size="sm">
                <Plus className="size-4" />
                New merchant
              </Button>
            }
            onSubmit={async (values) => {
              await createMerchant.mutateAsync(values)
              toast.success('Merchant created')
            }}
          />
        }
      />

      {merchants.data && merchants.data.items.length === 0 ? (
        <EmptyState
          icon={StoreIcon}
          title="No merchants"
          description="Create the first merchant to get started."
        />
      ) : (
        <>
          <DataTable
            columns={columns}
            rows={merchants.data?.items ?? []}
            rowKey={(merchant) => merchant.id}
            isLoading={merchants.isLoading}
            error={merchants.error ? errorMessage(merchants.error) : null}
            onRetry={() => void merchants.refetch()}
            emptyTitle="No merchants"
          />

          {merchants.data && merchants.data.totalPages > 0 ? (
            <Pagination
              page={merchants.data.page}
              totalPages={merchants.data.totalPages}
              totalCount={merchants.data.totalCount}
              onPageChange={setPage}
            />
          ) : null}
        </>
      )}

      <p className="text-xs text-muted-foreground">
        Status values:{' '}
        {[MerchantStatus.Pending, MerchantStatus.Active, MerchantStatus.Suspended]
          .map((value) => merchantStatusLabels[value])
          .join(', ')}
        . No endpoint currently activates a Pending merchant.
      </p>
    </>
  )
}

/** Separate component so its mutation hook is scoped to one row. */
function EditMerchant({ merchant }: { merchant: Merchant }) {
  const update = useUpdateMerchant(merchant.id)

  return (
    <MerchantDialog
      merchant={merchant}
      title={`Edit ${merchant.name}`}
      submitLabel="Save changes"
      trigger={
        <Button size="icon" variant="ghost" aria-label={`Edit ${merchant.name}`}>
          <Pencil className="size-4" />
        </Button>
      }
      onSubmit={async (values) => {
        await update.mutateAsync(values)
        toast.success('Merchant updated')
      }}
    />
  )
}
