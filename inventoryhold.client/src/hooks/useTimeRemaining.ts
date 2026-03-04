import { useState, useEffect } from 'react';

export function useTimeRemaining(expiresAt: string): string {
  const [remaining, setRemaining] = useState(() => computeRemaining(expiresAt));

  useEffect(() => {
    const id = setInterval(() => setRemaining(computeRemaining(expiresAt)), 1_000);
    return () => clearInterval(id);
  }, [expiresAt]);

  return remaining;
}

function computeRemaining(expiresAt: string): string {
  const diff = new Date(expiresAt).getTime() - Date.now();
  if (diff <= 0) return 'Expired';

  const totalSeconds = Math.floor(diff / 1_000);
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;

  if (minutes >= 60) {
    const hours = Math.floor(minutes / 60);
    const mins = minutes % 60;
    return `${hours}h ${mins}m`;
  }
  return `${minutes}m ${seconds.toString().padStart(2, '0')}s`;
}
