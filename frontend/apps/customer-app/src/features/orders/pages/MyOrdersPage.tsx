import { ClipboardList } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { errorMessage } from '@locora/api-client'
import { formatCurrency, formatDateTime } from '@locora/utils'
import type { OrderSummary } from '@locora/types'
import {
  DataTable,
  EmptyState,
  PageHeader,
  Pagination,
  OrderStatusBadge,
  type DataTableColumn,
} from '@locora/ui'
import { useMyOrders } from '../hooks/useOrders'

export function MyOrdersPage() {
  const [page, setPage] = useState(1)
  const orders = useMyOrders(page)

  const columns: DataTableColumn<OrderSummary>[] = [
    {
      key: 'number',
      header: 'Order',
      render: (order) => (
        <Link to={`/orders/${order.id}`} className="font-medium hover:text-primary">
          {order.orderNumber}
        </Link>
      ),
    },
    {
      key: 'status',
      header: 'Status',
      render: (order) => <OrderStatusBadge status={order.status} />,
    },
    {
      key: 'total',
      header: 'Total',
      render: (order) => formatCurrency(order.totalAmount),
    },
    {
      key: 'created',
      header: 'Placed',
      hideOnMobile: true,
      render: (order) => formatDateTime(order.createdAt),
    },
  ]

  if (orders.data && orders.data.items.length === 0) {
    return (
      <>
        <PageHeader title="My orders" description="Everything you have ordered." />
        <EmptyState
          icon={ClipboardList}
          title="No orders yet"
          description="Place your first order from a store page."
          action={{ label: 'Browse merchants', onClick: () => window.location.assign('/merchants') }}
        />
      </>
    )
  }

  return (
    <>
      <PageHeader title="My orders" description="Everything you have ordered." />

      <DataTable
        columns={columns}
        rows={orders.data?.items ?? []}
        rowKey={(order) => order.id}
        isLoading={orders.isLoading}
        error={orders.error ? errorMessage(orders.error) : null}
        onRetry={() => void orders.refetch()}
        emptyTitle="No orders yet"
      />

      {orders.data && orders.data.totalPages > 0 ? (
        <Pagination
          page={orders.data.page}
          totalPages={orders.data.totalPages}
          totalCount={orders.data.totalCount}
          onPageChange={setPage}
        />
      ) : null}
    </>
  )
}
