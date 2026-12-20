import { Outlet } from 'react-router-dom';
import Footer from '../components/Footer.jsx';

export default function DashboardLayout() {
  return (
    <div className="pw-page">
      <main className="pw-dash-main">
        <div className="pw-container" style={{ paddingTop: 24, paddingBottom: 36 }}>
          <Outlet />
        </div>
      </main>
      <Footer variant="admin" />
    </div>
  );
}