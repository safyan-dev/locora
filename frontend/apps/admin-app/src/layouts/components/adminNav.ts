import {
  Bike,
  ClipboardList,
  LayoutDashboard,
  Settings,
  Store,
  Tags,
} from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { routes } from '@/app/router/routes'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
  end?: boolean
}

export const adminNavItems: NavItem[] = [
  { label: 'Dashboard', to: routes.dashboard, icon: LayoutDashboard, end: true },
  { label: 'Merchants & Stores', to: routes.merchants, icon: Store },
  { label: 'Catalog', to: routes.catalog, icon: Tags, end: true },
  { label: 'Orders', to: routes.orders, icon: ClipboardList, end: true },
  { label: 'Couriers & Deliveries', to: routes.courier, icon: Bike },
  { label: 'Settings', to: routes.settings, icon: Settings },
]

/** Areas the merchant role may open; the API enforces the same rules. */
export const merchantOnlyLabels = new Set(['Merchants & Stores', 'Catalog', 'Orders'])

/** Areas the courier role may open. */
export const courierOnlyLabels = new Set(['Couriers & Deliveries'])
