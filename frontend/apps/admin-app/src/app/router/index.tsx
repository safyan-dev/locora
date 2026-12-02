import { RequireAuth, RequireRole, Roles } from '@locora/auth'
import { createBrowserRouter } from 'react-router-dom'
import { NotFoundPage } from '@/app/NotFoundPage'
import { AdminLayout } from '@/layouts/AdminLayout'
import { LoginPage } from '@/features/auth/pages/LoginPage'
import { CatalogLandingPage } from '@/features/catalog/pages/CatalogLandingPage'
import { StoreCatalogPage } from '@/features/catalog/pages/StoreCatalogPage'
import { CourierPage } from '@/features/couriers/pages/CourierPage'
import { DashboardPage } from '@/features/dashboard/pages/DashboardPage'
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

export const router = createBrowserRouter([
  { path: routes.login, element: <LoginPage /> },
  {
    path: routes.dashboard,
    element: <AdminLayout />,
    children: [
      {
        element: <RequireAuth loginPath={routes.login} />,
        children: [
          {
            // A customer token is valid but has no business in the console; send them back out.
            element: <RequireRole roles={[Roles.Merchant, Roles.Courier, Roles.Admin]} fallbackPath={routes.login} />,
            children: [
          { index: true, element: <DashboardPage /> },
          { path: routes.merchants, element: <MerchantsPage /> },
          { path: routes.merchant, element: <MerchantDetailPage /> },
          { path: routes.stores, element: <StoresPage /> },
          { path: routes.store, element: <StoreDetailPage /> },
          { path: routes.catalog, element: <CatalogLandingPage /> },
          { path: routes.storeCatalog, element: <StoreCatalogPage /> },
          { path: routes.orders, element: <AdminOrdersPage /> },
          { path: routes.storeOrders, element: <StoreOrdersPage /> },
          { path: routes.order, element: <OrderDetailPage /> },
          { path: routes.courier, element: <CourierPage /> },
          { path: routes.delivery, element: <DeliveryDetailPage /> },
          { path: routes.settings, element: <SettingsPage /> },
          { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },
])
