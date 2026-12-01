import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '../../components/layout/AppLayout'
import { HomePage } from '../../components/HomePage'
import { NotFoundPage } from '../../components/NotFoundPage'
import { CatalogPage } from '../../features/catalog/CatalogPage'
import { LoginPage } from '../../features/identity/LoginPage'
import { MerchantsPage } from '../../features/merchants/MerchantsPage'
import { OrdersPage } from '../../features/orders/OrdersPage'
import { routes } from './routes'

export const router = createBrowserRouter([
  {
    path: routes.home,
    element: <AppLayout />,
    children: [
      { index: true, element: <HomePage /> },
      { path: routes.merchants, element: <MerchantsPage /> },
      { path: routes.catalog, element: <CatalogPage /> },
      { path: routes.orders, element: <OrdersPage /> },
      { path: routes.login, element: <LoginPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
