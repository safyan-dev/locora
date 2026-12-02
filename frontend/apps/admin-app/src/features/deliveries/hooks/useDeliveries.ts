import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { RegisterCourierRequest } from '@locora/types'
import {
  assignCourier,
  fetchDelivery,
  fetchDeliveryByOrder,
  fetchMyDeliveries,
  markDelivered,
  markFailed,
  markInTransit,
  markPickedUp,
  registerCourier,
  setCourierAvailability,
} from '../api/deliveries.api'

export const deliveryKeys = {
  mine: ['admin', 'deliveries', 'mine'] as const,
  detail: (deliveryId: string) => ['admin', 'deliveries', 'detail', deliveryId] as const,
  byOrder: (orderId: string) => ['admin', 'deliveries', 'by-order', orderId] as const,
}

export function useRegisterCourier() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: RegisterCourierRequest) => registerCourier(request),
    onSuccess: () => void queryClient.invalidateQueries({ queryKey: deliveryKeys.mine }),
  })
}

export function useCourierAvailability() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (isAvailable: boolean) => setCourierAvailability(isAvailable),
    onSuccess: () => void queryClient.invalidateQueries({ queryKey: deliveryKeys.mine }),
  })
}

export function useMyDeliveries(enabled: boolean) {
  return useQuery({
    queryKey: deliveryKeys.mine,
    queryFn: fetchMyDeliveries,
    enabled,
    retry: false,
  })
}

export function useDelivery(deliveryId: string) {
  return useQuery({
    queryKey: deliveryKeys.detail(deliveryId),
    queryFn: () => fetchDelivery(deliveryId),
    enabled: Boolean(deliveryId),
  })
}

export function useDeliveryByOrder(orderId: string) {
  return useQuery({
    queryKey: deliveryKeys.byOrder(orderId),
    queryFn: () => fetchDeliveryByOrder(orderId),
    enabled: Boolean(orderId),
    refetchInterval: (query) => (query.state.data ? false : 3000),
  })
}

export function useDeliveryActions(deliveryId: string) {
  const queryClient = useQueryClient()

  const onSuccess = () => {
    void queryClient.invalidateQueries({ queryKey: deliveryKeys.detail(deliveryId) })
    void queryClient.invalidateQueries({ queryKey: deliveryKeys.mine })
  }

  return {
    assign: useMutation({
      mutationFn: (courierId: string) => assignCourier(deliveryId, { courierId }),
      onSuccess,
    }),
    pickUp: useMutation({ mutationFn: () => markPickedUp(deliveryId), onSuccess }),
    inTransit: useMutation({ mutationFn: () => markInTransit(deliveryId), onSuccess }),
    delivered: useMutation({ mutationFn: () => markDelivered(deliveryId), onSuccess }),
    failed: useMutation({
      mutationFn: (notes: string | null) => markFailed(deliveryId, notes),
      onSuccess,
    }),
  }
}
