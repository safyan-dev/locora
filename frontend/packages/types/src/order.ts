import type { OrderStatus } from './enums'

export interface CartItem {
  id: string
  productId: string
  productName: string
  unitPrice: number
  quantity: number
}

export interface Cart {
  id: string
  customerId: string
  storeId: string
  items: CartItem[]
  subtotal: number
}

export interface OrderItem {
  id: string
  productId: string
  productName: string
  unitPrice: number
  quantity: number
  lineTotal: number
}

export interface Order {
  id: string
  customerId: string
  storeId: string
  orderNumber: string
  status: OrderStatus
  subtotal: number
  deliveryFee: number
  totalAmount: number
  deliveryAddress: string
  customerNotes: string | null
  createdAt: string
  updatedAt: string
  items: OrderItem[]
}

export interface OrderSummary {
  id: string
  orderNumber: string
  storeId: string
  status: OrderStatus
  totalAmount: number
  createdAt: string
}

export interface AddToCartRequest {
  productId: string
  quantity: number
}

export interface UpdateCartItemRequest {
  quantity: number
}

export interface PlaceOrderRequest {
  deliveryAddress: string
  customerNotes: string | null
  deliveryFee: number
}
