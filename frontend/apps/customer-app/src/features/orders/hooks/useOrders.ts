import { useMutation, useQuery, useQueryClient, keepPreviousData } from '@tanstack/react-query'
import { useAuth } from '@locora/auth'
import { OrderStatus } from '@locora/types'
import type {
  AddToCartRequest,
  Cart,
  CartItem,
  PlaceOrderRequest,
  UpdateCartItemRequest,
} from '@locora/types'
import {
  addGuestItem,
  clearGuestCart,
  readGuestCart,
  readGuestItems,
  removeGuestItem,
  type GuestProduct,
  updateGuestQuantity,
} from '@/lib/guestCart'
import {
  addCartItem,
  cancelOrder,
  clearCart,
  fetchCart,
  fetchMyOrders,
  fetchOrder,
  placeOrder,
  removeCartItem,
  updateCartItem,
} from '../api/orders.api'

export const orderKeys = {
  cart: ['cart'] as const,
  // pageSize is part of the key: the header picker fetches page 1 with pageSize 1 and must
  // never serve that cache to the My Orders page, which reads page 1 with pageSize 20.
  myOrders: (page: number, pageSize: number) => ['orders', 'my', page, pageSize] as const,
  order: (orderId: string) => ['orders', 'detail', orderId] as const,
}

/**
 * The cart works before sign-in: guests get a cart kept on the device, signed-in users get
 * the server cart. Both are shaped identically so every page renders one code path.
 */
export function useCart() {
  const { isAuthenticated } = useAuth()

  return useQuery({
    queryKey: orderKeys.cart,
    queryFn: () => (isAuthenticated ? fetchCart() : Promise.resolve(readGuestCart())),
  })
}

/** Adding needs the product's store, name and price only for the guest cart. */
export interface AddCartItemInput {
  request: AddToCartRequest
  product?: GuestProduct
}

export function useAddCartItem() {
  const { isAuthenticated } = useAuth()
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async ({ request, product }: AddCartItemInput) => {
      if (isAuthenticated) {
        return addCartItem(request)
      }

      if (!product) {
        throw new Error('Product details are required for the guest cart.')
      }

      return addGuestItem(request.productId, product, request.quantity)
    },
    // Optimistic add: the cart badge and summary move the moment the shopper clicks, before
    // the server answers. The response replaces the cache; a failure rolls the row back and
    // the toast reports the error. Guests skip this — their cart is already device-local.
    onMutate: async ({ request, product }) => {
      if (!isAuthenticated || !product) {
        return undefined
      }

      await queryClient.cancelQueries({ queryKey: orderKeys.cart })
      const previous = queryClient.getQueryData<Cart>(orderKeys.cart)
      const base: Cart = previous ?? {
        id: 'optimistic',
        customerId: '',
        storeId: product.storeId,
        items: [],
        subtotal: 0,
      }

      const items: CartItem[] = base.items.some((item) => item.productId === request.productId)
        ? base.items.map((item) =>
            item.productId === request.productId
              ? { ...item, quantity: item.quantity + request.quantity }
              : item,
          )
        : [
            ...base.items,
            {
              id: `optimistic-${request.productId}`,
              productId: request.productId,
              productName: product.name,
              unitPrice: product.price,
              quantity: request.quantity,
            },
          ]

      queryClient.setQueryData<Cart>(orderKeys.cart, {
        ...base,
        items,
        subtotal: items.reduce((total, item) => total + item.unitPrice * item.quantity, 0),
      })

      return { previous }
    },
    onError: (_error, _variables, context) => {
      if (context?.previous) {
        queryClient.setQueryData(orderKeys.cart, context.previous)
      }
    },
    onSuccess: (cart) => queryClient.setQueryData(orderKeys.cart, cart),
  })
}

