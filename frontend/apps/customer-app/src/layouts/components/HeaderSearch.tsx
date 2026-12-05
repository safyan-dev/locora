import { useEffect, useId, useMemo, useRef, useState } from 'react'
import { Clock, Pill, Search, ShoppingBasket, UtensilsCrossed, X } from 'lucide-react'
import { Link, useNavigate } from 'react-router-dom'
import { cn, formatCurrency } from '@locora/utils'
import { routes } from '@/app/router/routes'
import { useStoreDirectory } from '@/features/marketplace/hooks/useSellers'
import { useMarketplaceSearch } from '@/features/marketplace/hooks/useVerticalProducts'
import { readRecentSearches, rememberSearch } from '@/lib/recentSearches'

/** Shortcuts shown while the query is empty, mirroring the storefront verticals. */
const POPULAR_CATEGORIES = [
  { to: routes.restaurants, label: 'Restaurants', icon: UtensilsCrossed },
  { to: routes.grocery, label: 'Grocery', icon: ShoppingBasket },
  { to: routes.pharmacy, label: 'Pharmacy', icon: Pill },
]

const pillClass =
  'flex items-center gap-1.5 rounded-pill border border-border bg-muted/60 px-3 py-1.5 text-sm font-medium transition-colors hover:border-border-strong hover:bg-muted'

const sectionTitleClass =
  'pb-2 text-2xs font-semibold uppercase tracking-wider text-muted-foreground'

const resultRowClass =
  'flex items-center justify-between gap-3 rounded-control px-2 py-2 text-sm transition-colors hover:bg-muted/60'

interface HeaderSearchProps {
  /** Owned by the layout: true while the popover is up and the page is dimmed. */
  open: boolean
  onOpenChange: (open: boolean) => void
}

/**
 * Discovery-header search: a centred pill that expands across the navbar's centre column when
 * focused, with a suggestion popover anchored beneath it. The popover is positioned against the
 * animating wrapper, so it grows with the bar instead of jittering during the width transition.
 */
