import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ChevronRight } from 'lucide-react'
import { cn } from '@locora/utils'

import type { VerticalMeta } from './verticalMeta'

export interface Crumb {
  label: string
  to?: string
}

/** Breadcrumb used by every marketplace page below the home page. */
export function Breadcrumbs({ items, className }: { items: Crumb[]; className?: string }) {
  return (
    <nav aria-label="Breadcrumb" className={cn('min-w-0', className)}>
      <ol className="flex flex-wrap items-center gap-1 text-xs text-muted-foreground">
        {items.map((item, index) => {
          const last = index === items.length - 1

          return (
            <li key={`${item.label}-${index}`} className="flex items-center gap-1">
              {index > 0 ? <ChevronRight className="size-3 shrink-0" aria-hidden /> : null}
              {item.to && !last ? (
                <Link to={item.to} className="transition-colors hover:text-foreground">
                  {item.label}
                </Link>
              ) : (
                <span className={last ? 'font-medium text-foreground' : undefined}>{item.label}</span>
              )}
            </li>
          )
        })}
      </ol>
    </nav>
  )
}

export function VerticalHeader({
  vertical,
  children,
}: {
  vertical: VerticalMeta
  children?: ReactNode
}) {
  return (
    <header className="space-y-4">
      <Breadcrumbs items={[{ label: 'Home', to: '/' }, { label: vertical.title }]} />
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">{vertical.title}</h1>
          <p className="mt-1 text-sm text-muted-foreground">{vertical.tagline}</p>
        </div>
        {children}
      </div>
    </header>
  )
}
