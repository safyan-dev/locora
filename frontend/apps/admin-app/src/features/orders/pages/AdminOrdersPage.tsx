import { useMemo, useState } from 'react'
import { Download, Search } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useAuth, Roles } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { formatCurrency, formatDateTime } from '@locora/utils'
import { OrderStatus, orderStatusLabels, type OrderSummary } from '@locora/types'
import {
  Button,
  DataTable,
  EmptyState,
  ErrorState,
  Input,
  OrderStatusBadge,
  PageHeader,
  Pagination,
  Skeleton,
  Tabs,
  TabsList,
  TabsTrigger,
  type DataTableColumn,
} from '@locora/ui'
import { useAllOrdersPage, useMerchantOrderFeed } from '../hooks/useMerchantOrderFeed'
import { useStores } from '@/features/merchants/hooks/useStores'

const PAGE_SIZE = 10

const statusTabs: Array<{ value: string; label: string; status: OrderStatus | null }> = [
  { value: 'all', label: 'All', status: null },
  { value: String(OrderStatus.Pending), label: orderStatusLabels[OrderStatus.Pending], status: OrderStatus.Pending },
  { value: String(OrderStatus.Confirmed), label: orderStatusLabels[OrderStatus.Confirmed], status: OrderStatus.Confirmed },
  { value: String(OrderStatus.Preparing), label: orderStatusLabels[OrderStatus.Preparing], status: OrderStatus.Preparing },
  { value: String(OrderStatus.Ready), label: orderStatusLabels[OrderStatus.Ready], status: OrderStatus.Ready },
  { value: String(OrderStatus.Cancelled), label: orderStatusLabels[OrderStatus.Cancelled], status: OrderStatus.Cancelled },
]

/** Orders landing page: admins see every order, merchants the ones from their stores. */
export function AdminOrdersPage() {
  const { hasRole } = useAuth()

  return hasRole([Roles.Admin]) ? <AllOrdersPage /> : <MerchantOrdersPage />
}

function useStoreNames() {
  const stores = useStores()
  const storeNames = useMemo(() => {
    const map = new Map<string, string>()
    stores.stores.forEach((store) => map.set(store.id, store.name))
    return map
  }, [stores.stores])

  return { storeNames, isLoading: stores.isLoading, error: stores.error }
}

