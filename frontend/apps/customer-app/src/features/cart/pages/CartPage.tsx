import { Minus, Plus, ShoppingCart, Trash2, UtensilsCrossed } from 'lucide-react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '@locora/auth'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatCurrency } from '@locora/utils'
import { Button, ConfirmDialog, EmptyState, ErrorState, PageHeader, Skeleton } from '@locora/ui'
import {
  useAddCartItem,
  useCart,
  useClearCart,
  useRemoveCartItem,
  useUpdateCartItem,
} from '@/features/orders/hooks/useOrders'
import { useStoreProducts } from '@/features/catalog/hooks/useCatalog'
import { ProductRail } from '@/features/marketplace/components/ProductRail'
import type { VerticalProduct } from '@/features/marketplace/hooks/useVerticalProducts'
import { routes } from '@/app/router/routes'
import { DELIVERY_FEE } from '@/lib/pricing'
import { useState } from 'react'

export function CartPage() {
  const cart = useCart()
  const updateQuantity = useUpdateCartItem()
  const removeItem = useRemoveCartItem()
  const clear = useClearCart()
  const addToCart = useAddCartItem()
  const navigate = useNavigate()
  const { isAuthenticated } = useAuth()
  const [confirmClear, setConfirmClear] = useState(false)
  const [addingId, setAddingId] = useState<string | null>(null)
  const data = cart.data

  // Cross-sell from the store the cart already belongs to: one cached request, and the rail
  // disappears when the store's catalogue has nothing further to offer.
  const suggestions = useStoreProducts(data?.storeId ?? '', { pageSize: 12 })

  if (cart.isLoading) {
    return (
      <>
        <PageHeader title="Your cart" />
        <div className="space-y-3" aria-hidden>
          {Array.from({ length: 3 }).map((_, index) => (
            <Skeleton key={index} className="h-20 w-full rounded-control" />
          ))}
        </div>
      </>
    )
  }

  if (cart.error) {
    return <ErrorState message={errorMessage(cart.error)} onRetry={() => void cart.refetch()} />
  }

  if (!data || data.items.length === 0) {
    return (
      <>
        <PageHeader title="Your cart" />
        <EmptyState
          icon={ShoppingCart}
          title="Your cart is empty"
          description="Browse a store and add something you like."
          action={{
            label: 'Browse merchants',
            onClick: () => void navigate(routes.merchants),
          }}
        />
      </>
    )
  }

  const itemCount = data.items.reduce((total, item) => total + item.quantity, 0)

  const inCart = new Set(data.items.map((item) => item.productId))
  const completion = (suggestions.data?.items ?? [])
    .filter((product) => !inCart.has(product.id) && product.isAvailable)
    .slice(0, 5)
    .map((product) => ({ ...product, sellerName: '', storeName: '' }))

  const addSuggestion = (product: VerticalProduct) => {
    setAddingId(product.id)

    addToCart.mutate(
      {
        request: { productId: product.id, quantity: 1 },
        product: { storeId: data.storeId, name: product.name, price: product.price },
      },
      {
        onSuccess: () => toast.success(`${product.name} added to cart`),
        onError: (error) => toast.error(errorMessage(error)),
        onSettled: () => setAddingId(null),
      },
    )
  }

  const change = (cartItemId: string, quantity: number) => {
    if (quantity < 1) {
      return
    }

    updateQuantity.mutate(
      { cartItemId, request: { quantity } },
      { onError: (error) => toast.error(errorMessage(error)) },
    )
  }

  return (
    <>
      <PageHeader
        title={`Your cart (${itemCount})`}
        actions={
          <ConfirmDialog
            trigger={
              <Button size="sm" variant="outline">
                <Trash2 className="size-4" />
                Clear cart
              </Button>
            }
            title="Clear the cart?"
            description="This removes every item from your cart."
            confirmLabel="Clear cart"
            open={confirmClear}
            onOpenChange={setConfirmClear}
            isPending={clear.isPending}
            onConfirm={() =>
              clear.mutate(undefined, {
                onSuccess: () => {
                  setConfirmClear(false)
                  toast.success('Cart cleared')
                },
                onError: (error) => toast.error(errorMessage(error)),
              })
            }
          />
        }
      />

      {!isAuthenticated ? (
        <p className="mt-4 rounded-md border border-border bg-muted/40 px-4 py-2 text-sm text-muted-foreground">
          Your cart is saved on this device. You&apos;ll be asked to sign in when you place the
          order.
        </p>
      ) : null}

      <div className="mt-4 rounded-control border border-border bg-card">
        <ul className="divide-y divide-border">
          {data.items.map((item) => (
            <li key={item.id} className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center">
              <span className="flex size-12 shrink-0 items-center justify-center rounded-control bg-primary/10 text-primary">
                <UtensilsCrossed className="size-5" aria-hidden />
              </span>

              <div className="min-w-0 flex-1">
                <p className="font-medium">{item.productName}</p>
                <p className="text-sm text-muted-foreground">
                  {formatCurrency(item.unitPrice)} each
                </p>
              </div>

              <div className="flex items-center gap-2">
                <div className="flex items-center rounded-md border border-border">
                  <Button
                    size="icon"
                    variant="ghost"
                    className="rounded-r-none"
                    aria-label={`Decrease ${item.productName}`}
                    disabled={item.quantity <= 1}
                    onClick={() => change(item.id, item.quantity - 1)}
                  >
                    <Minus className="size-4" />
                  </Button>
                  <span className="w-8 text-center text-sm font-medium">{item.quantity}</span>
                  <Button
                    size="icon"
                    variant="ghost"
                    className="rounded-l-none"
                    aria-label={`Increase ${item.productName}`}
                    onClick={() => change(item.id, item.quantity + 1)}
                  >
                    <Plus className="size-4" />
                  </Button>
                </div>

                <span className="w-20 text-right text-sm font-semibold">
                  {formatCurrency(item.unitPrice * item.quantity)}
                </span>

                <Button
                  size="icon"
                  variant="ghost"
                  aria-label={`Remove ${item.productName}`}
                  onClick={() =>
                    removeItem.mutate(item.id, {
                      onError: (error) => toast.error(errorMessage(error)),
                    })
                  }
                >
                  <Trash2 className="size-4" />
                </Button>
              </div>
            </li>
          ))}
        </ul>

        <div className="space-y-2 border-t border-border p-4">
          <div className="flex items-center justify-between text-sm">
            <span className="text-muted-foreground">Subtotal</span>
            <span>{formatCurrency(data.subtotal)}</span>
          </div>
          <div className="flex items-center justify-between text-sm">
            <span className="text-muted-foreground">Delivery fee</span>
            <span>{formatCurrency(DELIVERY_FEE)}</span>
          </div>
          <div className="flex items-center justify-between border-t border-border pt-2 text-base font-semibold">
            <span>Total</span>
            <span>{formatCurrency(data.subtotal + DELIVERY_FEE)}</span>
          </div>

          <Button asChild size="lg" className="mt-2 w-full">
            <Link to={routes.checkout}>Checkout</Link>
          </Button>
        </div>
      </div>

      <ProductRail
        id="complete-your-order"
        title="Complete your order"
        description="Popular from this store — one tap adds them."
        products={completion}
        addingId={addingId}
        onAdd={addSuggestion}
        showSeller={false}
        isLoading={suggestions.isLoading}
      />
    </>
  )
}
