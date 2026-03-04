import { useState, type FormEvent } from 'react';
import { useInventory } from '../hooks/useInventory.ts';
import { useCreateHold } from '../hooks/useHolds.ts';
import { ErrorBanner } from './ErrorBanner.tsx';

export function CreateHoldForm() {
  const { data: items } = useInventory();
  const createHold = useCreateHold();

  const [productId, setProductId] = useState('');
  const [quantity, setQuantity] = useState(1);
  const [customerId, setCustomerId] = useState('');
  const [orderId, setOrderId] = useState('');
  const [expirationMinutes, setExpirationMinutes] = useState(15);

  function handleSubmit(e: FormEvent) {
    e.preventDefault();
    if (!productId) return;

    createHold.mutate(
      {
        productId,
        quantity,
        customerId: customerId || undefined,
        orderId: orderId || undefined,
        expirationMinutes,
      },
      {
        onSuccess: () => {
          setQuantity(1);
          setCustomerId('');
          setOrderId('');
          setExpirationMinutes(15);
        },
      },
    );
  }

  const selectedItem = items?.find((i) => i.productId === productId);

  return (
    <section className="card">
      <h2>Create Hold</h2>
      <ErrorBanner
        error={createHold.error}
        onDismiss={() => createHold.reset()}
      />
      {createHold.isSuccess && (
        <div className="success-banner" role="status">
          Hold <span className="mono">{createHold.data.holdId}</span> created
          successfully.
        </div>
      )}
      <form onSubmit={handleSubmit} className="hold-form">
        <div className="form-row">
          <label htmlFor="productId">Product</label>
          <select
            id="productId"
            value={productId}
            onChange={(e) => setProductId(e.target.value)}
            required
          >
            <option value="">Select a product...</option>
            {items?.map((item) => (
              <option key={item.productId} value={item.productId}>
                {item.name} ({item.productId}) — {item.quantity} available
              </option>
            ))}
          </select>
        </div>

        <div className="form-row">
          <label htmlFor="quantity">Quantity</label>
          <input
            id="quantity"
            type="number"
            min={1}
            max={selectedItem?.quantity ?? 9999}
            value={quantity}
            onChange={(e) => setQuantity(Number(e.target.value))}
            required
          />
        </div>

        <div className="form-row">
          <label htmlFor="expiration">Expiration (min)</label>
          <input
            id="expiration"
            type="number"
            min={1}
            max={1440}
            value={expirationMinutes}
            onChange={(e) => setExpirationMinutes(Number(e.target.value))}
          />
        </div>

        <div className="form-row">
          <label htmlFor="customerId">Customer ID</label>
          <input
            id="customerId"
            type="text"
            placeholder="Optional"
            value={customerId}
            onChange={(e) => setCustomerId(e.target.value)}
          />
        </div>

        <div className="form-row">
          <label htmlFor="orderId">Order ID</label>
          <input
            id="orderId"
            type="text"
            placeholder="Optional"
            value={orderId}
            onChange={(e) => setOrderId(e.target.value)}
          />
        </div>

        <button type="submit" className="btn btn-primary" disabled={createHold.isPending}>
          {createHold.isPending ? 'Creating...' : 'Place Hold'}
        </button>
      </form>
    </section>
  );
}
