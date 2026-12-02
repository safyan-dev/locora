import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { useAuth } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { formatCurrency } from '@locora/utils'
import { AvailabilityBadge, Button, ErrorState, LoadingState, PageHeader } from '@locora/ui'
import { useProduct } from '../hooks/useCatalog'
import { useAddCartItem, useCart } from '@/features/orders/hooks/useOrders'
import { routes } from '@/app/router/routes'

export function ProductDetailPage() {
  const { productId = '' } = useParams()
  const product = useProduct(productId)
  const { isAuthenticated } = useAuth()
  const addToCart = useAddCartItem()
  const cart = useCart()

  if (product.isLoading) {
    return <LoadingState label="Loading product…" />
  }

  if (product.error) {
    return <ErrorState message={errorMessage(product.error)} onRetry={() => void product.refetch()} />
  }

  if (!product.data) {
    return null
  }

  const item = product.data
  const alreadyInCart = cart.data?.items.some((entry) => entry.productId === item.id) ?? false

  return (
    <>
      <PageHeader
        title={item.name}
        description={item.description}
        breadcrumb={
          <Link to={`/stores/${item.storeId}`} className="hover:text-foreground">
            Back to store
          </Link>
        }
        actions={<AvailabilityBadge isAvailable={item.isAvailable} />}
      />

      <div className="grid gap-4 sm:grid-cols-2">
        <div className="rounded-lg border border-border bg-card p-6">
          <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">Price</p>
          <p className="mt-1 text-2xl font-semibold">{formatCurrency(item.price)}</p>
        </div>

        <div className="flex flex-col justify-between rounded-lg border border-border bg-card p-6">
          <p className="text-sm text-muted-foreground">
            {alreadyInCart ? 'This item is already in your cart.' : 'Add this item to your cart.'}
          </p>
          <div className="mt-3 flex flex-wrap gap-2">
            <Button
              disabled={!item.isAvailable || addToCart.isPending}
              onClick={() =>
                addToCart.mutate(
                  { productId: item.id, quantity: 1 },
                  {
                    onSuccess: () => toast.success(`${item.name} added to cart`),
                    onError: (error) => toast.error(errorMessage(error)),
                  },
                )
              }
            >
              {alreadyInCart ? 'Add another' : 'Add to cart'}
            </Button>

            <Button variant="outline" asChild>
              <Link to={isAuthenticated ? routes.cart : routes.login}>
                {isAuthenticated ? 'View cart' : 'Sign in to order'}
              </Link>
            </Button>
          </div>
        </div>
      </div>
    </>
  )
}
