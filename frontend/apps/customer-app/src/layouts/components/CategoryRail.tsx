import { useEffect, useRef, useState } from 'react'
import { ChevronLeft, ChevronRight, LayoutGrid, Pill, ShoppingBasket, UtensilsCrossed } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import { MerchantType, merchantTypeLabels } from '@locora/types'
import { cn } from '@locora/utils'

const categories = [
  { value: 'all', label: 'All', icon: LayoutGrid, tone: 'text-primary' },
  {
    value: String(MerchantType.Restaurant),
    label: merchantTypeLabels[MerchantType.Restaurant],
    icon: UtensilsCrossed,
    tone: 'text-category-restaurant',
  },
  {
    value: String(MerchantType.Grocery),
    label: merchantTypeLabels[MerchantType.Grocery],
    icon: ShoppingBasket,
    tone: 'text-category-grocery',
  },
  {
    value: String(MerchantType.Pharmacy),
    label: merchantTypeLabels[MerchantType.Pharmacy],
    icon: Pill,
    tone: 'text-category-pharmacy',
  },
] as const

/**
 * The one place a shopper picks a vertical. Selecting a category rewrites the `type` query
 * parameter, which the discovery grid and any filtered list both read.
 */
export function CategoryRail() {
  const [searchParams, setSearchParams] = useSearchParams()
  const active = searchParams.get('type') ?? 'all'
  const railRef = useRef<HTMLDivElement>(null)
  const [edges, setEdges] = useState({ start: false, end: false })

  const measure = () => {
    const rail = railRef.current

    if (!rail) {
      return
    }

    setEdges({
      start: rail.scrollLeft > 4,
      end: rail.scrollLeft + rail.clientWidth < rail.scrollWidth - 4,
    })
  }

  useEffect(() => {
    measure()
    const rail = railRef.current

    rail?.addEventListener('scroll', measure, { passive: true })
    window.addEventListener('resize', measure)

    return () => {
      rail?.removeEventListener('scroll', measure)
      window.removeEventListener('resize', measure)
    }
  }, [])

  const scrollBy = (direction: -1 | 1) => {
    railRef.current?.scrollBy({ left: direction * 280, behavior: 'smooth' })
  }

  const select = (value: string) => {
    setSearchParams(value === 'all' ? {} : { type: value }, { replace: true })
  }

  return (
    <div className="relative">
      {edges.start ? (
        <button
          type="button"
          onClick={() => scrollBy(-1)}
          aria-label="Scroll categories left"
          className="absolute -left-3 top-1/2 z-10 hidden size-9 -translate-y-1/2 items-center justify-center rounded-pill border border-border bg-card shadow-(--shadow-card) transition-colors hover:border-border-strong md:flex"
        >
          <ChevronLeft className="size-4" />
        </button>
      ) : null}

      <div
        ref={railRef}
        role="tablist"
        aria-label="Browse by category"
        className="rail gap-2 px-0.5 py-0.5"
      >
        {categories.map((category) => {
          const selected = active === category.value

          return (
            <button
              key={category.value}
              type="button"
              role="tab"
              aria-selected={selected}
              onClick={() => select(category.value)}
              className={cn(
                'group flex shrink-0 items-center gap-2.5 rounded-card border px-4 py-3 text-sm font-medium transition-colors',
                'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
                selected
                  ? 'border-primary bg-primary-subtle text-foreground'
                  : 'border-border bg-card text-muted-foreground hover:border-border-strong hover:text-foreground',
              )}
            >
              <span
                className={cn(
                  'flex size-8 items-center justify-center rounded-control',
                  selected ? 'bg-card' : 'bg-subtle',
                  category.tone,
                )}
              >
                <category.icon className="size-4" aria-hidden />
              </span>
              {category.label}
            </button>
          )
        })}
      </div>

      {edges.end ? (
        <button
          type="button"
          onClick={() => scrollBy(1)}
          aria-label="Scroll categories right"
          className="absolute -right-3 top-1/2 z-10 hidden size-9 -translate-y-1/2 items-center justify-center rounded-pill border border-border bg-card shadow-(--shadow-card) transition-colors hover:border-border-strong md:flex"
        >
          <ChevronRight className="size-4" />
        </button>
      ) : null}
    </div>
  )
}
