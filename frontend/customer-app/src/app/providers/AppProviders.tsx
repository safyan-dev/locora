import type { ReactNode } from 'react'
import { RouterProvider } from 'react-router-dom'
import { router } from '../router'

export function AppProviders({ children }: { children?: ReactNode }) {
  if (children) {
    return <>{children}</>
  }

  return <RouterProvider router={router} />
}
