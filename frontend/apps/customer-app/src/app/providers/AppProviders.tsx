import { createQueryClient } from '@locora/api-client'
import { AuthProvider } from '@locora/auth'
import { ThemeProvider } from '@locora/ui'
import { QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from 'react-router-dom'
import { Toaster } from 'sonner'
import { router } from '../router'

const queryClient = createQueryClient()

export function AppProviders() {
  return (
    <ThemeProvider>
      <QueryClientProvider client={queryClient}>
        {/* Bottom-center so toasts never cover the header actions; sonner's default
            z-index sits above dialogs and drawers. */}
        <Toaster position="bottom-center" richColors />
        <AuthProvider>
          <RouterProvider router={router} />
        </AuthProvider>
      </QueryClientProvider>
    </ThemeProvider>
  )
}
