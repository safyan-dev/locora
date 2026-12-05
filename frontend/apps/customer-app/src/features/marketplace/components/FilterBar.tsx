import { SlidersHorizontal } from 'lucide-react'
import { cn } from '@locora/utils'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@locora/ui'
import { filtersAreDefault, defaultFilters, type ProductFilters, type ProductSort } from './filters'

const SORT_OPTIONS: { value: ProductSort; label: string }[] = [
  { value: 'default', label: 'Recommended' },
  { value: 'price-asc', label: 'Price: low to high' },
  { value: 'price-desc', label: 'Price: high to low' },
  { value: 'name', label: 'Name A–Z' },
]

const pillClass = (active: boolean) =>
  cn(
    'cursor-pointer rounded-pill border px-3 py-1.5 text-sm transition-colors',
    active
      ? 'border-primary bg-primary-subtle font-medium text-foreground'
      : 'border-border text-muted-foreground hover:border-border-strong hover:text-foreground',
  )

/**
 * The one filter control for every product-browsing page: sort, price band, availability and
 * (where the page has them) category pills. Fully visible at every width — with four controls,
 * hiding them behind a drawer costs more interaction than it saves.
 */
export function FilterBar({
  value,
  onChange,
  categories,
  className,
}: {
  value: ProductFilters
  onChange: (filters: ProductFilters) => void
  categories?: { id: string; name: string }[]
  className?: string | undefined
}) {
  const active = !filtersAreDefault(value)
  const priceInputClass =
    'h-control w-20 rounded-control border border-border bg-card px-2 text-sm outline-none transition-colors placeholder:text-muted-foreground focus-visible:border-primary'

  return (
    <div className={cn('space-y-3', className)}>
      {categories && categories.length > 0 ? (
        <div className="flex flex-wrap items-center gap-2" role="group" aria-label="Category">
          <button
            type="button"
            onClick={() => onChange({ ...value, categoryId: null })}
            aria-pressed={value.categoryId === null}
            className={pillClass(value.categoryId === null)}
          >
            All
          </button>
          {categories.map((category) => (
            <button
              key={category.id}
              type="button"
              onClick={() => onChange({ ...value, categoryId: category.id })}
              aria-pressed={value.categoryId === category.id}
              className={pillClass(value.categoryId === category.id)}
            >
              {category.name}
            </button>
          ))}
        </div>
      ) : null}

      <div className="flex flex-wrap items-center gap-2">
        <Select
          value={value.sort}
          onValueChange={(next) => onChange({ ...value, sort: next as ProductSort })}
        >
          <SelectTrigger className="h-control w-44" aria-label="Sort products">
            <SlidersHorizontal className="size-3.5 text-muted-foreground" aria-hidden />
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {SORT_OPTIONS.map((option) => (
              <SelectItem key={option.value} value={option.value}>
                {option.label}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>

        <div className="flex items-center gap-1.5">
          <input
            type="number"
            min={0}
            step="0.5"
            placeholder="Min"
            aria-label="Minimum price"
            value={value.minPrice ?? ''}
            onChange={(event) => onChange({ ...value, minPrice: parseNumber(event.target.value) })}
            className={priceInputClass}
          />
          <span className="text-xs text-muted-foreground" aria-hidden>
            –
          </span>
          <input
            type="number"
            min={0}
            step="0.5"
            placeholder="Max"
            aria-label="Maximum price"
            value={value.maxPrice ?? ''}
            onChange={(event) => onChange({ ...value, maxPrice: parseNumber(event.target.value) })}
            className={priceInputClass}
          />
        </div>

        <button
          type="button"
          onClick={() => onChange({ ...value, availableOnly: !value.availableOnly })}
          aria-pressed={value.availableOnly}
          className={pillClass(value.availableOnly)}
        >
          In stock only
        </button>

        {active ? (
          <button
            type="button"
            onClick={() => onChange({ ...defaultFilters })}
            className="cursor-pointer rounded-pill px-2.5 py-1.5 text-sm text-muted-foreground transition-colors hover:text-foreground"
          >
            Clear filters
          </button>
        ) : null}
      </div>
    </div>
  )
}

function parseNumber(raw: string): number | null {
  if (raw.trim() === '') {
    return null
  }

  const value = Number(raw)

  return Number.isFinite(value) && value >= 0 ? value : null
}
