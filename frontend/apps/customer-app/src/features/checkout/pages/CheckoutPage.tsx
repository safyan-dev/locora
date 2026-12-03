import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Banknote, UtensilsCrossed } from 'lucide-react'
import { toast } from 'sonner'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { errorMessage, isApiRequestError } from '@locora/api-client'
import { applyServerErrors, FormError, TextField } from '@locora/forms'
import { cn, formatCurrency } from '@locora/utils'
import { Button, ErrorState, LoadingState } from '@locora/ui'
import { useCart, useMergeGuestCart, usePlaceOrder } from '@/features/orders/hooks/useOrders'
import { celebrateOrderPlaced } from '@/lib/celebrate'
import { routes } from '@/app/router/routes'
import { readDeliveryAddress } from '@/lib/deliveryAddress'
import { readGuestItems } from '@/lib/guestCart'
import { DELIVERY_FEE } from '@/lib/pricing'
import { checkoutSchema, type CheckoutValues } from '@/features/auth/schemas'

interface CheckoutOption {
  value: string
  label: string
  description: string
  icon: React.ComponentType<{ className?: string }>
}

const DELIVERY_METHODS: CheckoutOption[] = [
  {
    value: 'standard',
    label: 'Standard delivery',
    description: `Courier to your door · ${formatCurrency(DELIVERY_FEE)}`,
    icon: UtensilsCrossed,
  },
]

const PAYMENT_METHODS: CheckoutOption[] = [
  {
    value: 'cash-on-delivery',
    label: 'Cash on delivery',
    description: 'Pay the courier when your order arrives',
    icon: Banknote,
  },
]

function OptionGroup({
  name,
  options,
  value,
  onChange,
}: {
  name: string
  options: CheckoutOption[]
  value: string
  onChange: (value: string) => void
}) {
  return (
    <div className="mt-4 space-y-2" role="radiogroup" aria-label={name}>
      {options.map((option) => {
        const checked = option.value === value
        const Icon = option.icon

        return (
          <label
            key={option.value}
            className={cn(
              'flex cursor-pointer items-center gap-3 rounded-control border p-4 transition-colors',
              checked
                ? 'border-primary bg-primary-subtle'
                : 'border-border bg-background hover:border-border-strong',
            )}
          >
            <input
              type="radio"
              name={name}
              value={option.value}
              checked={checked}
              onChange={() => onChange(option.value)}
              className="accent-primary"
            />
            <span
              className={cn(
                'flex size-9 shrink-0 items-center justify-center rounded-control',
                checked ? 'bg-primary/10 text-primary' : 'bg-muted text-muted-foreground',
              )}
            >
              <Icon className="size-4" aria-hidden />
            </span>
            <span className="min-w-0">
              <span className="block text-sm font-medium">{option.label}</span>
              <span className="block text-xs text-muted-foreground">{option.description}</span>
            </span>
          </label>
        )
      })}
    </div>
  )
}

