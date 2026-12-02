import { z } from 'zod'

/** Staff sign-in: the admin app never offers the customer role. */
export const adminLoginSchema = z.object({
  subject: z.string().trim().min(1, 'A subject identifier is required'),
  role: z.enum(['merchant', 'courier', 'admin']),
})

export type AdminLoginValues = z.infer<typeof adminLoginSchema>
