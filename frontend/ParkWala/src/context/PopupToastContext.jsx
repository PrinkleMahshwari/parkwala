import { createContext, useCallback, useContext, useRef, useState } from 'react';
import { X, AlertCircle, CheckCircle2, Info } from 'lucide-react';

const PopupToastContext = createContext(null);

export function PopupToastProvider({ children }) {
  const [toasts, setToasts] = useState([]);
  const timersRef = useRef(new Map());

  const dismiss = useCallback((id) => {
    const timer = timersRef.current.get(id);
    if (timer) {
      clearTimeout(timer);
      timersRef.current.delete(id);
    }
    setToasts((prev) => prev.map((t) => (t.id === id ? { ...t, closing: true } : t)));
    setTimeout(() => {
      setToasts((prev) => prev.filter((t) => t.id !== id));
    }, 280);
  }, []);

  const showToast = useCallback(
    (message, type = 'info') => {
      const id = `${Date.now()}-${Math.random().toString(36).slice(2, 7)}`;
      setToasts((prev) => [...prev.slice(-3), { id, message, type, closing: false }]);
      const timer = setTimeout(() => dismiss(id), 5000);
      timersRef.current.set(id, timer);
      return id;
    },
    [dismiss]
  );

  const api = {
    show: showToast,
    success: (msg) => showToast(msg, 'success'),
    error: (msg) => showToast(msg, 'error'),
    info: (msg) => showToast(msg, 'info'),
  };

  return (
    <PopupToastContext.Provider value={api}>
      {children}
      <div className="pw-popup-stack" aria-live="polite" aria-atomic="false">
        {toasts.map((t) => (
          <div
            key={t.id}
            className={`pw-popup-toast pw-popup-toast--${t.type} ${t.closing ? 'is-closing' : ''}`}
            role="status"
          >
            <span className="pw-popup-icon" aria-hidden="true">
              {t.type === 'error' ? (
                <AlertCircle size={18} />
              ) : t.type === 'success' ? (
                <CheckCircle2 size={18} />
              ) : (
                <Info size={18} />
              )}
            </span>
            <p className="pw-popup-msg">{t.message}</p>
            <button
              type="button"
              className="pw-popup-close"
              aria-label="Close notification"
              onClick={() => dismiss(t.id)}
            >
              <X size={16} />
            </button>
          </div>
        ))}
      </div>
    </PopupToastContext.Provider>
  );
}

export function usePopupToast() {
  const ctx = useContext(PopupToastContext);
  if (!ctx) {
    return {
      show: () => {},
      success: () => {},
      error: () => {},
      info: () => {},
    };
  }
  return ctx;
}