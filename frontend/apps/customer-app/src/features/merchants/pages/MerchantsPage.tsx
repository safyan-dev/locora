import { useState } from 'react'
import { MapPin, Store as StoreIcon } from 'lucide-react'
import { Link } from 'react-router-dom'
import { merchantTypeLabels } from '@locora/types'
import { formatTime } from '@locora/utils'
import {
  DataTable,
  EmptyState,
  ErrorState,
  LoadingState,
  MerchantStatusBadge,
  OpenStatusBadge,
  PageHeader,
  Pagination,
  SearchInput,
  type DataTableColumn,
} from '@locora/ui'
import { errorMessage } from '@locora/api-client'
import type { Merchant, Store } from '@locora/types'
import { useMerchants } from '../hooks/useMerchants'

export function MerchantsPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const { data, isLoading, error, refetch } = useMerchants(page)

  const filtered = (data?.items ?? []).filter((merchant) =>
    search ? merchant.name.toLowerCase().includes(search.toLowerCase()) : true,
  )

  const columns: DataTableColumn<Merchant>[] = [
    {
      key: 'name',
      header: 'Merchant',
      render: (merchant) => (
        <Link to={`/merchants/${merchant.id}`} className="font-medium text-foreground hover:text-primary">
          {merchant.name}
        </Link>
      ),
    },
    { key: 'type', header: 'Type', render: (merchant) => merchantTypeLabels[merchant.merchantType] },
    { key: 'email', header: 'Contact', hideOnMobile: true, render: (merchant) => merchant.email },
    { key: 'status', header: 'Status', render: (merchant) => <MerchantStatusBadge status={merchant.status} /> },
  ]

  return (
    <>
      <PageHeader
        title="Merchants"
        description="Browse the stores open on Locora."
        actions={<SearchInput value={search} onValueChange={setSearch} placeholder="Search merchants…" />}
      />

      {data && data.items.length === 0 ? (
        <EmptyState
          icon={StoreIcon}
          title="No active merchants yet"
          description="Merchants appear here once active. Activation is not available through the current API."
        />
      ) : (
        <>
          <DataTable
            columns={columns}
            rows={filtered}
            rowKey={(merchant) => merchant.id}
            isLoading={isLoading}
            error={error ? errorMessage(error) : null}
            onRetry={() => void refetch()}
            emptyTitle="No merchants match your search"
            emptyDescription="Try a different search term."
          />

          {data && data.totalPages > 0 ? (
            <Pagination
              page={data.page}
              totalPages={data.totalPages}
              totalCount={data.totalCount}
              onPageChange={setPage}
            />
          ) : null}
        </>
      )}

      {!isLoading && data?.items.length === 0 ? (
        <p className="text-xs text-muted-foreground">
          Newer merchants start as <strong>Pending</strong>. No endpoint currently activates them.
        </p>
      ) : null}
    </>
  )
}

export function StoresList({ stores }: { stores: Store[] }) {
  if (stores.length === 0) {
    return <EmptyState icon={MapPin} title="No stores" description="This merchant has no stores yet." />
  }

  return (
    <div className="grid gap-3 sm:grid-cols-2">
      {stores.map((store) => (
        <Link
          key={store.id}
          to={`/stores/${store.id}`}
          className="rounded-lg border border-border bg-card p-4 transition-colors hover:border-primary/40"
        >
          <div className="mb-1 flex items-center justify-between gap-2">
            <span className="font-medium">{store.name}</span>
            <OpenStatusBadge isOpen={store.isOpen} />
          </div>
          <p className="text-sm text-muted-foreground">{store.address}</p>
          <p className="mt-2 text-xs text-muted-foreground">
            {formatTime(store.openingTime)} – {formatTime(store.closingTime)}
          </p>
        </Link>
      ))}
    </div>
  )
}

export { LoadingState, ErrorState }
