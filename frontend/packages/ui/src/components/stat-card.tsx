import type { LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'
import { cn } from '@locora/utils'
import { Card } from './card'
import { Skeleton } from './skeleton'

interface StatCardProps {
  label: string
  value: string | number
  /** Supporting line under the value, e.g. a trend, a count or a neutral hint. */
  hint?: ReactNode
  icon?: LucideIcon
  isLoading?: boolean | undefined
  className?: string | undefined
}

export function StatCard({ label, value, hint, icon: Icon, isLoading, className }: StatCardProps) {
  return (
    <Card className={cn('p-5', className)}>
      <div className="flex items-center gap-2.5">
        {Icon ? (
          <span className="flex size-9 items-center justify-center rounded-control bg-primary-subtle text-primary">
            <Icon className="size-4" aria-hidden />
          </span>
        ) : null}
        <p className="text-sm text-muted-foreground">{label}</p>
      </div>

      <div className="mt-3">
        {isLoading ? (
          <Skeleton className="h-8 w-24" />
        ) : (
          <p className="text-xl font-semibold tabular-nums tracking-tight">{value}</p>
        )}
        {hint ? <div className="mt-1 text-xs text-muted-foreground">{hint}</div> : null}
      </div>
    </Card>
  )
}
