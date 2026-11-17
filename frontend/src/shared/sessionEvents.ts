type Listener = (status: 401 | 403) => void;
const listeners = new Set<Listener>();

export function onSessionFailure(listener: Listener): () => void {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}

export function notifySessionFailure(status: 401 | 403): void {
  listeners.forEach((listener) => listener(status));
}
