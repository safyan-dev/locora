import { RequireAuth } from '@locora/auth'
import { createBrowserRouter } from 'react-router-dom'
import { NotFoundPage } from '@/app/NotFoundPage'
import { CustomerLayout } from '@/layouts/CustomerLayout'
import { LoginPage } from '@/features/auth/pages/LoginPage'
import { StoreCatalogPage } from '@/features/catalog/pages/StoreCatalogPage'
import { ProductDetailPage } from '@/features/catalog/pages/ProductDetailPage'
import { CartPage } from '@/features/cart/pages/CartPage'
import { CheckoutPage } from '@/features/checkout/pages/CheckoutPage'
import { MyOrdersPage } from '@/features/orders/pages/MyOrdersPage'
import { OrderDetailPage } from '@/features/orders/pages/OrderDetailPage'
import { MerchantDetailPage } from '@/features/merchants/pages/MerchantDetailPage'
import { MerchantsPage } from '@/features/merchants/pages/MerchantsPage'
import { routes } from './routes'

export const router = createBrowserRouter([
  { path: routes.login, element: <LoginPage /> },
  {
    path: routes.home,
    element: <CustomerLayout />,
    children: [
      { index: true, element: <MerchantsPage /> },
      { path: routes.merchants, element: <MerchantsPage /> },
      { path: routes.merchant, element: <MerchantDetailPage /> },
      { path: routes.store, element: <StoreCatalogPage /> },
      { path: routes.product, element: <ProductDetailPage /> },
      {
        element: <RequireAuth loginPath={routes.login} />,
        children: [
          { path: routes.cart, element: <CartPage /> },
          { path: routes.checkout, element: <CheckoutPage /> },
          { path: routes.orders, element: <MyOrdersPage /> },
          { path: routes.order, element: <OrderDetailPage /> },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
