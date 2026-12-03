import { Bike, ClipboardList, LayoutDashboard, Settings, Store, Tags } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { Roles } from '@locora/auth'
import { routes } from '@/app/router/routes'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
  end?: boolean
  /** Console roles that see this entry; the API enforces the same rules. */
  roles: ReadonlyArray<string>
}

export const adminNavItems: NavItem[] = [
  {
    label: 'Dashboard',
    to: routes.dashboard,
    icon: LayoutDashboard,
    end: true,
    roles: [Roles.Admin, Roles.Merchant],
  },
  { label: 'Merchants & Stores', to: routes.merchants, icon: Store, roles: [Roles.Admin] },
  {
    label: 'Catalog',
    to: routes.catalog,
    icon: Tags,
    end: true,
    roles: [Roles.Admin, Roles.Merchant],
  },
  {
    label: 'Orders',
    to: routes.orders,
    icon: ClipboardList,
    end: true,
    roles: [Roles.Admin, Roles.Merchant],
  },
  {
    label: 'Couriers & Deliveries',
    to: routes.deliveries,
    icon: Bike,
    end: true,
    roles: [Roles.Admin],
  },
  {
    label: 'My deliveries',
    to: routes.courier,
    icon: Bike,
    end: true,
    roles: [Roles.Courier],
  },
  {
    label: 'Settings',
    to: routes.settings,
    icon: Settings,
    roles: [Roles.Admin, Roles.Merchant, Roles.Courier],
  },
]
