import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { AddToCartRequest, PlaceOrderRequest, UpdateCartItemRequest } from '@locora/types'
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
  myOrders: (page: number) => ['orders', 'my', page] as const,
  order: (orderId: string) => ['orders', 'detail', orderId] as const,
}

export function useCart() {
  return useQuery({ queryKey: orderKeys.cart, queryFn: fetchCart })
}

export function useAddCartItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: AddToCartRequest) => addCartItem(request),
    onSuccess: (cart) => queryClient.setQueryData(orderKeys.cart, cart),
  })
}

export function useUpdateCartItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ cartItemId, request }: { cartItemId: string; request: UpdateCartItemRequest }) =>
      updateCartItem(cartItemId, request),
    onSuccess: (cart) => queryClient.setQueryData(orderKeys.cart, cart),
  })
}

export function useRemoveCartItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (cartItemId: string) => removeCartItem(cartItemId),
    onSuccess: (cart) => queryClient.setQueryData(orderKeys.cart, cart),
  })
}

export function useClearCart() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: clearCart,
    onSuccess: (cart) => queryClient.setQueryData(orderKeys.cart, cart),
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
  return useQuery({
    queryKey: orderKeys.myOrders(page),
    queryFn: () => fetchMyOrders(page, pageSize),
  })
}

export function useOrder(orderId: string) {
  return useQuery({
    queryKey: orderKeys.order(orderId),
    queryFn: () => fetchOrder(orderId),
    enabled: Boolean(orderId),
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
