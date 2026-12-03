import { z } from 'zod'

/** Staff sign-in with Identity credentials. The admin app never signs customers in. */
export const adminLoginSchema = z.object({
  email: z.string().trim().min(1, 'An email address is required').email('Enter a valid email address'),
  password: z.string().min(1, 'A password is required'),
})

export type AdminLoginValues = z.infer<typeof adminLoginSchema>
