import { useSyncExternalStore } from 'react'
import { readRecentlyViewed } from './recentlyViewed'

/**
 * Recently-viewed merchant ids.
 *
 * Read through useSyncExternalStore rather than an effect: localStorage is available during the
 * first render, so there is no reason to render an empty rail and then fill it in.
 */
export function useRecentlyViewed(): string[] {
  return useSyncExternalStore(subscribe, readSnapshot, readServerSnapshot)
}

const listeners = new Set<() => void>()

function subscribe(listener: () => void): () => void {
  listeners.add(listener)

  // Keep separate tabs in sync with the same device-local history.
  window.addEventListener('storage', listener)

  return () => {
    listeners.delete(listener)
    window.removeEventListener('storage', listener)
  }
}

let cache: string = ''
let cachedValue: string[] = []

function readSnapshot(): string[] {
  const ids = readRecentlyViewed()
  const key = ids.join(',')

  // Return the same array while the value is unchanged, so the store stays stable.
  if (key !== cache) {
    cache = key
    cachedValue = ids
  }

  return cachedValue
}

function readServerSnapshot(): string[] {
  return cachedValue
}
