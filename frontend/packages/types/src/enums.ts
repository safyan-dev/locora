/** Numeric values match the backend enums exactly. */
export enum MerchantType {
  Restaurant = 1,
  Grocery = 2,
  Pharmacy = 3,
}

export enum MerchantStatus {
  Pending = 1,
  Active = 2,
  Suspended = 3,
}

export enum OrderStatus {
  Pending = 1,
  Confirmed = 2,
  Rejected = 3,
  Preparing = 4,
  Ready = 5,
  Cancelled = 6,
}

export enum DeliveryStatus {
  Pending = 1,
  Assigned = 2,
  PickedUp = 3,
  InTransit = 4,
  Delivered = 5,
  Failed = 6,
}

export const merchantTypeLabels: Record<MerchantType, string> = {
  [MerchantType.Restaurant]: 'Restaurant',
  [MerchantType.Grocery]: 'Grocery',
  [MerchantType.Pharmacy]: 'Pharmacy',
}

export const merchantStatusLabels: Record<MerchantStatus, string> = {
  [MerchantStatus.Pending]: 'Pending',
  [MerchantStatus.Active]: 'Active',
  [MerchantStatus.Suspended]: 'Suspended',
}

export const orderStatusLabels: Record<OrderStatus, string> = {
  [OrderStatus.Pending]: 'Pending',
  [OrderStatus.Confirmed]: 'Confirmed',
  [OrderStatus.Rejected]: 'Rejected',
  [OrderStatus.Preparing]: 'Preparing',
  [OrderStatus.Ready]: 'Ready',
  [OrderStatus.Cancelled]: 'Cancelled',
}

export const deliveryStatusLabels: Record<DeliveryStatus, string> = {
  [DeliveryStatus.Pending]: 'Pending',
  [DeliveryStatus.Assigned]: 'Assigned',
  [DeliveryStatus.PickedUp]: 'Picked up',
  [DeliveryStatus.InTransit]: 'In transit',
  [DeliveryStatus.Delivered]: 'Delivered',
  [DeliveryStatus.Failed]: 'Failed',
}

const merchantTypeValues: MerchantType[] = [
  MerchantType.Restaurant,
  MerchantType.Grocery,
  MerchantType.Pharmacy,
]

const merchantStatusValues: MerchantStatus[] = [
  MerchantStatus.Pending,
  MerchantStatus.Active,
  MerchantStatus.Suspended,
]

const orderStatusValues: OrderStatus[] = [
  OrderStatus.Pending,
  OrderStatus.Confirmed,
  OrderStatus.Rejected,
  OrderStatus.Preparing,
  OrderStatus.Ready,
  OrderStatus.Cancelled,
]

const deliveryStatusValues: DeliveryStatus[] = [
  DeliveryStatus.Pending,
  DeliveryStatus.Assigned,
  DeliveryStatus.PickedUp,
  DeliveryStatus.InTransit,
  DeliveryStatus.Delivered,
  DeliveryStatus.Failed,
]

export const merchantTypeOptions = merchantTypeValues.map((value) => ({
  value,
  label: merchantTypeLabels[value],
}))

export const merchantStatusOptions = merchantStatusValues.map((value) => ({
  value,
  label: merchantStatusLabels[value],
}))

export const orderStatusOptions = orderStatusValues.map((value) => ({
  value,
  label: orderStatusLabels[value],
}))

export const deliveryStatusOptions = deliveryStatusValues.map((value) => ({
  value,
  label: deliveryStatusLabels[value],
}))
