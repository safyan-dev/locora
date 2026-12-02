const STORAGE_KEY = 'locora.deliveryAddress'

/** The address the shopper chose in the header, remembered on this device. */
export function readDeliveryAddress(): string | null {
  try {
    return window.localStorage.getItem(STORAGE_KEY)
  } catch {
    return null
  }
}

export function saveDeliveryAddress(value: string | null): void {
  try {
    if (value) {
      window.localStorage.setItem(STORAGE_KEY, value)
    } else {
      window.localStorage.removeItem(STORAGE_KEY)
    }
  } catch {
    // Storage can be unavailable in private modes; the control still works for the session.
  }
}
