import type {
  AddToCartRequest,
  Cart,
  Order,
  OrderSummary,
  PagedResult,
  PlaceOrderRequest,
  UpdateCartItemRequest,
} from '@locora/types'
import { api } from '@/lib/api'
import { patch, post, remove } from '@/lib/http'

export function fetchCart(): Promise<Cart | null> {
  return api
    .get<Cart | null>('/api/cart', {
      validateStatus: (status) => (status >= 200 && status < 300) || status === 204,
      transformResponse: (raw: string) => (raw ? (JSON.parse(raw) as Cart) : null),
    })
    .then((response) => response.data)
}

export function addCartItem(request: AddToCartRequest) {
  return post<Cart, AddToCartRequest>('/api/cart/items', request)
}

export function updateCartItem(cartItemId: string, request: UpdateCartItemRequest) {
  return patch<Cart, UpdateCartItemRequest>(`/api/cart/items/${cartItemId}`, request)
}

export function removeCartItem(cartItemId: string) {
  return remove<Cart>(`/api/cart/items/${cartItemId}`)
}

export function clearCart() {
  return remove<Cart>('/api/cart')
}

export function placeOrder(request: PlaceOrderRequest) {
  return post<Order, PlaceOrderRequest>('/api/orders', request)
}

export function fetchOrder(orderId: string) {
  return api.get<Order>(`/api/orders/${orderId}`).then((response) => response.data)
}

export function fetchMyOrders(page = 1, pageSize = 20) {
  return api
    .get<PagedResult<OrderSummary>>('/api/orders/my', { params: { page, pageSize } })
    .then((response) => response.data)
}

export function cancelOrder(orderId: string) {
  return patch<Order, undefined>(`/api/orders/${orderId}/cancel`)
}
