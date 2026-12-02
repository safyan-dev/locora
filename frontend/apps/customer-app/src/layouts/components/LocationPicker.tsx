import { useState } from 'react'
import { Check, ChevronDown, MapPin } from 'lucide-react'
import { useAuth } from '@locora/auth'
import {
  Button,
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  Input,
  Label,
} from '@locora/ui'
import { useMyOrders, useOrder } from '@/features/orders/hooks/useOrders'
import { readDeliveryAddress, saveDeliveryAddress } from '@/lib/deliveryAddress'

/**
 * "Deliver to" control. The address the shopper typed is remembered locally and pre-fills
 * checkout; the latest order's address is used as the initial value when nothing is stored.
 */
export function LocationPicker({ variant = 'default' }: { variant?: 'default' | 'compact' }) {
  const { isAuthenticated } = useAuth()
  const orders = useMyOrders(1, 1)
  // OrderSummary omits the address, so the newest order's detail supplies the default.
  const latestOrder = useOrder(isAuthenticated ? (orders.data?.items[0]?.id ?? '') : '')
  const [open, setOpen] = useState(false)
  const [stored, setStored] = useState<string | null>(readDeliveryAddress)
  const [draft, setDraft] = useState(stored ?? '')

  const lastOrderAddress = latestOrder.data?.deliveryAddress
  const label = stored ?? lastOrderAddress ?? null

  const save = () => {
    const value = draft.trim()
    saveDeliveryAddress(value || null)
    setStored(value || null)
    setOpen(false)
  }

  return (
    <>
      <button
        type="button"
        onClick={() => {
          setDraft(label ?? '')
          setOpen(true)
        }}
        className="flex min-w-0 items-center gap-1.5 rounded-md px-2 py-1.5 text-left text-sm transition-colors hover:bg-muted focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
        aria-label={label ? `Deliver to ${label}. Change address` : 'Set delivery address'}
      >
        {variant === 'compact' ? (
          <>
            <span className="block max-w-32 truncate font-medium sm:max-w-44">
              {label ?? 'Set location'}
            </span>
            <ChevronDown className="size-3.5 shrink-0 text-muted-foreground" aria-hidden />
          </>
        ) : (
          <>
            <MapPin className="size-4 shrink-0 text-primary" aria-hidden />
            <span className="min-w-0">
              <span className="block text-2xs uppercase tracking-wide text-muted-foreground">
                Deliver to
              </span>
              <span className="block max-w-40 truncate font-medium sm:max-w-56">
                {label ?? 'Choose address'}
              </span>
            </span>
          </>
        )}
      </button>

      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Delivery address</DialogTitle>
            <DialogDescription>
              Saved on this device. It pre-fills the address at checkout — orders are always
              confirmed against the address you enter there.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-1.5">
            <Label htmlFor="delivery-address">Address</Label>
            <Input
              id="delivery-address"
              value={draft}
              onChange={(event) => setDraft(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === 'Enter') {
                  event.preventDefault()
                  save()
                }
              }}
              placeholder="Street, number, apartment"
              autoFocus
            />
          </div>

          {lastOrderAddress && !stored ? (
            <p className="text-xs text-muted-foreground">
              Last order was delivered to <span className="font-medium">{lastOrderAddress}</span>.
            </p>
          ) : null}

          {!isAuthenticated ? (
            <p className="text-xs text-muted-foreground">
              Sign in to see previous delivery addresses.
            </p>
          ) : null}

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              onClick={() => {
                setDraft('')
                save()
              }}
            >
              Clear
            </Button>
            <Button type="button" onClick={save}>
              <Check className="size-4" />
              Use this address
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  )
}
