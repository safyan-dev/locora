export const Roles = {
  Customer: 'customer',
  Merchant: 'merchant',
  Courier: 'courier',
  Admin: 'admin',
} as const

export type Role = (typeof Roles)[keyof typeof Roles]

export const roleOptions = [
  { value: Roles.Customer, label: 'Customer' },
  { value: Roles.Merchant, label: 'Merchant' },
  { value: Roles.Courier, label: 'Courier' },
  { value: Roles.Admin, label: 'Admin' },
] as const

/** Roles that operate the platform rather than shop on it. */
export const staffRoleOptions = roleOptions.filter((option) => option.value !== Roles.Customer)

export function hasRole(roles: readonly string[], required: string | readonly string[]): boolean {
  const wanted = Array.isArray(required) ? required : [required]
  return wanted.some((role) => roles.includes(role))
}
