import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  LayoutGrid,
  Car,
  CalendarCheck,
  Wallet,
  ShieldCheck,
  Settings,
  Bell,
  UserCircle,
  LogOut,
  X,
} from 'lucide-react';
import { dashboardService } from '../../services/dashboardService.js';
import { useAuth } from '../../context/AuthContext.jsx';
import { usePopupToast } from '../../context/PopupToastContext.jsx';
import logoHorizontalDark from '../../assets/logos/logo-horizontal-dark.svg';
import avatarPlaceholder from '../../assets/placeholders/avatar-placeholder.svg';
import OwnerKpiGrid from '../../components/owner/OwnerKpiGrid.jsx';
import OwnerSpacesTab from '../../components/owner/OwnerSpacesTab.jsx';
import OwnerBookingsTab from '../../components/owner/OwnerBookingsTab.jsx';
import OwnerWalletTab from '../../components/owner/OwnerWalletTab.jsx';
import OwnerVerificationsTab from '../../components/owner/OwnerVerificationsTab.jsx';
import OwnerSettingsTab from '../../components/owner/OwnerSettingsTab.jsx';

const TABS = [
  { id: 'overview', label: 'Overview', icon: LayoutGrid },
  { id: 'spaces', label: 'My Spaces', icon: Car },
  { id: 'bookings', label: 'Bookings', icon: CalendarCheck },
  { id: 'wallet', label: 'Wallet & Payouts', icon: Wallet },
  { id: 'verification', label: 'Verification', icon: ShieldCheck },
  { id: 'notifications', label: 'Notifications', icon: Bell },
  { id: 'settings', label: 'Settings', icon: Settings },
];

export default function OwnerDashboard() {
  const { user, logout } = useAuth();
  const popup = usePopupToast();
  const navigate = useNavigate();
  const [activeTab, setActiveTab] = useState('overview');
  const [summary, setSummary] = useState(null);
  const [notifications, setNotifications] = useState([]);
  const [profileOpen, setProfileOpen] = useState(false);

  const loadSummary = () => {
    dashboardService
      .getOwnerDashboard()
      .then((data) => setSummary(data))
      .catch(() => setSummary(null));
  };

  useEffect(() => {
    loadSummary();
    dashboardService
      .getNotifications?.()
      ?.then((list) => setNotifications(Array.isArray(list) ? list : []))
      .catch(() => setNotifications([]));
  }, []);

  const unreadCount = notifications.filter((n) => !n.isRead).length;

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  return (
    <section className="pw-owner-console">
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
          <h1 className="pw-heading-l">Owner Dashboard</h1>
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

      {activeTab === 'overview' && <OwnerKpiGrid summary={summary} />}
      {activeTab === 'spaces' && <OwnerSpacesTab />}
      {activeTab === 'bookings' && <OwnerBookingsTab />}
      {activeTab === 'wallet' && (
        <OwnerWalletTab walletBalance={summary?.walletBalance ?? 0} onRefresh={loadSummary} />
      )}
      {activeTab === 'verification' && <OwnerVerificationsTab />}
      {activeTab === 'notifications' && (
        <div className="pw-panel">
          <h3 className="pw-section-title" style={{ marginBottom: 12 }}>Notifications</h3>
          {notifications.length === 0 ? (
            <div className="pw-empty-state">No notifications available right now.</div>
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
      {activeTab === 'settings' && <OwnerSettingsTab />}

      {profileOpen && (
        <div className="pw-lightbox-backdrop" onClick={() => setProfileOpen(false)}>
          <div className="pw-lightbox-card" style={{ maxWidth: 440 }} onClick={(e) => e.stopPropagation()}>
            <div className="pw-lightbox-head">
              <div className="pw-action-row">
                <img
                  src={user?.profileImageUrl || avatarPlaceholder}
                  alt="Owner profile"
                  className="pw-avatar"
                />
                <div>
                  <h3>{user?.fullName || 'ParkWala Owner'}</h3>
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