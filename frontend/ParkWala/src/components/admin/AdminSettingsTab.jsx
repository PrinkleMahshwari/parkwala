import { useEffect, useState } from 'react';
import { Palette } from 'lucide-react';
import { useAuth } from '../../context/AuthContext.jsx';

export default function AdminSettingsTab() {
  const { user } = useAuth();
  const [theme, setTheme] = useState(() => localStorage.getItem('pw_theme') || 'light');

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', theme);
    localStorage.setItem('pw_theme', theme);
  }, [theme]);

  return (
    <div className="pw-panel pw-settings-card pw-settings-card--compact">
      <div className="pw-settings-head">
        <h3 className="pw-section-title">Admin Settings</h3>
        <p className="pw-muted-note">
          Signed in as <strong>{user?.email || 'ParkWala Admin'}</strong>. Account credentials are managed server-side.
        </p>
      </div>

      <div className="pw-settings-form pw-settings-form--1col">
        <div className="pw-settings-field">
          <label htmlFor="admin-theme" className="pw-inline-field" style={{ gap: 6 }}>
            <Palette size={14} />
            <span>Appearance Theme</span>
          </label>
          <select id="admin-theme" value={theme} onChange={(e) => setTheme(e.target.value)}>
            <option value="light">Light (Default)</option>
            <option value="dark">Dark</option>
          </select>
        </div>
      </div>
    </div>
  );
}