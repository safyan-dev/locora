import type { HTMLAttributes } from 'react'
import { cn } from '@locora/utils'

export function Skeleton({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return <div className={cn('animate-pulse rounded-control bg-muted', className)} {...props} />
}
