import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  BarChart3,
  Users,
  ShieldCheck,
  MessageSquareQuote,
  ScrollText,
  HelpCircle,
  Bell,
  UserCircle,
  Settings,
  MailCheck,
  LogOut,
  X,
} from 'lucide-react';
import { dashboardService } from '../../services/dashboardService.js';
import { useAuth } from '../../context/AuthContext.jsx';
import { usePopupToast } from '../../context/PopupToastContext.jsx';
import logoHorizontalDark from '../../assets/logos/logo-horizontal-dark.svg';
import avatarPlaceholder from '../../assets/placeholders/avatar-placeholder.svg';
import AdminKpiGrid from '../../components/admin/AdminKpiGrid.jsx';
import AdminUsersTable from '../../components/admin/AdminUsersTable.jsx';
import AdminVerificationsTab from '../../components/admin/AdminVerificationsTab.jsx';
import AdminTestimonialsTab from '../../components/admin/AdminTestimonialsTab.jsx';
import AdminActivityLogsTab from '../../components/admin/AdminActivityLogsTab.jsx';
import AdminQueriesTab from '../../components/admin/AdminQueriesTab.jsx';

const TABS = [
  { id: 'overview', label: 'Overview', icon: BarChart3 },
  { id: 'users', label: 'Users', icon: Users },
  { id: 'verifications', label: 'Verifications', icon: ShieldCheck },
  { id: 'testimonials', label: 'Testimonials', icon: MessageSquareQuote },
  { id: 'logs', label: 'Activity Logs', icon: ScrollText },
  { id: 'queries', label: 'Queries', icon: HelpCircle },
  { id: 'notifications', label: 'Notifications', icon: Bell },
  { id: 'settings', label: 'Settings', icon: Settings },
];

export default function AdminDashboard() {
  const { user, logout } = useAuth();
  const popup = usePopupToast();
  const navigate = useNavigate();
  const [activeTab, setActiveTab] = useState('overview');
  const [kpis, setKpis] = useState(null);
  const [notifications, setNotifications] = useState([]);
  const [profileOpen, setProfileOpen] = useState(false);
  const [sendingEmail, setSendingEmail] = useState(false);
  const [theme, setTheme] = useState(() => localStorage.getItem('pw_theme') || 'light');

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', theme);
    localStorage.setItem('pw_theme', theme);
  }, [theme]);

  useEffect(() => {
    let active = true;

    dashboardService
      .getAdminKpis?.()
      ?.then((data) => {
        if (!active) return;
        setKpis(data);
        if (!data) {
          popup.info('Admin KPI metrics are currently unavailable.');
        }
      })
      .catch(() => {
        if (!active) return;
        setKpis(null);
        popup.info('Admin KPI metrics are currently unavailable.');
      });

    dashboardService
      .getNotifications?.()
      ?.then((list) => {
        if (active) setNotifications(Array.isArray(list) ? list : []);
      })
      .catch(() => {
        if (active) setNotifications([]);
      });

    return () => {
      active = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const unreadCount = notifications.filter((n) => !n.isRead).length;

  const handleTestEmail = async () => {
    setSendingEmail(true);
    try {
      const res = await dashboardService.sendTestEmail(user?.email);
      popup.success(res?.message || 'Brevo test email dispatched.');
    } finally {
      setSendingEmail(false);
    }
  };

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  return (
    <section className="pw-admin-console">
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
          <h1 className="pw-heading-l">Admin Dashboard</h1>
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

          <button
            type="button"
            className="pw-btn pw-btn-green"
            disabled={sendingEmail}
            onClick={handleTestEmail}
          >
            <MailCheck size={16} />
            <span>{sendingEmail ? 'Sending...' : 'Test Brevo Email'}</span>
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

      {activeTab === 'overview' && <AdminKpiGrid kpis={kpis} />}
      {activeTab === 'users' && <AdminUsersTable />}
      {activeTab === 'verifications' && <AdminVerificationsTab />}
      {activeTab === 'testimonials' && <AdminTestimonialsTab />}
      {activeTab === 'logs' && <AdminActivityLogsTab />}
      {activeTab === 'queries' && <AdminQueriesTab />}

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

      {activeTab === 'settings' && (
        <div className="pw-panel" style={{ maxWidth: 460 }}>
          <h3 className="pw-section-title" style={{ marginBottom: 14 }}>Admin Settings</h3>
          <label className="pw-auth-form">
            <span>Theme</span>
            <select value={theme} onChange={(e) => setTheme(e.target.value)}>
              <option value="light">Light (Default)</option>
              <option value="dark">Dark</option>
            </select>
          </label>
        </div>
      )}

      {profileOpen && (
        <div className="pw-lightbox-backdrop" onClick={() => setProfileOpen(false)}>
          <div className="pw-lightbox-card" style={{ maxWidth: 440 }} onClick={(e) => e.stopPropagation()}>
            <div className="pw-lightbox-head">
              <div className="pw-action-row">
                <img
                  src={user?.profileImageUrl || avatarPlaceholder}
                  alt="Admin profile"
                  className="pw-avatar"
                />
                <div>
                  <h3>{user?.fullName || 'ParkWala Admin'}</h3>
                  <p>{user?.email || 'parkwala.official@gmail.com'}</p>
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