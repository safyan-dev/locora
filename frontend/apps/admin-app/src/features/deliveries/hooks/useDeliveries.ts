import { useMutation, useQuery, useQueryClient, keepPreviousData } from '@tanstack/react-query'
import type { RegisterCourierRequest, UpdateCourierProfileRequest } from '@locora/types'
import {
  assignCourier,
  fetchCouriers,
  fetchDelivery,
  fetchDeliveryByOrder,
  fetchDeliveries,
  fetchMyCourier,
  fetchMyDeliveries,
  markDelivered,
  markFailed,
  markInTransit,
  markPickedUp,
  registerCourier,
  setCourierAvailability,
  updateCourierProfile,
} from '../api/deliveries.api'

export const deliveryKeys = {
  mine: ['admin', 'deliveries', 'mine'] as const,
  profile: ['admin', 'couriers', 'me'] as const,
  list: (page: number) => ['admin', 'deliveries', 'list', page] as const,
  couriers: ['admin', 'couriers', 'list'] as const,
  detail: (deliveryId: string) => ['admin', 'deliveries', 'detail', deliveryId] as const,
  byOrder: (orderId: string) => ['admin', 'deliveries', 'by-order', orderId] as const,
}

export function useRegisterCourier() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: RegisterCourierRequest) => registerCourier(request),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: deliveryKeys.profile })
      void queryClient.invalidateQueries({ queryKey: deliveryKeys.mine })
    },
  })
}

/** Null when this account has no courier profile yet — the page offers registration. */
export function useMyCourier(enabled: boolean) {
  return useQuery({
    queryKey: deliveryKeys.profile,
    queryFn: fetchMyCourier,
    enabled,
    retry: false,
  })
}

export function useUpdateCourierProfile() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: UpdateCourierProfileRequest) => updateCourierProfile(request),
    onSuccess: (courier) => queryClient.setQueryData(deliveryKeys.profile, courier),
  })
}

export function useCourierAvailability() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (isAvailable: boolean) => setCourierAvailability(isAvailable),
    // The PATCH echoes the updated profile, so the switch stays server-driven.
    onSuccess: (courier) => queryClient.setQueryData(deliveryKeys.profile, courier),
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

/** Server-paged platform-wide delivery list for dispatch. Admin only. */
export function useAdminDeliveries(page: number) {
  return useQuery({
    queryKey: deliveryKeys.list(page),
    queryFn: () => fetchDeliveries(page),
    placeholderData: keepPreviousData,
  })
}

/** Every registered courier, for dispatch. Admin only. */
export function useCouriers(enabled: boolean) {
  return useQuery({
    queryKey: deliveryKeys.couriers,
    queryFn: fetchCouriers,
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
    void queryClient.invalidateQueries({ queryKey: ['admin', 'deliveries', 'list'] })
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
