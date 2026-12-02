import { z } from 'zod'

/**
 * The customer app signs in shoppers only. Staff roles are not offered here: an operator belongs
 * in the admin app, and the services enforce the same boundary.
 */
export const loginSchema = z.object({
  subject: z.string().trim().min(1, 'A subject identifier is required'),
})

export type LoginValues = z.infer<typeof loginSchema>

/** Mirrors PlaceOrderCommand: address required, notes optional, fee not client-controlled. */
export const checkoutSchema = z.object({
  deliveryAddress: z
    .string()
    .trim()
    .min(5, 'Enter a delivery address')
    .max(300, 'Keep the address under 300 characters'),
  customerNotes: z.string().trim().max(1000, 'Keep notes under 1000 characters').optional(),
})

export type CheckoutValues = z.infer<typeof checkoutSchema>
