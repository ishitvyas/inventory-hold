import { useHolds } from '../hooks/useHolds.ts';
import { HoldCard } from './HoldCard.tsx';
import { ErrorBanner } from './ErrorBanner.tsx';

export function ActiveHoldsList() {
  const { data: holds, isLoading, error } = useHolds();

  const activeHolds = holds?.filter((h) => h.status === 'Active') ?? [];
  const pastHolds = holds?.filter((h) => h.status !== 'Active') ?? [];

  return (
    <section className="card holds-section">
      <h2>Active Holds ({activeHolds.length})</h2>
      {isLoading && <p className="loading-text">Loading holds...</p>}
      <ErrorBanner error={error} />

      {activeHolds.length === 0 && !isLoading && (
        <p className="empty-state">No active holds. Create one above.</p>
      )}

      <div className="holds-grid">
        {activeHolds.map((hold) => (
          <HoldCard key={hold.holdId} hold={hold} />
        ))}
      </div>

      {pastHolds.length > 0 && (
        <>
          <h3 className="past-heading">Past Holds ({pastHolds.length})</h3>
          <div className="holds-grid">
            {pastHolds.map((hold) => (
              <HoldCard key={hold.holdId} hold={hold} />
            ))}
          </div>
        </>
      )}
    </section>
  );
}
