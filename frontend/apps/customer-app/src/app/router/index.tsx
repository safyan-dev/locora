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
import { MarketplaceHomePage } from '@/features/marketplace/pages/MarketplaceHomePage'
import { RestaurantsPage } from '@/features/marketplace/pages/RestaurantsPage'
import { ProductVerticalPage } from '@/features/marketplace/pages/ProductVerticalPage'
import { SearchPage } from '@/features/marketplace/pages/SearchPage'
import { MerchantType } from '@locora/types'
import { routes } from './routes'

export const router = createBrowserRouter([
  { path: routes.login, element: <LoginPage /> },
  {
    path: routes.home,
    element: <CustomerLayout />,
    children: [
      { index: true, element: <MarketplaceHomePage /> },
      { path: routes.restaurants, element: <RestaurantsPage /> },
      { path: routes.grocery, element: <ProductVerticalPage vertical={MerchantType.Grocery} /> },
      { path: routes.pharmacy, element: <ProductVerticalPage vertical={MerchantType.Pharmacy} /> },
      { path: routes.search, element: <SearchPage /> },
      { path: routes.merchants, element: <MerchantsPage /> },
      { path: routes.merchant, element: <MerchantDetailPage /> },
      { path: routes.store, element: <StoreCatalogPage /> },
      { path: routes.product, element: <ProductDetailPage /> },
      // Browsing and the cart work before sign-in; the cart is kept on the device.
      { path: routes.cart, element: <CartPage /> },
      { path: routes.orders, element: <MyOrdersPage /> },
      {
        // Sign-in is required to place an order and to open one of your own orders.
        element: <RequireAuth loginPath={routes.login} />,
        children: [
          { path: routes.checkout, element: <CheckoutPage /> },
          { path: routes.order, element: <OrderDetailPage /> },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
