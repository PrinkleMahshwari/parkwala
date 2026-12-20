import { Link } from 'react-router-dom';
import {
  Home,
  LogIn,
  UserPlus,
  Compass,
  Car,
  ShieldCheck,
  Mail,
} from 'lucide-react';
import logoHorizontalDark from '../../assets/logos/logo-horizontal-dark.svg';
import { ENV } from '../../config/env.js';

const SITEMAP_LINKS = [
  { to: '/', label: 'Home & Journey', desc: 'Hero, stages, mockups & team', icon: Home },
  { to: '/login', label: 'Log in', desc: 'Sign in with email or OAuth', icon: LogIn },
  { to: '/register', label: 'Register', desc: 'Create Customer or Owner account', icon: UserPlus },
  { to: '/customer', label: 'Customer Console', desc: 'Discover spots, vehicles & QR passes', icon: Compass },
  { to: '/owner', label: 'Owner Console', desc: 'Manage spaces, bookings & payouts', icon: Car },
  { to: '/admin', label: 'Admin Console', desc: 'Moderation, verifications & logs', icon: ShieldCheck },
];

export default function ErrorPage() {
  return (
    <section className="pw-section">
      <div className="pw-container">
        <div className="pw-error-box pw-error-sitemap">
          <div className="pw-error-brand">
            <Link to="/" className="pw-logo-link">
              <img
                src={logoHorizontalDark}
                alt="ParkWala"
                className="pw-logo-horizontal"
                onError={(e) => {
                  e.currentTarget.style.display = 'none';
                }}
              />
              <span className="pw-brand-tagline">Parking Sorted</span>
            </Link>
          </div>

          <h2 className="pw-heading-l">Page Unavailable</h2>
          <p className="pw-muted-note">
            The requested route isn&apos;t available right now. Use the ParkWala sitemap below to jump
            back into your workspace.
          </p>

          <div className="pw-sitemap-grid">
            {SITEMAP_LINKS.map(({ to, label, desc, icon: Icon }) => (
              <Link key={to} to={to} className="pw-sitemap-card">
                <span className="pw-sitemap-icon" aria-hidden="true">
                  <Icon size={18} />
                </span>
                <div>
                  <strong>{label}</strong>
                  <span>{desc}</span>
                </div>
              </Link>
            ))}
          </div>

          <div className="pw-action-row" style={{ marginTop: 20 }}>
            <Link to="/" className="pw-btn pw-btn-primary">
              <Home size={16} />
              <span>Go Home</span>
            </Link>
            <a href={`mailto:${ENV.officialEmail}`} className="pw-btn pw-btn-outline">
              <Mail size={16} />
              <span>Contact Support</span>
            </a>
          </div>
        </div>
      </div>
    </section>
  );
}