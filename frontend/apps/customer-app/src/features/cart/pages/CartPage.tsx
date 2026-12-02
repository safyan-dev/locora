import { Minus, Plus, ShoppingCart, Trash2 } from 'lucide-react'
import { Link } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatCurrency } from '@locora/utils'
import {
  Button,
  ConfirmDialog,
  EmptyState,
  ErrorState,
  LoadingState,
  PageHeader,
} from '@locora/ui'
import {
  useCart,
  useClearCart,
  useRemoveCartItem,
  useUpdateCartItem,
} from '@/features/orders/hooks/useOrders'
import { routes } from '@/app/router/routes'
import { useState } from 'react'

export function CartPage() {
  const cart = useCart()
  const updateQuantity = useUpdateCartItem()
  const removeItem = useRemoveCartItem()
  const clear = useClearCart()
  const [confirmClear, setConfirmClear] = useState(false)

  if (cart.isLoading) {
    return <LoadingState label="Loading your cart…" />
  }

  if (cart.error) {
    return <ErrorState message={errorMessage(cart.error)} onRetry={() => void cart.refetch()} />
  }

  const data = cart.data

  if (!data || data.items.length === 0) {
    return (
      <>
        <PageHeader title="Cart" description="Items you are about to order." />
        <EmptyState
          icon={ShoppingCart}
          title="Your cart is empty"
          description="Browse a store and add something you like."
          action={{
            label: 'Browse merchants',
            onClick: () => window.location.assign(routes.merchants),
          }}
        />
      </>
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
        title="Cart"
        description="Prices are confirmed server-side at checkout."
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

      <div className="rounded-lg border border-border bg-card">
        <ul className="divide-y divide-border">
          {data.items.map((item) => (
            <li key={item.id} className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center">
              <div className="min-w-0 flex-1">
                <p className="font-medium">{item.productName}</p>
                <p className="text-sm text-muted-foreground">{formatCurrency(item.unitPrice)} each</p>
              </div>

              <div className="flex items-center gap-2">
                <Button
                  size="icon"
                  variant="outline"
                  aria-label={`Decrease ${item.productName}`}
                  disabled={item.quantity <= 1}
                  onClick={() => change(item.id, item.quantity - 1)}
                >
                  <Minus className="size-4" />
                </Button>
                <span className="w-8 text-center text-sm font-medium">{item.quantity}</span>
                <Button
                  size="icon"
                  variant="outline"
                  aria-label={`Increase ${item.productName}`}
                  onClick={() => change(item.id, item.quantity + 1)}
                >
                  <Plus className="size-4" />
                </Button>

                <span className="ml-2 w-20 text-right text-sm font-semibold">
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

        <div className="flex flex-col gap-3 border-t border-border p-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <p className="text-xs uppercase tracking-wide text-muted-foreground">Subtotal</p>
            <p className="text-lg font-semibold">{formatCurrency(data.subtotal)}</p>
          </div>

          <Button asChild>
            <Link to={routes.checkout}>Continue to checkout</Link>
          </Button>
        </div>
      </div>
    </>
  )
}
