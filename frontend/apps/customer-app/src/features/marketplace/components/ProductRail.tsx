import type { ReactNode } from 'react'
import { MarketplaceProductCard } from './MarketplaceProductCard'
import { Skeleton } from '@locora/ui'
import type { VerticalProduct } from '../hooks/useVerticalProducts'

/**
 * A titled horizontal rail of product cards with quick-add. Used by the home page, product
 * detail cross-sells, cart suggestions — anywhere a handful of products earns a scroll.
 * Renders nothing when there is nothing to show, unless it is loading.
 */
export function ProductRail({
  id,
  title,
  description,
  icon,
  products,
  addingId,
  onAdd,
  showSeller = true,
  action,
  isLoading = false,
  skeletonCount = 5,
}: {
  id: string
  title: string
  description?: string
  icon?: ReactNode
  products: VerticalProduct[]
  addingId: string | null
  onAdd: (product: VerticalProduct) => void
  showSeller?: boolean
  action?: ReactNode
  isLoading?: boolean
  skeletonCount?: number
}) {
  if (!isLoading && products.length === 0) {
    return null
  }

  return (
    <section aria-labelledby={id} className="space-y-4">
      <div className="flex items-end justify-between gap-3">
        <div className="min-w-0">
          <h2 id={id} className="flex items-center gap-2 text-lg font-semibold tracking-tight">
            {icon}
            {title}
          </h2>
          {description ? (
            <p className="mt-0.5 text-sm text-muted-foreground">{description}</p>
          ) : null}
        </div>
        {action ? <div className="shrink-0">{action}</div> : null}
      </div>

      <div className="rail -mx-1 gap-4 px-1 pb-1" aria-busy={isLoading || undefined}>
        {isLoading
          ? Array.from({ length: skeletonCount }).map((_, index) => (
              <div
                key={index}
                className="w-[224px] shrink-0 overflow-hidden rounded-card border border-border bg-card"
              >
                <Skeleton className="aspect-[4/3] w-full rounded-none" />
                <div className="space-y-2 p-3">
                  <Skeleton className="h-4 w-4/5" />
                  <Skeleton className="h-3 w-1/2" />
                </div>
              </div>
            ))
          : products.map((product) => (
              <div key={product.id} className="w-[224px] shrink-0">
                <MarketplaceProductCard
                  product={product}
                  adding={addingId === product.id}
                  onAdd={onAdd}
                  showSeller={showSeller}
                />
              </div>
            ))}
      </div>
    </section>
  )
}
