export type TopUpStatus = 'pending' | 'succeeded' | 'failed' | 'canceled' | 'reversed' | 'unknown';

export interface IssuingTopUp {
  id: string;
  stripeTopUpId: string;
  /** Smallest currency unit (cents). */
  amount: number;
  currency: string;
  description: string | null;
  status: TopUpStatus;
  createdAt: string;
  updatedAt: string;
}

export interface CreateIssuingTopUpRequest {
  /** Smallest currency unit (cents). 100000 = $1,000.00 */
  amount: number;
  currency: string;
  description: string | null;
}

export interface Money {
  amount: number;
  currency: string;
}

export interface IssuingBalance {
  available: Money[];
}
