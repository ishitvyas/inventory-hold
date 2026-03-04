import { useQuery } from '@tanstack/react-query';
import { fetchInventory } from '../api/inventory.ts';

export const INVENTORY_KEY = ['inventory'] as const;

export function useInventory() {
  return useQuery({
    queryKey: INVENTORY_KEY,
    queryFn: fetchInventory,
    refetchInterval: 30_000,
  });
}
