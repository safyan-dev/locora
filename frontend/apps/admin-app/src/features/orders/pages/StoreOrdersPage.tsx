import { Link, useParams } from 'react-router-dom'
import { errorMessage } from '@locora/api-client'
import { formatCurrency, formatDateTime } from '@locora/utils'
import type { OrderSummary } from '@locora/types'
import {
  DataTable,
  EmptyState,
  OrderStatusBadge,
  PageHeader,
  Pagination,
  type DataTableColumn,
} from '@locora/ui'
import { useState } from 'react'
import { useStoreOrders } from '../hooks/useOrders'

export function StoreOrdersPage() {
  const { storeId = '' } = useParams()
  const [page, setPage] = useState(1)
  const orders = useStoreOrders(storeId, page)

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
    { key: 'total', header: 'Total', render: (order) => formatCurrency(order.totalAmount) },
    {
      key: 'created',
      header: 'Placed',
      hideOnMobile: true,
      render: (order) => formatDateTime(order.createdAt),
    },
  ]

  return (
    <>
      <PageHeader
        title="Store orders"
        description="Orders placed at this store."
        breadcrumb={
          <Link to={`/stores/${storeId}`} className="hover:text-foreground">
            Store
          </Link>
        }
      />

      {orders.data && orders.data.items.length === 0 ? (
        <EmptyState title="No orders yet" description="Orders placed at this store appear here." />
      ) : (
        <>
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
      )}
    </>
  )
}