export function CheckoutPage() {
  const cart = useCart()
  const placeOrder = usePlaceOrder()
  const mergeGuestCart = useMergeGuestCart()
  const navigate = useNavigate()
  const [mergeFailed, setMergeFailed] = useState(false)
  const mergeStarted = useRef(false)
  const [deliveryMethod, setDeliveryMethod] = useState(DELIVERY_METHODS[0]!.value)
  const [paymentMethod, setPaymentMethod] = useState(PAYMENT_METHODS[0]!.value)

  // Items added before sign-in live on the device; push them into the server cart once,
  // as the shopper lands here authenticated. The ref stops StrictMode's double effect.
  const merging = cart.data === null && readGuestItems().length > 0 && !mergeFailed

  useEffect(() => {
    if (mergeStarted.current || mergeGuestCart.isPending || mergeGuestCart.isSuccess) {
      return
    }

    if (readGuestItems().length === 0) {
      return
    }

    mergeStarted.current = true
    mergeGuestCart.mutate(undefined, { onError: () => setMergeFailed(true) })
  }, [mergeGuestCart])

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<CheckoutValues>({
    resolver: zodResolver(checkoutSchema),
    defaultValues: { deliveryAddress: readDeliveryAddress() ?? '', customerNotes: '' },
  })

  if (cart.isLoading || merging || mergeGuestCart.isPending) {
    return (
      <LoadingState label={merging ? 'Moving your cart to your account…' : 'Loading your cart…'} />
    )
  }

  if (mergeFailed) {
    return (
      <ErrorState
        title="Your saved cart could not be moved to your account"
        message="It may hold items from a store your account's cart already uses. Open your cart, clear it, and add the items again."
        onRetry={() => void navigate(routes.cart)}
      />
    )
  }

  if (cart.error) {
    return <ErrorState message={errorMessage(cart.error)} onRetry={() => void cart.refetch()} />
  }

  const data = cart.data

  if (!data || data.items.length === 0) {
    return (
      <ErrorState
        title="Your cart is empty"
        message="Add items to your cart before checking out."
        onRetry={() => void navigate(routes.merchants)}
      />
    )
  }

  const onSubmit = handleSubmit((values) => {
    placeOrder.mutate(
      {
        deliveryAddress: values.deliveryAddress,
        customerNotes: values.customerNotes?.trim() ? values.customerNotes.trim() : null,
      },
      {
        onSuccess: (order) => {
          celebrateOrderPlaced()
          toast.success(`Order ${order.orderNumber} placed`)
          void navigate(`/orders/${order.id}`, { state: { justPlaced: true } })
        },
        onError: (mutationError) => {
          const details = isApiRequestError(mutationError) ? mutationError.details : undefined

          // Field-level problems from ProblemDetails go to the matching input.
          if (!applyServerErrors(details, setError)) {
            setError('root', { type: 'server', message: errorMessage(mutationError) })
          }
        },
      },
    )
  })

  return (
    <form
      className="grid gap-4 lg:grid-cols-[1.4fr_1fr] lg:items-start"
      onSubmit={(event) => {
        event.preventDefault()
        void onSubmit()
      }}
      noValidate
    >
      <div className="space-y-4">
        <section className="rounded-card border border-border bg-card p-5">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            <span className="text-primary">1</span> · Delivery address
          </h2>

          <div className="mt-4 space-y-4">
            <TextField
              id="deliveryAddress"
              label="Address"
              placeholder="Street, number, apartment"
              error={errors.deliveryAddress}
              {...register('deliveryAddress')}
            />

            <TextField
              id="customerNotes"
              label="Notes for the courier (optional)"
              placeholder="Ring twice"
              error={errors.customerNotes}
              {...register('customerNotes')}
            />
          </div>
        </section>

        <section className="rounded-card border border-border bg-card p-5">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            <span className="text-primary">2</span> · Delivery method
          </h2>

          <OptionGroup
            name="Delivery method"
            options={DELIVERY_METHODS}
            value={deliveryMethod}
            onChange={setDeliveryMethod}
          />
        </section>

        <section className="rounded-card border border-border bg-card p-5">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            <span className="text-primary">3</span> · Payment method
          </h2>

          <OptionGroup
            name="Payment method"
            options={PAYMENT_METHODS}
            value={paymentMethod}
            onChange={setPaymentMethod}
          />

          <p className="mt-3 text-xs text-muted-foreground">
            No payment is collected online — the courier collects it at the door.
          </p>
        </section>
      </div>

      <aside className="rounded-card border border-border bg-card p-5 lg:sticky lg:top-6">
        <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
          Order summary
        </h2>

        <ul className="mt-4 space-y-3">
          {data.items.map((item) => (
            <li key={item.id} className="flex items-center gap-3">
              <span className="flex size-9 shrink-0 items-center justify-center rounded-control bg-primary/10 text-primary">
                <UtensilsCrossed className="size-4" aria-hidden />
              </span>
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-medium">{item.productName}</p>
                <p className="text-xs text-muted-foreground">
                  {item.quantity} × {formatCurrency(item.unitPrice)}
                </p>
              </div>
              <span className="text-sm font-semibold">
                {formatCurrency(item.unitPrice * item.quantity)}
              </span>
            </li>
          ))}
        </ul>

        <dl className="mt-4 space-y-1 border-t border-border pt-3 text-sm">
          <div className="flex justify-between">
            <dt className="text-muted-foreground">Subtotal</dt>
            <dd>{formatCurrency(data.subtotal)}</dd>
          </div>
          <div className="flex justify-between">
            <dt className="text-muted-foreground">Delivery fee</dt>
            <dd>{formatCurrency(DELIVERY_FEE)}</dd>
          </div>
          <div className="flex justify-between border-t border-border pt-2 text-base font-semibold">
            <dt>Total</dt>
            <dd>{formatCurrency(data.subtotal + DELIVERY_FEE)}</dd>
          </div>
        </dl>

        <FormError message={errors.root?.message} className="mt-3" />

        <Button
          type="submit"
          size="lg"
          className="mt-4 w-full"
          isLoading={placeOrder.isPending}
          loadingText="Placing order"
        >
          Place order
        </Button>
      </aside>
    </form>
  )
}
