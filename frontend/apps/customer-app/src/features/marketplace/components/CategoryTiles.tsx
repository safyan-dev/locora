import { useEffect, useRef, useState } from 'react'
import { ChevronLeft, ChevronRight, LayoutGrid } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { cn } from '@locora/utils'

export interface CategoryTile {
  id: string
  name: string
  icon: LucideIcon
  /** Background tint for the tile, already a token-based class. */
  tone: string
}

/**
 * Category rail: a horizontally scrolling row of illustrated tiles with arrow controls that
 * appear only when the row actually overflows. Matches the storefront category language.
 */
export function CategoryTiles({
  categories,
  activeId,
  onSelect,
  ariaLabel = 'Product categories',
}: {
  categories: CategoryTile[]
  activeId: string | null
  onSelect: (id: string | null) => void
  ariaLabel?: string
}) {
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
  }, [categories.length])

  const scrollBy = (direction: -1 | 1) => {
    railRef.current?.scrollBy({ left: direction * 360, behavior: 'smooth' })
  }

  const allTiles: CategoryTile[] = [
    { id: '__all__', name: 'All', icon: LayoutGrid, tone: 'bg-primary-subtle text-primary' },
    ...categories,
  ]

  return (
    <div className="relative">
      {edges.start ? (
        <button
          type="button"
          onClick={() => scrollBy(-1)}
          aria-label="Scroll categories left"
          className="absolute -left-3 top-1/2 z-10 hidden size-9 -translate-y-1/2 items-center justify-center rounded-pill border border-border bg-card text-foreground shadow-(--shadow-card) transition-colors hover:border-border-strong sm:flex"
        >
          <ChevronLeft className="size-4" />
        </button>
      ) : null}

      <div
        ref={railRef}
        role="tablist"
        aria-label={ariaLabel}
        className="rail gap-3 px-0.5 pb-1 pt-0.5"
      >
        {allTiles.map((tile) => {
          const isAll = tile.id === '__all__'
          const selected = isAll ? activeId === null : activeId === tile.id

          return (
            <button
              key={tile.id}
              type="button"
              role="tab"
              aria-selected={selected}
              onClick={() => onSelect(isAll ? null : tile.id)}
              className="group flex w-[104px] shrink-0 cursor-pointer flex-col items-stretch gap-2 text-left focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
            >
              <span
                className={cn(
                  'flex h-[92px] items-center justify-center rounded-card border transition-colors',
                  tile.tone,
                  selected
                    ? 'border-primary ring-1 ring-primary'
                    : 'border-transparent group-hover:border-border-strong',
                )}
              >
                <tile.icon className="size-8" aria-hidden />
              </span>
              <span
                className={cn(
                  'line-clamp-2 px-0.5 text-xs leading-snug transition-colors',
                  selected ? 'font-medium text-foreground' : 'text-muted-foreground group-hover:text-foreground',
                )}
              >
                {tile.name}
              </span>
            </button>
          )
        })}
      </div>

      {edges.end ? (
        <button
          type="button"
          onClick={() => scrollBy(1)}
          aria-label="Scroll categories right"
          className="absolute -right-3 top-1/2 z-10 hidden size-9 -translate-y-1/2 items-center justify-center rounded-pill border border-border bg-card text-foreground shadow-(--shadow-card) transition-colors hover:border-border-strong sm:flex"
        >
          <ChevronRight className="size-4" />
        </button>
      ) : null}
    </div>
  )
}
