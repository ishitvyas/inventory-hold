export type HoldStatus = 'Active' | 'Released' | 'Expired';

export interface InventoryItem {
  productId: string;
  name: string;
  quantity: number;
}

export interface Hold {
  holdId: string;
  productId: string;
  quantity: number;
  status: HoldStatus;
  createdAt: string;
  expiresAt: string;
  releasedAt: string | null;
  customerId: string | null;
  orderId: string | null;
}

export interface CreateHoldRequest {
  productId: string;
  quantity: number;
  customerId?: string;
  orderId?: string;
  expirationMinutes?: number;
}

export interface ApiError {
  code: string;
  message: string;
  detail?: string;
}
