import { useInventory } from '../hooks/useInventory.ts';
import { ErrorBanner } from './ErrorBanner.tsx';

export function InventoryDashboard() {
  const { data: items, isLoading, error } = useInventory();

  return (
    <section className="card">
      <h2>Inventory Levels</h2>
      {isLoading && <p className="loading-text">Loading inventory...</p>}
      <ErrorBanner error={error} />
      {items && (
        <table className="data-table">
          <thead>
            <tr>
              <th>Product ID</th>
              <th>Name</th>
              <th>Available</th>
            </tr>
          </thead>
          <tbody>
            {items.map((item) => (
              <tr key={item.productId}>
                <td className="mono">{item.productId}</td>
                <td>{item.name}</td>
                <td className={item.quantity <= 10 ? 'low-stock' : ''}>
                  {item.quantity}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  );
}
