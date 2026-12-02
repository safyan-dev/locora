const STORAGE_KEY = 'locora.recentMerchants'
const LIMIT = 8

/** Merchant ids the shopper opened, newest first. Device-local, no account needed. */
export function readRecentlyViewed(): string[] {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY)
    const parsed: unknown = raw ? JSON.parse(raw) : []

    return Array.isArray(parsed) ? parsed.filter((id): id is string => typeof id === 'string') : []
  } catch {
    return []
  }
}

export function rememberMerchant(merchantId: string): void {
  if (!merchantId) {
    return
  }

  const next = [merchantId, ...readRecentlyViewed().filter((id) => id !== merchantId)].slice(
    0,
    LIMIT,
  )

  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(next))
  } catch {
    // Storage can be unavailable in private modes; the rail simply stays empty.
  }
}
