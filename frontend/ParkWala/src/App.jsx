import { lazy, Suspense } from 'react';
import { Routes, Route, Navigate } from 'react-router-dom';
import PublicLayout from './layouts/PublicLayout.jsx';
import DashboardLayout from './layouts/DashboardLayout.jsx';
import ProtectedRoute from './routes/ProtectedRoute.jsx';

import HomePage from './pages/public/HomePage.jsx';
import LoginPage from './pages/public/LoginPage.jsx';
import RegisterPage from './pages/public/RegisterPage.jsx';
import OAuthCallbackPage from './pages/public/OAuthCallbackPage.jsx';
import ErrorPage from './pages/public/ErrorPage.jsx';

const AdminDashboard = lazy(() => import('./pages/dashboard/AdminDashboard.jsx'));
const OwnerDashboard = lazy(() => import('./pages/dashboard/OwnerDashboard.jsx'));
const CustomerDashboard = lazy(() => import('./pages/dashboard/CustomerDashboard.jsx'));

export default function App() {
  return (
    <Suspense fallback={<div className="pw-center-state">Loading workspace...</div>}>
      <Routes>
        <Route element={<PublicLayout />}>
          <Route path="/" element={<HomePage />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/auth/callback" element={<OAuthCallbackPage />} />
        </Route>

        <Route
          path="/admin/*"
          element={
            <ProtectedRoute allowedRoles={['Admin']}>
              <DashboardLayout role="Admin" />
            </ProtectedRoute>
          }
        >
          <Route index element={<AdminDashboard />} />
        </Route>

        <Route
          path="/owner/*"
          element={
            <ProtectedRoute allowedRoles={['Owner']}>
              <DashboardLayout role="Owner" />
            </ProtectedRoute>
          }
        >
          <Route index element={<OwnerDashboard />} />
        </Route>

        <Route
          path="/customer/*"
          element={
            <ProtectedRoute allowedRoles={['Customer']}>
              <DashboardLayout role="Customer" />
            </ProtectedRoute>
          }
        >
          <Route index element={<CustomerDashboard />} />
        </Route>

        <Route path="/error" element={<ErrorPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  );
}