/** Optimistic quantity change: the row updates instantly and rolls back on failure. */
export function useUpdateCartItem() {
  const { isAuthenticated } = useAuth()
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async ({
      cartItemId,
      request,
    }: {
      cartItemId: string
      request: UpdateCartItemRequest
    }) =>
      isAuthenticated
        ? updateCartItem(cartItemId, request)
        : updateGuestQuantity(cartItemId, request.quantity),
    onMutate: async ({ cartItemId, request }) => {
      await queryClient.cancelQueries({ queryKey: orderKeys.cart })
      const previous = queryClient.getQueryData<Cart>(orderKeys.cart)

      if (previous) {
        queryClient.setQueryData<Cart>(orderKeys.cart, {
          ...previous,
          items: previous.items.map((item) =>
            item.id === cartItemId ? { ...item, quantity: request.quantity } : item,
          ),
        })
      }

      return { previous }
    },
    onError: (_error, _variables, context) => {
      if (context?.previous) {
        queryClient.setQueryData(orderKeys.cart, context.previous)
      }
    },
    onSuccess: (cart) => queryClient.setQueryData(orderKeys.cart, cart),
  })
}

/** Optimistic removal with rollback on failure. */
export function useRemoveCartItem() {
  const { isAuthenticated } = useAuth()
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (cartItemId: string) =>
      isAuthenticated ? removeCartItem(cartItemId) : removeGuestItem(cartItemId),
    onMutate: async (cartItemId) => {
      await queryClient.cancelQueries({ queryKey: orderKeys.cart })
      const previous = queryClient.getQueryData<Cart>(orderKeys.cart)

      if (previous) {
        queryClient.setQueryData<Cart>(orderKeys.cart, {
          ...previous,
          items: previous.items.filter((item) => item.id !== cartItemId),
        })
      }

      return { previous }
    },
    onError: (_error, _cartItemId, context) => {
      if (context?.previous) {
        queryClient.setQueryData(orderKeys.cart, context.previous)
      }
    },
    onSuccess: (cart) => queryClient.setQueryData(orderKeys.cart, cart),
  })
}

export function useClearCart() {
  const { isAuthenticated } = useAuth()
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async () => {
      if (isAuthenticated) {
        return clearCart()
      }

      clearGuestCart()
      return null
    },
    onSuccess: (cart) => queryClient.setQueryData(orderKeys.cart, cart),
  })
}

/**
 * Moves a device cart into the server cart once signed in. Runs at checkout, where the
 * shopper has just authenticated, so nothing is lost between browsing and ordering.
 */
export function useMergeGuestCart() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async () => {
      const items = readGuestItems()

      for (const item of items) {
        await addCartItem({ productId: item.productId, quantity: item.quantity })
      }

      clearGuestCart()
      return fetchCart()
    },
    onSuccess: (cart) => queryClient.setQueryData(orderKeys.cart, cart),
    onError: () => {
      void queryClient.invalidateQueries({ queryKey: orderKeys.cart })
    },
  })
}

export function usePlaceOrder() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: PlaceOrderRequest) => placeOrder(request),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: orderKeys.cart })
      void queryClient.invalidateQueries({ queryKey: ['orders', 'my'] })
    },
  })
}

export function useMyOrders(page = 1, pageSize = 20) {
  const { isAuthenticated } = useAuth()

  return useQuery({
    queryKey: orderKeys.myOrders(page, pageSize),
    queryFn: () => fetchMyOrders(page, pageSize),
    enabled: isAuthenticated,
    // Page flips keep the previous list on screen instead of collapsing to skeletons.
    placeholderData: keepPreviousData,
  })
}

export function useOrder(orderId: string) {
  return useQuery({
    queryKey: orderKeys.order(orderId),
    queryFn: () => fetchOrder(orderId),
    enabled: Boolean(orderId),
    // Keep the status badge current while the order is still moving through the kitchen;
    // Rejected and Cancelled are final, so there is nothing left to wait for.
    refetchInterval: (query) => {
      const order = query.state.data

      if (!order) {
        return false
      }

      return order.status === OrderStatus.Rejected || order.status === OrderStatus.Cancelled
        ? false
        : 10_000
    },
  })
}

export function useCancelOrder() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (orderId: string) => cancelOrder(orderId),
    onSuccess: (order) => {
      void queryClient.invalidateQueries({ queryKey: ['orders', 'my'] })
      queryClient.setQueryData(orderKeys.order(order.id), order)
    },
  })
}
