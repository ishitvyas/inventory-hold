import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { fetchHolds, createHold, releaseHold } from '../api/holds.ts';
import { INVENTORY_KEY } from './useInventory.ts';
import type { CreateHoldRequest } from '../api/types.ts';

export const HOLDS_KEY = ['holds'] as const;

export function useHolds() {
  return useQuery({
    queryKey: HOLDS_KEY,
    queryFn: fetchHolds,
    refetchInterval: 15_000,
  });
}

export function useCreateHold() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: CreateHoldRequest) => createHold(request),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: HOLDS_KEY });
      queryClient.invalidateQueries({ queryKey: INVENTORY_KEY });
    },
  });
}

export function useReleaseHold() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (holdId: string) => releaseHold(holdId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: HOLDS_KEY });
      queryClient.invalidateQueries({ queryKey: INVENTORY_KEY });
    },
  });
}
