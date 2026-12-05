import type { LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'
import { Loader2 } from 'lucide-react'
import { cn } from '@locora/utils'
import { Button } from './button'

interface EmptyStateProps {
  icon?: LucideIcon | undefined
  title: string
  description?: string | undefined
  action?: { label: string; onClick: () => void } | undefined
  /** Extra content under the action, such as links that give the empty state a way forward. */
  children?: ReactNode | undefined
  className?: string | undefined
}

export function EmptyState({
  icon: Icon,
  title,
  description,
  action,
  children,
  className,
}: EmptyStateProps) {
  return (
    <div
      className={cn(
        'flex flex-col items-center justify-center gap-3 rounded-card border border-dashed border-border bg-muted/30 px-6 py-14 text-center',
        className,
      )}
    >
      {Icon ? (
        <span className="flex size-11 items-center justify-center rounded-full bg-muted text-muted-foreground">
          <Icon className="size-5" />
        </span>
      ) : null}

      <div className="space-y-1">
        <p className="text-sm font-medium text-foreground">{title}</p>
        {description ? (
          <p className="max-w-sm text-sm text-muted-foreground">{description}</p>
        ) : null}
      </div>

      {action ? (
        <Button size="sm" variant="outline" onClick={action.onClick}>
          {action.label}
        </Button>
      ) : null}

      {children ? <div className="pt-1">{children}</div> : null}
    </div>
  )
}

interface LoadingStateProps {
  label?: string | undefined
  className?: string | undefined
}

export function LoadingState({ label = 'Loading…', className }: LoadingStateProps) {
  return (
    <div
      className={cn(
        // A stable minimum height keeps full-page swaps from collapsing the layout while
        // the real content loads.
        'flex min-h-[320px] items-center justify-center gap-2 px-6 py-14 text-sm text-muted-foreground',
        className,
      )}
      role="status"
      aria-live="polite"
    >
      <Loader2 className="size-4 animate-spin" />
      {label}
    </div>
  )
}

interface ErrorStateProps {
  title?: string | undefined
  message: string
  onRetry?: (() => void) | undefined
  className?: string | undefined
}

export function ErrorState({
  title = 'Could not load data',
  message,
  onRetry,
  className,
}: ErrorStateProps) {
  return (
    <div
      className={cn(
        'flex flex-col items-center justify-center gap-3 rounded-card border border-destructive/30 bg-destructive/5 px-6 py-14 text-center',
        className,
      )}
      role="alert"
    >
      <div className="space-y-1">
        <p className="text-sm font-medium text-destructive">{title}</p>
        <p className="max-w-sm text-sm text-muted-foreground">{message}</p>
      </div>

      {onRetry ? (
        <Button size="sm" variant="outline" onClick={onRetry}>
          Try again
        </Button>
      ) : null}
    </div>
  )
}
