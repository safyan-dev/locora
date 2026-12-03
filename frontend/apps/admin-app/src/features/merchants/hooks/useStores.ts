import { useQuery } from '@tanstack/react-query'
import { fetchStores } from '../api/merchants.api'

const STORE_PAGE_SIZE = 100

/** Every store on the platform — store pickers and name lookups for admins. */
export function useStores() {
  const stores = useQuery({
    queryKey: ['admin', 'stores', 'index'] as const,
    queryFn: () => fetchStores({ page: 1, pageSize: STORE_PAGE_SIZE }),
  })

  return {
    stores: stores.data?.items ?? [],
    totalCount: stores.data?.totalCount ?? 0,
    isLoading: stores.isLoading,
    error: stores.error,
    refetch: () => void stores.refetch(),
  }
}
