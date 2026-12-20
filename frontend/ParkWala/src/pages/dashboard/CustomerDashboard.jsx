import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  Search,
  CalendarCheck,
  Car,
  Settings,
  Bell,
  UserCircle,
  LogOut,
  X,
} from 'lucide-react';
import { dashboardService } from '../../services/dashboardService.js';
import { useAuth } from '../../context/AuthContext.jsx';
import logoHorizontalDark from '../../assets/logos/logo-horizontal-dark.svg';
import avatarPlaceholder from '../../assets/placeholders/avatar-placeholder.svg';
import CustomerDiscoverTab from '../../components/customer/CustomerDiscoverTab.jsx';
import CustomerBookingsTab from '../../components/customer/CustomerBookingsTab.jsx';
import CustomerVehiclesTab from '../../components/customer/CustomerVehiclesTab.jsx';
import CustomerSettingsTab from '../../components/customer/CustomerSettingsTab.jsx';

const TABS = [
  { id: 'discover', label: 'Discover', icon: Search },
  { id: 'bookings', label: 'My Bookings', icon: CalendarCheck },
  { id: 'vehicles', label: 'Vehicles', icon: Car },
  { id: 'notifications', label: 'Notifications', icon: Bell },
  { id: 'settings', label: 'Settings', icon: Settings },
];

export default function CustomerDashboard() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [activeTab, setActiveTab] = useState('discover');
  const [summary, setSummary] = useState(null);
  const [notifications, setNotifications] = useState([]);
  const [profileOpen, setProfileOpen] = useState(false);

  const loadSummary = () => {
    dashboardService
      .getCustomerDashboard()
      .then((data) => setSummary(data))
      .catch(() => setSummary(null));
  };

  useEffect(() => {
    let active = true;
    loadSummary();

    dashboardService
      .getNotifications?.(user?.role)
      ?.then((list) => {
        if (active) setNotifications(Array.isArray(list) ? list : []);
      })
      .catch(() => {
        if (active) setNotifications([]);
      });

    return () => {
      active = false;
    };
  }, [user?.role]);

  const unreadCount = notifications.filter((n) => !n.isRead).length;

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  return (
    <section className="pw-customer-console">
      <div className="pw-admin-header-bar">
        <div className="pw-action-row" style={{ gap: 12 }}>
          <Link to="/" className="pw-logo-link">
            <img
              src={logoHorizontalDark}
              alt="ParkWala"
              className="pw-logo-horizontal"
              onError={(e) => {
                e.currentTarget.style.display = 'none';
              }}
            />
          </Link>
          <h1 className="pw-heading-l">Customer Dashboard</h1>
        </div>

        <div className="pw-action-row">
          <button
            type="button"
            className="pw-btn pw-btn-outline"
            onClick={() => setActiveTab('notifications')}
            aria-label="Open notifications"
          >
            <Bell size={16} />
            <span>{unreadCount > 0 ? `Alerts (${unreadCount})` : 'Notifications'}</span>
          </button>

          <button
            type="button"
            className="pw-btn pw-btn-outline"
            onClick={() => setProfileOpen(true)}
          >
            <UserCircle size={16} />
            <span>View Profile</span>
          </button>

          <button type="button" className="pw-btn pw-btn-primary" onClick={handleLogout}>
            <LogOut size={16} />
            <span>Log out</span>
          </button>
        </div>
      </div>

      <div className="pw-kpi-grid" style={{ marginBottom: 20 }}>
        <div className="pw-kpi-card"><span>Total Bookings</span><strong>{summary?.totalBookings ?? 0}</strong></div>
        <div className="pw-kpi-card"><span>Active Bookings</span><strong>{summary?.activeBookings ?? 0}</strong></div>
        <div className="pw-kpi-card"><span>Saved Vehicles</span><strong>{summary?.savedVehicles ?? 0}</strong></div>
      </div>

      <div className="pw-tab-strip" style={{ marginBottom: 20 }}>
        {TABS.map(({ id, label, icon: Icon }) => (
          <button
            key={id}
            type="button"
            className={`pw-btn ${activeTab === id ? 'pw-btn-primary' : 'pw-btn-outline'}`}
            onClick={() => setActiveTab(id)}
          >
            <Icon size={16} />
            <span>{label}</span>
          </button>
        ))}
      </div>

      {activeTab === 'discover' && <CustomerDiscoverTab onBooked={loadSummary} />}
      {activeTab === 'bookings' && <CustomerBookingsTab />}
      {activeTab === 'vehicles' && <CustomerVehiclesTab />}
      {activeTab === 'notifications' && (
        <div className="pw-panel">
          <h3 className="pw-section-title" style={{ marginBottom: 12 }}>Notifications</h3>
          {notifications.length === 0 ? (
            <div className="pw-empty-state">No notifications yet.</div>
          ) : (
            <div className="pw-auth-form">
              {notifications.map((n) => (
                <div key={n.id} className="pw-spec-item">
                  <strong>{n.title || 'System Alert'}</strong>
                  <span>{n.message}</span>
                </div>
              ))}
            </div>
          )}
        </div>
      )}
      {activeTab === 'settings' && <CustomerSettingsTab />}

      {profileOpen && (
        <div className="pw-lightbox-backdrop" onClick={() => setProfileOpen(false)}>
          <div className="pw-lightbox-card" style={{ maxWidth: 440 }} onClick={(e) => e.stopPropagation()}>
            <div className="pw-lightbox-head">
              <div className="pw-action-row">
                <img
                  src={user?.profileImageUrl || avatarPlaceholder}
                  alt="Customer profile"
                  className="pw-avatar"
                />
                <div>
                  <h3>{user?.fullName || 'ParkWala Customer'}</h3>
                  <p>{user?.email || 'Authenticated Session'}</p>
                </div>
              </div>
              <button
                type="button"
                className="pw-btn pw-btn-outline"
                aria-label="Close profile"
                onClick={() => setProfileOpen(false)}
              >
                <X size={18} />
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}