/** Admin view: server-paged, server-filtered across every store on the platform. */
function AllOrdersPage() {
  const [tab, setTab] = useState('all')
  const [query, setQuery] = useState('')
  const [page, setPage] = useState(1)

  const active = statusTabs.find((entry) => entry.value === tab) ?? statusTabs[0]!
  const { storeNames, isLoading: storesLoading } = useStoreNames()
  const result = useAllOrdersPage(page, PAGE_SIZE, active.status, query)
  const rows = result.items

  const exportCsv = () => {
    const header = ['Order', 'Placed', 'Store', 'Total', 'Status']
    const lines = rows.map((order) => [
      order.orderNumber,
      order.createdAt,
      storeNames.get(order.storeId) ?? '',
      order.totalAmount.toFixed(2),
      orderStatusLabels[order.status],
    ])
    const csv = [header, ...lines]
      .map((row) => row.map((cell) => `"${String(cell).replaceAll('"', '""')}"`).join(','))
      .join('\n')

    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }))
    const anchor = document.createElement('a')
    anchor.href = url
    anchor.download = 'locora-orders.csv'
    anchor.click()
    URL.revokeObjectURL(url)
  }

  const columns: DataTableColumn<OrderSummary>[] = [
    {
      key: 'number',
      header: 'Order #',
      render: (order) => (
        <Link to={`/orders/${order.id}`} className="font-medium hover:text-primary">
          {order.orderNumber}
        </Link>
      ),
    },
    {
      key: 'placed',
      header: 'Placed',
      hideOnMobile: true,
      render: (order) => formatDateTime(order.createdAt),
    },
    {
      key: 'store',
      header: 'Store',
      hideOnMobile: true,
      render: (order) => storeNames.get(order.storeId) ?? '—',
    },
    {
      key: 'total',
      header: 'Total',
      render: (order) => <span className="tabular-nums">{formatCurrency(order.totalAmount)}</span>,
    },
    {
      key: 'status',
      header: 'Status',
      render: (order) => <OrderStatusBadge status={order.status} />,
    },
    {
      key: 'actions',
      header: '',
      render: (order) => (
        <Link to={`/orders/${order.id}`} className="text-sm font-medium text-primary hover:underline">
          View
        </Link>
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title="Orders"
        description="Every order on the platform, newest first."
        actions={
          <Button size="sm" onClick={exportCsv} disabled={rows.length === 0}>
            <Download className="size-4" />
            Export
          </Button>
        }
      />

      {result.error ? (
        <ErrorState message={errorMessage(result.error)} onRetry={result.refetch} />
      ) : null}

      <Tabs
        value={tab}
        onValueChange={(value) => {
          setTab(value)
          setPage(1)
        }}
      >
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <TabsList className="flex h-auto w-full flex-wrap sm:w-auto">
            {statusTabs.map((entry) => (
              <TabsTrigger key={entry.value} value={entry.value}>
                {entry.label}
              </TabsTrigger>
            ))}
          </TabsList>

          <div className="relative w-full sm:w-64 sm:shrink-0">
            <Search
              className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
              aria-hidden
            />
            <Input
              value={query}
              onChange={(event) => {
                setQuery(event.target.value)
                setPage(1)
              }}
              placeholder="Search by order number…"
              aria-label="Search orders"
              className="pl-9"
            />
          </div>
        </div>
      </Tabs>

      {result.isLoading || storesLoading ? (
        <div className="space-y-3" aria-hidden>
          {Array.from({ length: 5 }).map((_, index) => (
            <Skeleton key={index} className="h-12 w-full rounded-card" />
          ))}
        </div>
      ) : rows.length === 0 ? (
        <EmptyState
          title={query ? 'No orders match your search' : 'No orders in this status'}
          description={
            query ? 'Try a different order number.' : 'Orders appear here once customers check out.'
          }
        />
      ) : (
        <>
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {result.totalCount} order{result.totalCount === 1 ? '' : 's'}
          </p>

          <DataTable
            columns={columns}
            rows={rows}
            rowKey={(order) => order.id}
            emptyTitle="No orders"
          />

          {result.totalPages > 1 ? (
            <Pagination
              page={page}
              totalPages={result.totalPages}
              totalCount={result.totalCount}
              onPageChange={setPage}
            />
          ) : null}
        </>
      )}
    </>
  )
}

/** Merchant view: every order across the signed-in merchant's own stores. */
function MerchantOrdersPage() {
  const feed = useMerchantOrderFeed()
  const [tab, setTab] = useState('all')
  const [query, setQuery] = useState('')
  const [page, setPage] = useState(1)

  const storeNames = useMemo(() => {
    const map = new Map<string, string>()
    feed.stores.forEach((store) => map.set(store.id, store.name))
    return map
  }, [feed.stores])

  const counts = useMemo(() => {
    const result = new Map<string, number>([['all', feed.orders.length]])

    statusTabs.forEach((entry) => {
      if (entry.status !== null) {
        result.set(
          entry.value,
          feed.orders.filter((order) => order.status === entry.status).length,
        )
      }
    })

    return result
  }, [feed.orders])

  const active = statusTabs.find((entry) => entry.value === tab) ?? statusTabs[0]!

  const filtered = useMemo(() => {
    const status = active.status
    const needle = query.trim().toLowerCase()

    return feed.orders.filter((order) => {
      if (status !== null && order.status !== status) {
        return false
      }

      return needle ? order.orderNumber.toLowerCase().includes(needle) : true
    })
  }, [feed.orders, active, query])

  const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE))
  const currentPage = Math.min(page, totalPages)
  const rows = filtered.slice((currentPage - 1) * PAGE_SIZE, currentPage * PAGE_SIZE)

  const exportCsv = () => {
    const header = ['Order', 'Placed', 'Store', 'Total', 'Status']
    const lines = filtered.map((order) => [
      order.orderNumber,
      order.createdAt,
      storeNames.get(order.storeId) ?? '',
      order.totalAmount.toFixed(2),
      orderStatusLabels[order.status],
    ])
    const csv = [header, ...lines]
      .map((row) => row.map((cell) => `"${String(cell).replaceAll('"', '""')}"`).join(','))
      .join('\n')

    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }))
    const anchor = document.createElement('a')
    anchor.href = url
    anchor.download = 'locora-orders.csv'
    anchor.click()
    URL.revokeObjectURL(url)
  }

  const columns: DataTableColumn<OrderSummary>[] = [
    {
      key: 'number',
      header: 'Order #',
      render: (order) => (
        <Link to={`/orders/${order.id}`} className="font-medium hover:text-primary">
          {order.orderNumber}
        </Link>
      ),
    },
    {
      key: 'placed',
      header: 'Placed',
      hideOnMobile: true,
      render: (order) => formatDateTime(order.createdAt),
    },
    {
      key: 'store',
      header: 'Store',
      hideOnMobile: true,
      render: (order) => storeNames.get(order.storeId) ?? '—',
    },
    {
      key: 'total',
      header: 'Total',
      render: (order) => <span className="tabular-nums">{formatCurrency(order.totalAmount)}</span>,
    },
    {
      key: 'status',
      header: 'Status',
      render: (order) => <OrderStatusBadge status={order.status} />,
    },
    {
      key: 'actions',
      header: '',
      render: (order) => (
        <Link to={`/orders/${order.id}`} className="text-sm font-medium text-primary hover:underline">
          View
        </Link>
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title="Orders"
        description="Manage and track all orders."
        actions={
          <Button size="sm" onClick={exportCsv} disabled={filtered.length === 0}>
            <Download className="size-4" />
            Export
          </Button>
        }
      />

      {feed.error ? <ErrorState message={errorMessage(feed.error)} onRetry={feed.refetch} /> : null}

      <Tabs
        value={tab}
        onValueChange={(value) => {
          setTab(value)
          setPage(1)
        }}
      >
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <TabsList className="flex h-auto w-full flex-wrap sm:w-auto">
            {statusTabs.map((entry) => (
              <TabsTrigger key={entry.value} value={entry.value}>
                {entry.label}
                <span className="ml-1.5 text-xs text-muted-foreground">
                  ({counts.get(entry.value) ?? 0})
                </span>
              </TabsTrigger>
            ))}
          </TabsList>

          <div className="relative w-full sm:w-64 sm:shrink-0">
            <Search
              className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
              aria-hidden
            />
            <Input
              value={query}
              onChange={(event) => {
                setQuery(event.target.value)
                setPage(1)
              }}
              placeholder="Search orders…"
              aria-label="Search orders"
              className="pl-9"
            />
          </div>
        </div>
      </Tabs>

      {feed.isLoading ? (
        <div className="space-y-3" aria-hidden>
          {Array.from({ length: 5 }).map((_, index) => (
            <Skeleton key={index} className="h-12 w-full rounded-card" />
          ))}
        </div>
      ) : filtered.length === 0 ? (
        <EmptyState
          title={query ? 'No orders match your search' : 'No orders in this status'}
          description={
            query
              ? 'Try a different order number.'
              : 'Orders appear here once customers check out from your stores.'
          }
        />
      ) : (
        <>
          <DataTable
            columns={columns}
            rows={rows}
            rowKey={(order) => order.id}
            emptyTitle="No orders"
          />

          {totalPages > 1 ? (
            <Pagination
              page={currentPage}
              totalPages={totalPages}
              totalCount={filtered.length}
              onPageChange={setPage}
            />
          ) : null}
        </>
      )}
    </>
  )
}
