import { RequireRole, RequireStaff, Roles } from '@locora/auth'
import { createBrowserRouter } from 'react-router-dom'
import { NotFoundPage } from '@/app/NotFoundPage'
import { AdminLayout } from '@/layouts/AdminLayout'
import { LoginPage } from '@/features/auth/pages/LoginPage'
import { CatalogLandingPage } from '@/features/catalog/pages/CatalogLandingPage'
import { StoreCatalogPage } from '@/features/catalog/pages/StoreCatalogPage'
import { CourierPage } from '@/features/couriers/pages/CourierPage'
import { DashboardPage } from '@/features/dashboard/pages/DashboardPage'
import { DeliveriesPage } from '@/features/deliveries/pages/DeliveriesPage'
import { DeliveryDetailPage } from '@/features/deliveries/pages/DeliveryDetailPage'
import { MerchantDetailPage } from '@/features/merchants/pages/MerchantDetailPage'
import { MerchantsPage } from '@/features/merchants/pages/MerchantsPage'
import { StoreDetailPage } from '@/features/merchants/pages/StoreDetailPage'
import { StoresPage } from '@/features/merchants/pages/StoresPage'
import { OrderDetailPage } from '@/features/orders/pages/OrderDetailPage'
import { AdminOrdersPage } from '@/features/orders/pages/AdminOrdersPage'
import { StoreOrdersPage } from '@/features/orders/pages/StoreOrdersPage'
import { SettingsPage } from '@/features/settings/pages/SettingsPage'
import { routes } from './routes'

const STAFF = [Roles.Admin, Roles.Merchant, Roles.Courier]

export const router = createBrowserRouter([
  { path: routes.login, element: <LoginPage /> },
  {
    path: routes.dashboard,
    element: <AdminLayout />,
    children: [
      {
        // Staff-only boundary: customer accounts never enter the console.
        element: <RequireStaff loginPath={routes.login} />,
        children: [
          {
            // Platform management: the merchant directory is an admin surface.
            element: <RequireRole roles={[Roles.Admin]} fallbackPath={routes.dashboard} />,
            children: [
              { path: routes.merchants, element: <MerchantsPage /> },
              { path: routes.merchant, element: <MerchantDetailPage /> },
              { path: routes.stores, element: <StoresPage /> },
              { path: routes.store, element: <StoreDetailPage /> },
            ],
          },
          {
            // Store operations: admins work platform-wide, merchants within their stores.
            element: (
              <RequireRole roles={[Roles.Admin, Roles.Merchant]} fallbackPath={routes.courier} />
            ),
            children: [
              { index: true, element: <DashboardPage /> },
              { path: routes.catalog, element: <CatalogLandingPage /> },
              { path: routes.storeCatalog, element: <StoreCatalogPage /> },
              { path: routes.orders, element: <AdminOrdersPage /> },
              { path: routes.storeOrders, element: <StoreOrdersPage /> },
              { path: routes.order, element: <OrderDetailPage /> },
            ],
          },
          {
            // Delivery areas: couriers work here; admins may inspect.
            element: <RequireRole roles={[Roles.Courier, Roles.Admin]} fallbackPath={routes.dashboard} />,
            children: [
              { path: routes.courier, element: <CourierPage /> },
              { path: routes.delivery, element: <DeliveryDetailPage /> },
            ],
          },
          {
            // Dispatch: the platform-wide deliveries list is an admin surface.
            element: <RequireRole roles={[Roles.Admin]} fallbackPath={routes.dashboard} />,
            children: [{ path: routes.deliveries, element: <DeliveriesPage /> }],
          },
          {
            element: <RequireRole roles={STAFF} fallbackPath={routes.login} />,
            children: [{ path: routes.settings, element: <SettingsPage /> }],
          },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
