import { get, post, del } from './client.ts';
import type { Hold, CreateHoldRequest } from './types.ts';

export function fetchHolds(): Promise<Hold[]> {
  return get<Hold[]>('/api/holds');
}

export function createHold(request: CreateHoldRequest): Promise<Hold> {
  return post<Hold>('/api/holds', request);
}

export function releaseHold(holdId: string): Promise<Hold> {
  return del<Hold>(`/api/holds/${holdId}`);
}
