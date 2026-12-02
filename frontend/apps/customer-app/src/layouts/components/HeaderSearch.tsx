import { useEffect, useRef, useState } from 'react'
import { Search, X } from 'lucide-react'
import { Link, useNavigate } from 'react-router-dom'
import { formatCurrency } from '@locora/utils'
import { useProductSearch } from '@/features/catalog/hooks/useCatalog'

const ALL_STORES = ''

/** Header search over the real product search endpoint, across every store. */
export function HeaderSearch() {
  const [query, setQuery] = useState('')
  const [debounced, setDebounced] = useState('')
  const [open, setOpen] = useState(false)
  const inputRef = useRef<HTMLInputElement>(null)
  const containerRef = useRef<HTMLDivElement>(null)
  const navigate = useNavigate()

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(query.trim()), 300)
    return () => clearTimeout(timer)
  }, [query])

  const results = useProductSearch(ALL_STORES, debounced)
  const showResults = open && debounced.length > 0

  // Close on outside click, but keep the field itself interactive.
  useEffect(() => {
    const onPointerDown = (event: PointerEvent) => {
      if (!containerRef.current?.contains(event.target as Node)) {
        setOpen(false)
      }
    }

    window.addEventListener('pointerdown', onPointerDown)
    return () => window.removeEventListener('pointerdown', onPointerDown)
  }, [])

  return (
    <div ref={containerRef} className="relative w-full">
      <div className="relative">
        <Search
          className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
          aria-hidden
        />
        <input
          ref={inputRef}
          type="search"
          value={query}
          onChange={(event) => {
            setQuery(event.target.value)
            setOpen(true)
          }}
          onFocus={() => setOpen(true)}
          onKeyDown={(event) => {
            if (event.key === 'Escape') {
              setOpen(false)
              setQuery('')
              inputRef.current?.blur()
            }
            if (event.key === 'Enter') {
              const first = results.data?.items[0]

              if (first) {
                void navigate(`/products/${first.id}`)
              } else {
                void navigate(`/search?q=${encodeURIComponent(query.trim())}`)
              }

              setOpen(false)
            }
          }}
          placeholder="Search for dishes, groceries, products…"
          aria-label="Search products"
          className="h-10 w-full rounded-full border border-border bg-muted/60 pl-9 pr-9 text-sm outline-none transition-colors placeholder:text-muted-foreground focus-visible:border-primary focus-visible:bg-card focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-primary"
        />
        {query ? (
          <button
            type="button"
            onClick={() => {
              setQuery('')
              inputRef.current?.focus()
            }}
            className="absolute right-2 top-1/2 -translate-y-1/2 rounded-full p-1 text-muted-foreground hover:bg-muted hover:text-foreground"
            aria-label="Clear search"
          >
            <X className="size-3.5" />
          </button>
        ) : null}
      </div>

      {showResults ? (
        <div className="absolute inset-x-0 top-12 z-50 overflow-hidden rounded-control border border-border bg-card shadow-lg">
          {results.isLoading ? (
            <p className="px-4 py-3 text-sm text-muted-foreground">Searching…</p>
          ) : results.error ? (
            <p className="px-4 py-3 text-sm text-destructive">Search is unavailable right now.</p>
          ) : (results.data?.items.length ?? 0) === 0 ? (
            <p className="px-4 py-3 text-sm text-muted-foreground">
              No products match “{debounced}”.
            </p>
          ) : (
            <ul className="max-h-80 divide-y divide-border overflow-y-auto">
              {(results.data?.items ?? []).map((product) => (
                <li key={product.id}>
                  <Link
                    to={`/products/${product.id}`}
                    onClick={() => {
                      setOpen(false)
                      setQuery('')
                    }}
                    className="flex items-center justify-between gap-3 px-4 py-2.5 text-sm transition-colors hover:bg-muted/60"
                  >
                    <span className="min-w-0">
                      <span className="block truncate font-medium">{product.name}</span>
                      <span className="block text-xs text-muted-foreground">
                        {product.isAvailable ? 'Available' : 'Unavailable'}
                      </span>
                    </span>
                    <span className="shrink-0 font-semibold">{formatCurrency(product.price)}</span>
                  </Link>
                </li>
              ))}
              <li>
                <Link
                  to={`/search?q=${encodeURIComponent(debounced)}`}
                  onClick={() => setOpen(false)}
                  className="block px-4 py-2.5 text-sm font-medium text-primary transition-colors hover:bg-muted/60"
                >
                  Search all of Locora for “{debounced}”
                </Link>
              </li>
            </ul>
          )}
        </div>
      ) : null}
    </div>
  )
}
