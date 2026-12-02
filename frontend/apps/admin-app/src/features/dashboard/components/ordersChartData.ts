import type { OrderSummary } from '@locora/types'

export interface ChartPoint {
  label: string
  value: number
}

/** Buckets the real orders into the last seven days, oldest first. */
export function buildDailyOrderCounts(orders: OrderSummary[]): ChartPoint[] {
  const days: ChartPoint[] = []
  const today = new Date()
  today.setHours(0, 0, 0, 0)

  for (let offset = 6; offset >= 0; offset -= 1) {
    const day = new Date(today)
    day.setDate(today.getDate() - offset)
    const next = new Date(day)
    next.setDate(day.getDate() + 1)

    const value = orders.filter((order) => {
      const created = new Date(order.createdAt)
      return created >= day && created < next
    }).length

    days.push({
      label: day.toLocaleDateString(undefined, { weekday: 'short' }),
      value,
    })
  }

  return days
}
