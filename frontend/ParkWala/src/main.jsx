import React, { useEffect } from 'react';
import ReactDOM from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import App from './App.jsx';
import { AuthProvider } from './context/AuthContext.jsx';
import { PopupToastProvider, usePopupToast } from './context/PopupToastContext.jsx';
import { registerPopupToastHandler } from './utils/errorMessages.js';
import ErrorBoundary from './components/ErrorBoundary.jsx';
import './index.css';
import './App.css';
import './styles/hero-motion.css';

function ToastBridge() {
  const popup = usePopupToast();
  useEffect(() => {
    registerPopupToastHandler((msg, type) => popup[type]?.(msg) ?? popup.show(msg, type));
  }, [popup]);
  return null;
}

ReactDOM.createRoot(document.getElementById('root')).render(
  <React.StrictMode>
    <ErrorBoundary>
      <BrowserRouter>
        <PopupToastProvider>
          <ToastBridge />
          <AuthProvider>
            <App />
          </AuthProvider>
        </PopupToastProvider>
      </BrowserRouter>
    </ErrorBoundary>
  </React.StrictMode>
);