import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../contexts/useAuth';

/** Guards nested routes: only authenticated users may proceed. */
export function ProtectedRoute() {
  const { status } = useAuth();

  if (status === 'initializing') {
    return <div className="auth-status-screen">Loading…</div>;
  }

  return status === 'authenticated' ? <Outlet /> : <Navigate to="/login" replace />;
}
