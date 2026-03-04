import { useState } from 'react';
import type { Hold } from '../api/types.ts';
import { useReleaseHold } from '../hooks/useHolds.ts';
import { useTimeRemaining } from '../hooks/useTimeRemaining.ts';
import { ErrorBanner } from './ErrorBanner.tsx';

interface Props {
  hold: Hold;
}

export function HoldCard({ hold }: Props) {
  const release = useReleaseHold();
  const timeRemaining = useTimeRemaining(hold.expiresAt);
  const [confirming, setConfirming] = useState(false);

  const isActive = hold.status === 'Active' && timeRemaining !== 'Expired';
  const isExpired = hold.status === 'Active' && timeRemaining === 'Expired';

  function handleRelease() {
    release.mutate(hold.holdId, { onSuccess: () => setConfirming(false) });
  }

  const statusClass = isExpired ? 'expired' : hold.status.toLowerCase();

  return (
    <div className={`hold-card ${statusClass}`}>
      <div className="hold-header">
        <span className={`status-badge ${statusClass}`}>
          {isExpired ? 'Expired' : hold.status}
        </span>
        <span className="hold-id mono">{hold.holdId.slice(0, 12)}...</span>
      </div>

      <div className="hold-details">
        <div className="detail-row">
          <span className="detail-label">Product</span>
          <span className="mono">{hold.productId}</span>
        </div>
        <div className="detail-row">
          <span className="detail-label">Quantity</span>
          <span>{hold.quantity}</span>
        </div>
        {hold.customerId && (
          <div className="detail-row">
            <span className="detail-label">Customer</span>
            <span>{hold.customerId}</span>
          </div>
        )}
        {hold.orderId && (
          <div className="detail-row">
            <span className="detail-label">Order</span>
            <span>{hold.orderId}</span>
          </div>
        )}
        <div className="detail-row">
          <span className="detail-label">Created</span>
          <span>{new Date(hold.createdAt).toLocaleTimeString()}</span>
        </div>
        {isActive && (
          <div className="detail-row">
            <span className="detail-label">Time Left</span>
            <span className={`countdown ${timeRemaining.startsWith('0') || timeRemaining.startsWith('1m') ? 'urgent' : ''}`}>
              {timeRemaining}
            </span>
          </div>
        )}
        {hold.releasedAt && (
          <div className="detail-row">
            <span className="detail-label">Released</span>
            <span>{new Date(hold.releasedAt).toLocaleTimeString()}</span>
          </div>
        )}
      </div>

      <ErrorBanner error={release.error} onDismiss={() => release.reset()} />

      {(isActive || isExpired) && hold.status !== 'Released' && (
        <div className="hold-actions">
          {!confirming ? (
            <button
              className="btn btn-danger"
              onClick={() => setConfirming(true)}
              disabled={release.isPending}
            >
              Release Hold
            </button>
          ) : (
            <div className="confirm-group">
              <span className="confirm-text">Release this hold?</span>
              <button
                className="btn btn-danger"
                onClick={handleRelease}
                disabled={release.isPending}
              >
                {release.isPending ? 'Releasing...' : 'Confirm'}
              </button>
              <button
                className="btn btn-secondary"
                onClick={() => setConfirming(false)}
                disabled={release.isPending}
              >
                Cancel
              </button>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
