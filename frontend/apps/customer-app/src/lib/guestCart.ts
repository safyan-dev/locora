import type { Cart, CartItem } from '@locora/types'

const STORAGE_KEY = 'locora.guestCart'

interface GuestCartItem {
  id: string
  productId: string
  productName: string
  unitPrice: number
  quantity: number
}

interface GuestCartState {
  storeId: string
  items: GuestCartItem[]
}

function read(): GuestCartState | null {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY)
    return raw ? (JSON.parse(raw) as GuestCartState) : null
  } catch {
    return null
  }
}

function write(state: GuestCartState | null): void {
  try {
    if (state === null || state.items.length === 0) {
      window.localStorage.removeItem(STORAGE_KEY)
    } else {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(state))
    }
  } catch {
    // Storage can be unavailable in private modes; the cart then lasts for this page view.
  }
}

/** The guest cart in the same shape as the server cart, so pages need no special case. */
export function toCart(state: GuestCartState | null): Cart | null {
  if (state === null || state.items.length === 0) {
    return null
  }

  const items: CartItem[] = state.items
  const subtotal = items.reduce((total, item) => total + item.unitPrice * item.quantity, 0)

  return {
    id: 'guest-cart',
    customerId: 'guest',
    storeId: state.storeId,
    items,
    subtotal,
  }
}

export function readGuestCart(): Cart | null {
  return toCart(read())
}

export interface GuestProduct {
  storeId: string
  name: string
  price: number
}

export function addGuestItem(productId: string, product: GuestProduct, quantity = 1): Cart {
  const state = read()

  if (state && state.storeId !== product.storeId) {
    throw new Error(
      'Your cart holds items from another store. A cart can only contain one store’s items — clear it before adding these.',
    )
  }

  const next: GuestCartState = state ?? { storeId: product.storeId, items: [] }
  const existing = next.items.find((item) => item.productId === productId)

  if (existing) {
    // Same accumulate semantics as the server cart, so guest and signed-in behaviour match.
    existing.quantity += quantity
  } else {
    next.items.push({
      id: crypto.randomUUID(),
      productId,
      productName: product.name,
      unitPrice: product.price,
      quantity,
    })
  }

  write(next)
  return toCart(next)!
}

export function updateGuestQuantity(cartItemId: string, quantity: number): Cart | null {
  const state = read()

  if (!state) {
    return null
  }

  const item = state.items.find((entry) => entry.id === cartItemId)

  if (item) {
    item.quantity = quantity
  }

  write(state)
  return toCart(state)
}

export function removeGuestItem(cartItemId: string): Cart | null {
  const state = read()

  if (!state) {
    return null
  }

  state.items = state.items.filter((entry) => entry.id !== cartItemId)
  write(state)
  return toCart(state)
}

export function clearGuestCart(): void {
  write(null)
}

export function readGuestItems(): GuestCartItem[] {
  return read()?.items ?? []
}
