import { ArrowRight } from 'lucide-react'
import { Link } from 'react-router-dom'
import { merchantTypeLabels, type Merchant } from '@locora/types'
import { Thumbnail } from '@locora/ui'

/**
 * Rail card for a seller. Links to its open store when one is known, otherwise to the merchant
 * page, where the branch selector takes over.
 */
export function MerchantTile({
  merchant,
  storeId,
}: {
  merchant: Merchant
  storeId?: string | undefined
}) {
  return (
    <Link
      to={storeId ? `/stores/${storeId}` : `/merchants/${merchant.id}`}
      className="group flex w-[240px] shrink-0 flex-col overflow-hidden rounded-card border border-border bg-card transition-colors hover:border-border-strong focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring sm:w-[248px]"
    >
      <div className="relative">
        <Thumbnail
          src={merchant.imageUrl}
          alt={merchant.name}
          decorative
          className="h-28 w-full transition-transform duration-(--duration-base) ease-(--ease-out) group-hover:scale-[1.03]"
        />
        <span className="absolute bottom-2 left-2 rounded-pill bg-card/95 px-2 py-0.5 text-2xs font-medium backdrop-blur">
          {merchantTypeLabels[merchant.merchantType]}
        </span>
      </div>

      <div className="flex items-start justify-between gap-2 p-3">
        <div className="min-w-0">
          <p className="line-clamp-1 text-sm font-medium group-hover:text-primary">
            {merchant.name}
          </p>
          {merchant.description ? (
            <p className="mt-0.5 line-clamp-1 text-xs text-muted-foreground">
              {merchant.description}
            </p>
          ) : null}
        </div>
        <ArrowRight
          className="mt-0.5 size-3.5 shrink-0 text-muted-foreground transition-colors group-hover:text-primary"
          aria-hidden
        />
      </div>
    </Link>
  )
}
