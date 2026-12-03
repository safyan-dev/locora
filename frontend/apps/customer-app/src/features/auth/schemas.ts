import { z } from 'zod'

/**
 * The customer app signs in shoppers only. Staff roles are not offered here: an operator belongs
 * in the admin app, and the services enforce the same boundary.
 */
export const loginSchema = z.object({
  email: z.string().trim().min(1, 'An email address is required').email('Enter a valid email address'),
  password: z.string().min(1, 'A password is required'),
})

export type LoginValues = z.infer<typeof loginSchema>

/** New accounts are created with the customer role; the server owns the role assignment. */
export const signupSchema = z.object({
  displayName: z.string().trim().max(80, 'Keep the name under 80 characters').optional(),
  email: z.string().trim().min(1, 'An email address is required').email('Enter a valid email address'),
  password: z
    .string()
    .min(8, 'Use at least 8 characters')
    .max(128, 'Keep the password under 128 characters'),
})

export type SignupValues = z.infer<typeof signupSchema>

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
