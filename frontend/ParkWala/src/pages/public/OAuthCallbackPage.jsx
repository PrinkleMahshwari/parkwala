import { useEffect, useRef } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { jwtDecode } from 'jwt-decode';
import { useAuth } from '../../context/AuthContext.jsx';
import { usePopupToast } from '../../context/PopupToastContext.jsx';

function resolveRole(decoded) {
  const raw =
    decoded?.role ??
    decoded?.['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ??
    'Customer';
  const value = Array.isArray(raw) ? raw[0] : raw;
  if (value === 1 || value === '1' || value === 'Admin') return 'Admin';
  if (value === 2 || value === '2' || value === 'Owner') return 'Owner';
  return 'Customer';
}

export default function OAuthCallbackPage() {
  const [params] = useSearchParams();
  const { applyToken } = useAuth();
  const popup = usePopupToast();
  const navigate = useNavigate();
  const handledRef = useRef(false);

  useEffect(() => {
    if (handledRef.current) return;
    handledRef.current = true;

    const token = params.get('token');
    const error = params.get('error');

    if (error || !token) {
      popup.error(error || 'Google Sign-In did not complete. Please try again.');
      navigate('/login', { replace: true });
      return;
    }

    try {
      const decoded = jwtDecode(token);
      const role = resolveRole(decoded);
      localStorage.setItem('pw_access_token', token);
      Promise.resolve(applyToken(token)).finally(() => {
        popup.success('Signed in with Google.');
        if (role === 'Admin') navigate('/admin', { replace: true });
        else if (role === 'Owner') navigate('/owner', { replace: true });
        else navigate('/customer', { replace: true });
      });
    } catch {
      localStorage.removeItem('pw_access_token');
      Promise.resolve(applyToken(null)).finally(() => {
        popup.error('Invalid sign-in session. Please log in again.');
        navigate('/login', { replace: true });
      });
    }
  }, [params, applyToken, popup, navigate]);

  return <div className="pw-center-state">Completing Google Sign-In...</div>;
}