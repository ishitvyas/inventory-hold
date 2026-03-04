import { get } from './client.ts';
import type { InventoryItem } from './types.ts';

export function fetchInventory(): Promise<InventoryItem[]> {
  return get<InventoryItem[]>('/api/inventory');
}