export function HeaderSearch({ open, onOpenChange }: HeaderSearchProps) {
  const [query, setQuery] = useState('')
  const [debounced, setDebounced] = useState('')
  const [recents, setRecents] = useState<string[]>([])
  const inputRef = useRef<HTMLInputElement>(null)
  const wrapperRef = useRef<HTMLDivElement>(null)
  const popoverId = useId()
  const navigate = useNavigate()

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(query.trim()), 300)
    return () => clearTimeout(timer)
  }, [query])

  // The device-local list is read when the layer opens, so searches made since the last mount
  // show up. Every open transition flows through here from the field itself.
  const handleOpenChange = (next: boolean) => {
    if (next && !open) {
      setRecents(readRecentSearches())
    }

    onOpenChange(next)
  }

  // Close on outside press, keeping the field and the popover themselves interactive.
  useEffect(() => {
    if (!open) {
      return
    }

    const onPointerDown = (event: PointerEvent) => {
      if (!wrapperRef.current?.contains(event.target as Node)) {
        onOpenChange(false)
      }
    }

    window.addEventListener('pointerdown', onPointerDown)
    return () => window.removeEventListener('pointerdown', onPointerDown)
  }, [open, onOpenChange])

  const results = useMarketplaceSearch(debounced)
  const stores = useStoreDirectory()

  const hasQuery = query.trim().length > 0
  // "Searching…" covers both the debounce window and the in-flight request, so a half-typed
  // term never flashes an empty result list.
  const searching = hasQuery && (results.isLoading || debounced !== query.trim())

  const storeMatches = useMemo(() => {
    const term = debounced.toLowerCase()

    if (!term) {
      return []
    }

    return stores.stores.filter((store) => store.name.toLowerCase().includes(term)).slice(0, 3)
  }, [debounced, stores.stores])

  const close = () => onOpenChange(false)

  /** Remember the term, leave the search layer and go to the result. */
  const commit = (to: string, term: string) => {
    if (term) {
      rememberSearch(term)
    }

    setQuery('')
    close()
    inputRef.current?.blur()
    void navigate(to)
  }

  const searchAll = (term: string) => commit(`${routes.search}?q=${encodeURIComponent(term)}`, term)

  return (
    <div
      ref={wrapperRef}
      onPointerDown={() => handleOpenChange(true)}
      onKeyDown={(event) => {
        if (event.key === 'Escape') {
          setQuery('')
          close()
          inputRef.current?.blur()
        }
      }}
      className={cn(
        'relative mx-auto w-full transition-[width] duration-200 ease-out',
        open ? 'md:w-full md:max-w-[560px]' : 'md:w-72',
      )}
    >
      <div className="relative">
        <Search
          className="pointer-events-none absolute left-3.5 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
          aria-hidden
        />
        <input
          ref={inputRef}
          type="search"
          value={query}
          onChange={(event) => {
            setQuery(event.target.value)
            handleOpenChange(true)
          }}
          onFocus={() => handleOpenChange(true)}
          onKeyDown={(event) => {
            if (event.key === 'Enter') {
              const term = query.trim()

              if (!term) {
                return
              }

              const first = results.products[0]

              if (first) {
                commit(`/products/${first.id}`, term)
              } else {
                searchAll(term)
              }
            }
          }}
          placeholder="Search on Locora"
          aria-label="Search products"
          aria-expanded={open}
          aria-controls={popoverId}
          className={cn(
            'h-control-lg w-full rounded-pill border bg-muted/60 pl-10 pr-9 text-sm outline-none transition-colors placeholder:text-muted-foreground',
            open
              ? 'border-border-strong bg-card shadow-(--shadow-card)'
              : 'border-border hover:border-border-strong',
            'focus-visible:border-primary focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-primary',
          )}
        />
        {query ? (
          <button
            type="button"
            onClick={() => {
              setQuery('')
              inputRef.current?.focus()
            }}
            className="absolute right-2 top-1/2 -translate-y-1/2 rounded-pill p-1 text-muted-foreground hover:bg-muted hover:text-foreground"
            aria-label="Clear search"
          >
            <X className="size-3.5" />
          </button>
        ) : null}
      </div>

      {open ? (
        <div
          id={popoverId}
          className="search-popover-in absolute inset-x-0 top-full z-50 mt-2 overflow-hidden rounded-2xl border border-border bg-card shadow-(--shadow-popover)"
        >
          {hasQuery ? (
            <div className="max-h-96 overflow-y-auto overscroll-contain">
              {storeMatches.length > 0 ? (
                <section aria-label="Matching stores" className="border-b border-border p-2">
                  <h2 className={cn(sectionTitleClass, 'px-2 pb-1 pt-2')}>Stores</h2>
                  <ul>
                    {storeMatches.map((store) => (
                      <li key={store.id}>
                        <Link
                          to={`/stores/${store.id}`}
                          onClick={() => commit(`/stores/${store.id}`, debounced)}
                          className={resultRowClass}
                        >
                          <span className="truncate font-medium">{store.name}</span>
                          <span
                            className={cn(
                              'shrink-0 text-xs',
                              store.isOpen ? 'text-success' : 'text-muted-foreground',
                            )}
                          >
                            {store.isOpen ? 'Open' : 'Closed'}
                          </span>
                        </Link>
                      </li>
                    ))}
                  </ul>
                </section>
              ) : null}

              {searching ? (
                <p className="px-4 py-3 text-sm text-muted-foreground">Searching…</p>
              ) : results.error ? (
                <p className="px-4 py-3 text-sm text-destructive">
                  Search is unavailable right now.
                </p>
              ) : results.products.length === 0 ? (
                <p className="px-4 py-3 text-sm text-muted-foreground">
                  No products match “{debounced}”.
                </p>
              ) : (
                <>
                  <section aria-label="Top product matches" className="p-2">
                    <h2 className={cn(sectionTitleClass, 'px-2 pb-1 pt-2')}>Top matches</h2>
                    <ul>
                      {results.products.slice(0, 5).map((product) => (
                        <li key={product.id}>
                          <Link
                            to={`/products/${product.id}`}
                            onClick={() => commit(`/products/${product.id}`, debounced)}
                            className={resultRowClass}
                          >
                            <span className="min-w-0">
                              <span className="block truncate font-medium">{product.name}</span>
                              <span className="block truncate text-xs text-muted-foreground">
                                {product.storeName}
                              </span>
                            </span>
                            <span className="shrink-0 font-semibold">
                              {formatCurrency(product.price)}
                            </span>
                          </Link>
                        </li>
                      ))}
                    </ul>
                  </section>
                  <div className="border-t border-border p-2">
                    <Link
                      to={`${routes.search}?q=${encodeURIComponent(debounced)}`}
                      onClick={() => searchAll(debounced)}
                      className="block rounded-control px-2 py-2 text-sm font-medium text-primary transition-colors hover:bg-muted/60"
                    >
                      Search all of Locora for “{debounced}”
                    </Link>
                  </div>
                </>
              )}
            </div>
          ) : (
            <div className="p-4">
              {recents.length > 0 ? (
                <section aria-label="Recent searches">
                  <h2 className={sectionTitleClass}>Recent searches</h2>
                  <div className="flex flex-wrap gap-2">
                    {recents.map((term) => (
                      <button
                        key={term}
                        type="button"
                        onClick={() => searchAll(term)}
                        className={pillClass}
                      >
                        <Clock className="size-3.5 text-muted-foreground" aria-hidden />
                        <span className="max-w-40 truncate">{term}</span>
                      </button>
                    ))}
                  </div>
                </section>
              ) : null}

              <section
                aria-label="Popular categories"
                className={recents.length > 0 ? 'mt-4 border-t border-border pt-3' : undefined}
              >
                <h2 className={sectionTitleClass}>Popular categories</h2>
                <div className="flex flex-wrap gap-2">
                  {POPULAR_CATEGORIES.map((category) => (
                    <Link key={category.to} to={category.to} onClick={close} className={pillClass}>
                      <category.icon className="size-3.5 text-muted-foreground" aria-hidden />
                      {category.label}
                    </Link>
                  ))}
                </div>
              </section>
            </div>
          )}
        </div>
      ) : null}
    </div>
  )
}
