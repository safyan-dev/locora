import type { ComponentProps } from 'react'
import { cn } from '@locora/utils'

export function Input({ className, type, ...props }: ComponentProps<'input'>) {
  return (
    <input
      type={type}
      className={cn(
        'flex h-control w-full rounded-control border border-input bg-card px-3 text-sm',
        'transition-colors duration-(--duration-fast)',
        'placeholder:text-muted-foreground',
        'focus-visible:border-primary focus-visible:outline-2 focus-visible:outline-offset-0 focus-visible:outline-ring',
        'disabled:cursor-not-allowed disabled:bg-muted disabled:opacity-60',
        'aria-invalid:border-destructive aria-invalid:focus-visible:outline-destructive',
        // 16px on small screens prevents iOS Safari from zooming the viewport on focus.
        'max-sm:text-base',
        className,
      )}
      {...props}
    />
  )
}
