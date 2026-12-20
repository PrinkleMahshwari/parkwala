import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { Upload, Save } from 'lucide-react';
import { dashboardService } from '../../services/dashboardService.js';
import { useAuth } from '../../context/AuthContext.jsx';
import { getFriendlyError } from '../../utils/errorMessages.js';
import avatarPlaceholder from '../../assets/placeholders/avatar-placeholder.svg';

const MAX_BYTES = 2 * 1024 * 1024;
const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

export default function CustomerSettingsTab() {
  const { user } = useAuth();
  const [theme, setTheme] = useState(() => localStorage.getItem('pw_theme') || 'light');
  const [fullName, setFullName] = useState(user?.fullName || '');
  const [phoneNumber, setPhoneNumber] = useState(user?.phoneNumber || '');
  const [preferredArea, setPreferredArea] = useState(user?.preferredArea || 'Clifton');
  const [drivingLicenseNumber, setDrivingLicenseNumber] = useState(user?.drivingLicenseNumber || '');
  const [licenseDocUrl, setLicenseDocUrl] = useState(user?.licenseDocumentUrl || '');
  const [photoUrl, setPhotoUrl] = useState(user?.profileImageUrl || '');
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', theme);
    localStorage.setItem('pw_theme', theme);
  }, [theme]);

  const validateFile = (file) =>
    file && ALLOWED_TYPES.includes(file.type) && file.size <= MAX_BYTES;

  const handlePhotoUpload = async (e) => {
    const file = e.target.files?.[0];
    if (!validateFile(file)) {
      return toast.error('Choose a JPG, PNG, or WEBP under 2 MB.');
    }
    setPhotoUrl(URL.createObjectURL(file));
    try {
      const fd = new FormData();
      fd.append('file', file);
      const res = await dashboardService.uploadProfilePhoto(fd);
      if (res?.url || res?.profileImageUrl) setPhotoUrl(res.url || res.profileImageUrl);
      toast.success('Profile picture updated.');
    } catch (err) {
      toast.error(getFriendlyError(err, 'Photo upload failed; preview shown locally.'));
    }
  };

  const handleLicenseUpload = async (e) => {
    const file = e.target.files?.[0];
    if (!validateFile(file)) {
      return toast.error('License image must be JPG, PNG, or WEBP under 2 MB.');
    }
    setLicenseDocUrl(URL.createObjectURL(file));
    try {
      const fd = new FormData();
      fd.append('file', file);
      const res = await dashboardService.uploadLicenseDocument(fd);
      if (res?.url || res?.documentUrl) setLicenseDocUrl(res.url || res.documentUrl);
      toast.success('Driving license document uploaded.');
    } catch (err) {
      toast.error(getFriendlyError(err, 'License upload failed; preview shown locally.'));
    }
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      await dashboardService.updateProfile({
        fullName,
        phoneNumber,
        preferredArea,
        drivingLicenseNumber: drivingLicenseNumber || null,
        licenseDocumentUrl: licenseDocUrl || null,
        profileImageUrl: photoUrl || null,
      });
      toast.success('Customer settings saved.');
    } catch (err) {
      toast.error(getFriendlyError(err, 'Could not save settings.'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="pw-panel pw-settings-card">
      <div className="pw-settings-head">
        <h3 className="pw-section-title">Customer Settings</h3>
        <p className="pw-muted-note">Manage your profile, preferred parking area, driving license, and theme.</p>
      </div>

      <div className="pw-settings-profile-row">
        <img src={photoUrl || avatarPlaceholder} alt="Customer profile" className="pw-avatar" />
        <div className="pw-settings-profile-meta">
          <strong>{fullName || 'ParkWala Customer'}</strong>
          <span className="pw-muted-note">{user?.email || 'JPG, PNG, or WEBP (max 2 MB)'}</span>
        </div>
        <label className="pw-btn pw-btn-outline pw-settings-upload-btn">
          <Upload size={16} />
          <span>Upload Profile Picture</span>
          <input type="file" accept="image/jpeg,image/png,image/webp" onChange={handlePhotoUpload} hidden />
        </label>
      </div>

      <form onSubmit={handleSave} className="pw-settings-form">
        <div className="pw-settings-field">
          <label htmlFor="cust-fullName">Full Name</label>
          <input
            id="cust-fullName"
            value={fullName}
            onChange={(e) => setFullName(e.target.value)}
            placeholder="Your name"
          />
        </div>

        <div className="pw-settings-field">
          <label htmlFor="cust-phone">Phone Number</label>
          <input
            id="cust-phone"
            value={phoneNumber}
            onChange={(e) => setPhoneNumber(e.target.value)}
            placeholder="+92 3xx..."
          />
        </div>

        <div className="pw-settings-field">
          <label htmlFor="cust-area">Preferred Area</label>
          <select id="cust-area" value={preferredArea} onChange={(e) => setPreferredArea(e.target.value)}>
            <option value="Clifton">Clifton</option>
            <option value="Saddar">Saddar</option>
            <option value="Gulshan-e-Iqbal">Gulshan-e-Iqbal</option>
            <option value="DHA">DHA</option>
          </select>
        </div>

        <div className="pw-settings-field">
          <label htmlFor="cust-license">Driving License Number</label>
          <input
            id="cust-license"
            value={drivingLicenseNumber}
            onChange={(e) => setDrivingLicenseNumber(e.target.value)}
            placeholder="e.g., KHI-DL-2026-12345"
          />
        </div>

        <div className="pw-settings-field">
          <label htmlFor="cust-theme">Theme</label>
          <select id="cust-theme" value={theme} onChange={(e) => setTheme(e.target.value)}>
            <option value="light">Light (Default)</option>
            <option value="dark">Dark</option>
          </select>
        </div>

        <div className="pw-settings-field pw-settings-field--upload">
          <span className="pw-settings-label">License Document</span>
          <div className="pw-settings-upload-row">
            <label className="pw-btn pw-btn-outline pw-settings-upload-btn">
              <Upload size={16} />
              <span>Upload License Document</span>
              <input type="file" accept="image/jpeg,image/png,image/webp" onChange={handleLicenseUpload} hidden />
            </label>
            {licenseDocUrl && (
              <img src={licenseDocUrl} alt="License preview" className="pw-thumb-preview" />
            )}
          </div>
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