import { Plus, Store as StoreIcon } from 'lucide-react'
import { Link } from 'react-router-dom'
import { formatCurrency } from '@locora/utils'
import { AvailabilityBadge, Button, Skeleton, Thumbnail } from '@locora/ui'
import type { VerticalProduct } from '../hooks/useVerticalProducts'

/**
 * A product as it appears in the marketplace: image, name, price, and the seller that fulfils it.
 * Seller attribution is the point — a shopper should never have to open a store to know who sells
 * what they are looking at.
 */
export function MarketplaceProductCard({
  product,
  adding,
  onAdd,
  showSeller = true,
}: {
  product: VerticalProduct
  adding: boolean
  onAdd: (product: VerticalProduct) => void
  showSeller?: boolean
}) {
  return (
    <article className="group flex flex-col overflow-hidden rounded-card border border-border bg-card transition-colors hover:border-border-strong">
      <Link
        to={`/products/${product.id}`}
        className="block focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-ring"
        aria-label={product.name}
      >
        <Thumbnail
          src={product.imageUrl}
          alt={product.name}
          decorative
          className="aspect-[4/3] w-full transition-transform duration-(--duration-base) ease-(--ease-out) group-hover:scale-[1.03]"
        />
      </Link>

      <div className="flex flex-1 flex-col gap-1.5 p-3">
        <div className="flex items-start justify-between gap-2">
          <Link
            to={`/products/${product.id}`}
            className="line-clamp-1 text-sm font-medium transition-colors group-hover:text-primary"
          >
            {product.name}
          </Link>
          {!product.isAvailable ? <AvailabilityBadge isAvailable={false} /> : null}
        </div>

        {showSeller && product.sellerName ? (
          <Link
            to={`/stores/${product.storeId}`}
            className="flex items-center gap-1 text-xs text-muted-foreground transition-colors hover:text-foreground"
          >
            <StoreIcon className="size-3 shrink-0" aria-hidden />
            <span className="line-clamp-1">{product.sellerName}</span>
          </Link>
        ) : (
          <p className="text-xs text-muted-foreground">Sold by the store</p>
        )}

        <div className="mt-auto flex items-center justify-between gap-2 pt-1">
          <span className="text-sm font-semibold tabular-nums">
            {formatCurrency(product.price)}
          </span>
          <Button
            size="sm"
            variant="outline"
            disabled={!product.isAvailable}
            isLoading={adding}
            loadingText=""
            onClick={() => onAdd(product)}
            aria-label={`Add ${product.name} to cart`}
          >
            <Plus className="size-3.5" aria-hidden />
            Add
          </Button>
        </div>
      </div>
    </article>
  )
}

export function ProductGridSkeleton({ count = 8 }: { count?: number }) {
  return (
    <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5" aria-hidden>
      {Array.from({ length: count }).map((_, index) => (
        <div key={index} className="overflow-hidden rounded-card border border-border bg-card">
          <Skeleton className="aspect-[4/3] w-full rounded-none" />
          <div className="space-y-2 p-3">
            <Skeleton className="h-4 w-4/5" />
            <Skeleton className="h-3 w-1/2" />
            <Skeleton className="h-4 w-1/3" />
          </div>
        </div>
      ))}
    </div>
  )
}
