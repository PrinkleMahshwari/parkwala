// src/routes/ProtectedRoute.jsx
import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from '../context/AuthContext.jsx';
import PublicLayout from '../layouts/PublicLayout.jsx';

const ROLE_HOME = {
  Admin: '/admin',
  Owner: '/owner',
  Customer: '/customer',
};

export default function ProtectedRoute({ allowedRoles, children }) {
  const { role, loading } = useAuth();
  const location = useLocation();

  if (loading) {
    return (
      <PublicLayout>
        <div className="pw-center-state">Verifying session...</div>
      </PublicLayout>
    );
  }
  if (!role) return <Navigate to="/login" state={{ from: location }} replace />;
  if (allowedRoles && !allowedRoles.includes(role)) {
    return <Navigate to={ROLE_HOME[role] || '/error'} replace />;
  }
  return children;
}