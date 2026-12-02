import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatCurrency } from '@locora/utils'
import { Button, ErrorState, Input, Label, LoadingState, PageHeader } from '@locora/ui'
import { useCart, usePlaceOrder } from '@/features/orders/hooks/useOrders'
import { routes } from '@/app/router/routes'

const DELIVERY_FEE = 2.99

export function CheckoutPage() {
  const cart = useCart()
  const placeOrder = usePlaceOrder()
  const navigate = useNavigate()

  const [address, setAddress] = useState('')
  const [notes, setNotes] = useState('')
  const [error, setError] = useState<string | null>(null)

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
        <PageHeader title="Checkout" />
        <ErrorState
          title="Your cart is empty"
          message="Add items to your cart before checking out."
          onRetry={() => void navigate(routes.merchants)}
        />
      </>
    )
  }

  const submit = () => {
    if (address.trim().length < 5) {
      setError('A delivery address is required.')
      return
    }

    setError(null)

    placeOrder.mutate(
      {
        deliveryAddress: address.trim(),
        customerNotes: notes.trim() ? notes.trim() : null,
        deliveryFee: DELIVERY_FEE,
      },
      {
        onSuccess: (order) => {
          toast.success(`Order ${order.orderNumber} placed`)
          void navigate(`/orders/${order.id}`)
        },
        onError: (mutationError) => setError(errorMessage(mutationError)),
      },
    )
  }

  return (
    <>
      <PageHeader title="Checkout" description="Confirm your delivery details." />

      <div className="grid gap-4 lg:grid-cols-[1.4fr_1fr]">
        <form
          className="space-y-4 rounded-lg border border-border bg-card p-5"
          onSubmit={(event) => {
            event.preventDefault()
            void submit()
          }}
        >
          <div className="space-y-1.5">
            <Label htmlFor="address">Delivery address</Label>
            <Input
              id="address"
              value={address}
              onChange={(event) => setAddress(event.target.value)}
              placeholder="Street, number, notes for the courier"
            />
          </div>

          <div className="space-y-1.5">
            <Label htmlFor="notes">Notes (optional)</Label>
            <Input
              id="notes"
              value={notes}
              onChange={(event) => setNotes(event.target.value)}
              placeholder="Ring twice"
            />
          </div>

          {error ? (
            <p className="rounded-md bg-destructive/10 px-3 py-2 text-sm text-destructive" role="alert">
              {error}
            </p>
          ) : null}

          <Button type="submit" className="w-full" disabled={placeOrder.isPending}>
            {placeOrder.isPending ? 'Placing order…' : 'Place order'}
          </Button>
        </form>

        <aside className="rounded-lg border border-border bg-card p-5">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            Summary
          </h2>

          <ul className="mt-3 space-y-2 text-sm">
            {data.items.map((item) => (
              <li key={item.id} className="flex justify-between gap-2">
                <span className="text-muted-foreground">
                  {item.quantity} × {item.productName}
                </span>
                <span>{formatCurrency(item.unitPrice * item.quantity)}</span>
              </li>
            ))}
          </ul>

          <dl className="mt-4 space-y-1 border-t border-border pt-3 text-sm">
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Subtotal</dt>
              <dd>{formatCurrency(data.subtotal)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Delivery</dt>
              <dd>{formatCurrency(DELIVERY_FEE)}</dd>
            </div>
            <div className="flex justify-between border-t border-border pt-2 font-semibold">
              <dt>Total</dt>
              <dd>{formatCurrency(data.subtotal + DELIVERY_FEE)}</dd>
            </div>
          </dl>
        </aside>
      </div>
    </>
  )
}
