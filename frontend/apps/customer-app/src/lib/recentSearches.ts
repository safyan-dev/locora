const STORAGE_KEY = 'locora.recentSearches'
const LIMIT = 6

/** Search terms the shopper ran, newest first. Device-local, no account needed. */
export function readRecentSearches(): string[] {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY)
    const parsed: unknown = raw ? JSON.parse(raw) : []

    return Array.isArray(parsed)
      ? parsed.filter((term): term is string => typeof term === 'string' && term.length > 0)
      : []
  } catch {
    return []
  }
}

export function rememberSearch(term: string): void {
  const query = term.trim()

  if (!query) {
    return
  }

  const next = [query, ...readRecentSearches().filter((seen) => seen !== query)].slice(0, LIMIT)

  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(next))
  } catch {
    // Storage can be unavailable in private modes; the list simply stays empty.
  }
}
