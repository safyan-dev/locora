import type { LucideIcon } from 'lucide-react'
import { cn } from '@locora/utils'
import { Card } from './card'
import { Skeleton } from './skeleton'

interface StatCardProps {
  label: string
  value: string | number
  hint?: string | undefined
  icon?: LucideIcon
  isLoading?: boolean | undefined
  className?: string | undefined
}

export function StatCard({ label, value, hint, icon: Icon, isLoading, className }: StatCardProps) {
  return (
    <Card className={cn('p-5', className)}>
      <div className="flex items-start justify-between gap-3">
        <div className="space-y-1">
          <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">{label}</p>
          {isLoading ? (
            <Skeleton className="h-8 w-16" />
          ) : (
            <p className="text-2xl font-semibold tracking-tight">{value}</p>
          )}
          {hint ? <p className="text-xs text-muted-foreground">{hint}</p> : null}
        </div>

        {Icon ? (
          <span className="flex size-9 items-center justify-center rounded-md bg-primary/10 text-primary">
            <Icon className="size-4" />
          </span>
        ) : null}
      </div>
    </Card>
  )
}
