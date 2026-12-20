import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { Upload, Save } from 'lucide-react';
import { dashboardService } from '../../services/dashboardService.js';
import { useAuth } from '../../context/AuthContext.jsx';
import avatarPlaceholder from '../../assets/placeholders/avatar-placeholder.svg';

export default function OwnerSettingsTab() {
  const { user } = useAuth();
  const [theme, setTheme] = useState(() => localStorage.getItem('pw_theme') || 'light');
  const [fullName, setFullName] = useState(user?.fullName || '');
  const [phoneNumber, setPhoneNumber] = useState(user?.phoneNumber || '');
  const [businessName, setBusinessName] = useState(user?.businessName || '');
  const [photoUrl, setPhotoUrl] = useState(user?.profileImageUrl || '');
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', theme);
    localStorage.setItem('pw_theme', theme);
  }, [theme]);

  const handlePhotoUpload = async (e) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || file.size > 2 * 1024 * 1024) {
      return toast.error('Choose a JPG, PNG, or WEBP under 2 MB.');
    }
    setPhotoUrl(URL.createObjectURL(file));
    try {
      const fd = new FormData();
      fd.append('file', file);
      const res = await dashboardService.uploadProfilePhoto(fd);
      if (res?.url || res?.profileImageUrl) setPhotoUrl(res.url || res.profileImageUrl);
      toast.success('Profile picture updated.');
    } catch {
      toast.error('Upload failed; preview shown locally.');
    }
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      await dashboardService.updateProfile({
        fullName,
        phoneNumber,
        businessName,
        profileImageUrl: photoUrl || null,
      });
      toast.success('Owner settings saved.');
    } catch (err) {
      toast.error(err.response?.data?.message || 'Could not save settings.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="pw-panel pw-settings-card">
      <div className="pw-settings-head">
        <h3 className="pw-section-title">Owner Settings</h3>
        <p className="pw-muted-note">Update your owner profile, parking lot business name, and dashboard theme.</p>
      </div>

      <div className="pw-settings-profile-row">
        <img src={photoUrl || avatarPlaceholder} alt="Owner profile" className="pw-avatar" />
        <div className="pw-settings-profile-meta">
          <strong>{fullName || 'ParkWala Owner'}</strong>
          <span className="pw-muted-note">{user?.email || 'JPG, PNG, or WEBP (max 2 MB)'}</span>
        </div>
        <label className="pw-btn pw-btn-outline pw-settings-upload-btn">
          <Upload size={16} />
          <span>Change Profile Picture</span>
          <input type="file" accept="image/jpeg,image/png,image/webp" onChange={handlePhotoUpload} hidden />
        </label>
      </div>

      <form onSubmit={handleSave} className="pw-settings-form pw-settings-form--2col">
        <div className="pw-settings-field">
          <label htmlFor="owner-fullName">Full Name</label>
          <input
            id="owner-fullName"
            value={fullName}
            onChange={(e) => setFullName(e.target.value)}
            placeholder="Owner name"
          />
        </div>

        <div className="pw-settings-field">
          <label htmlFor="owner-phone">Phone Number</label>
          <input
            id="owner-phone"
            value={phoneNumber}
            onChange={(e) => setPhoneNumber(e.target.value)}
            placeholder="+92 3xx..."
          />
        </div>

        <div className="pw-settings-field">
          <label htmlFor="owner-business">Business / Lot Name</label>
          <input
            id="owner-business"
            value={businessName}
            onChange={(e) => setBusinessName(e.target.value)}
            placeholder="e.g., Clifton Plaza Parking"
          />
        </div>

        <div className="pw-settings-field">
          <label htmlFor="owner-theme">Theme</label>
          <select id="owner-theme" value={theme} onChange={(e) => setTheme(e.target.value)}>
            <option value="light">Light (Default)</option>
            <option value="dark">Dark</option>
          </select>
        </div>

        <div className="pw-settings-footer">
          <button type="submit" className="pw-btn pw-btn-primary pw-settings-submit" disabled={saving}>
            <Save size={16} />
            <span>{saving ? 'Saving...' : 'Save Settings'}</span>
          </button>
        </div>
      </form>
    </div>
  );
}