import { z } from 'zod'

const merchantType = z.enum(['1', '2', '3'])

/** Mirrors CreateMerchantCommand / UpdateMerchantCommand. */
export const merchantSchema = z.object({
  name: z.string().trim().min(1, 'Name is required').max(150, 'Keep the name under 150 characters'),
  description: z.string().trim().max(1000, 'Keep the description under 1000 characters'),
  merchantType,
  email: z.string().trim().min(1, 'Email is required').email('Enter a valid email').max(256),
  phoneNumber: z
    .string()
    .trim()
    .min(1, 'Phone is required')
    .max(32, 'Keep the phone under 32 characters'),
  // Empty string clears the image on the server.
  imageUrl: z.string().trim().max(500, 'Keep the image URL under 500 characters'),
})

export type MerchantValues = z.infer<typeof merchantSchema>

/** Mirrors CreateStoreCommand. TimeOnly is serialised as HH:mm:ss. */
export const storeSchema = z.object({
  name: z.string().trim().min(1, 'Name is required').max(150),
  address: z.string().trim().min(1, 'Address is required').max(300),
  openingTime: z.string().optional(),
  closingTime: z.string().optional(),
})

export type StoreValues = z.infer<typeof storeSchema>

export const categorySchema = z.object({
  name: z.string().trim().min(1, 'Name is required').max(150),
  description: z.string().trim().max(1000).optional(),
})

export type CategoryValues = z.infer<typeof categorySchema>

/** Mirrors CreateProductCommand: price must be strictly positive. */
export const productSchema = z.object({
  name: z.string().trim().min(1, 'Name is required').max(150),
  description: z.string().trim().max(2000),
  // Kept as a string for the input; validated and converted on submit.
  price: z
    .string()
    .trim()
    .min(1, 'Enter a price')
    .refine((value) => Number.isFinite(Number(value)), 'Enter a valid number')
    .refine((value) => Number(value) > 0, 'Price must be greater than zero'),
  categoryId: z.string().trim().min(1, 'Choose a category'),
  // Empty string clears the image on the server.
  imageUrl: z.string().trim().max(500, 'Keep the image URL under 500 characters'),
})

export type ProductValues = z.infer<typeof productSchema>

/** Create-delivery is only used for orders that have no delivery record. */
export const deliverySchema = z.object({
  orderId: z.string().trim().uuid('Enter a valid order id'),
  pickupAddress: z.string().trim().min(1, 'Pickup address is required').max(300),
  deliveryAddress: z.string().trim().min(1, 'Delivery address is required').max(300),
})

export type DeliveryValues = z.infer<typeof deliverySchema>

export const courierSchema = z.object({
  name: z.string().trim().min(1, 'Name is required').max(150),
  phoneNumber: z.string().trim().min(1, 'Phone is required').max(32),
})

export type CourierValues = z.infer<typeof courierSchema>
