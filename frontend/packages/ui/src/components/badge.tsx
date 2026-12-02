import { cva, type VariantProps } from 'class-variance-authority'
import type { HTMLAttributes } from 'react'
import { cn } from '@locora/utils'

const badgeVariants = cva(
  'inline-flex items-center rounded-full border px-2.5 py-0.5 text-xs font-medium transition-colors',
  {
    variants: {
      variant: {
        default: 'border-transparent bg-primary/10 text-primary',
        secondary: 'border-transparent bg-secondary text-secondary-foreground',
        outline: 'border-border text-foreground',
        // Tints mix against the current surface and text colour, so they invert with the theme.
        success:
          'border-transparent bg-[color-mix(in_oklab,var(--color-success)_14%,var(--color-card))] text-[color-mix(in_oklab,var(--color-success)_78%,var(--color-foreground))]',
        warning:
          'border-transparent bg-[color-mix(in_oklab,var(--color-warning)_16%,var(--color-card))] text-[color-mix(in_oklab,var(--color-warning)_72%,var(--color-foreground))]',
        destructive: 'border-transparent bg-destructive/10 text-destructive',
        info:
          'border-transparent bg-[color-mix(in_oklab,var(--color-info)_14%,var(--color-card))] text-[color-mix(in_oklab,var(--color-info)_78%,var(--color-foreground))]',
      },
    },
    defaultVariants: { variant: 'default' },
  },
)

interface BadgeProps
  extends HTMLAttributes<HTMLSpanElement>,
    VariantProps<typeof badgeVariants> {}

export function Badge({ className, variant, ...props }: BadgeProps) {
  return <span className={cn(badgeVariants({ variant }), className)} {...props} />
}

export { badgeVariants }
