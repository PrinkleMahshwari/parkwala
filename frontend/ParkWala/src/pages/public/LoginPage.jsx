import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ShieldCheck, MapPin, QrCode } from 'lucide-react';
import { useAuth } from '../../context/AuthContext.jsx';
import { usePopupToast } from '../../context/PopupToastContext.jsx';
import { getFriendlyError } from '../../utils/errorMessages.js';
import GoogleAuthButton from '../../components/GoogleAuthButton.jsx';
import PasswordInput from '../../components/PasswordInput.jsx';

export default function LoginPage() {
  const { login } = useAuth();
  const popup = usePopupToast();
  const navigate = useNavigate();
  const [form, setForm] = useState({ email: '', password: '' });
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    try {
      const role = await login(form);
      popup.success('Signed in successfully.');
      if (role === 'Admin') navigate('/admin');
      else if (role === 'Owner') navigate('/owner');
      else navigate('/customer');
    } catch (err) {
      popup.error(getFriendlyError(err, 'Invalid email or password.'));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="pw-auth-split pw-auth-split--form-right">
      <aside className="pw-auth-showcase">
        <span className="pw-badge">ParkWala • Karachi Pilot</span>
        <h1 className="pw-heading-xl">Parking Sorted.</h1>
        <p>
          Access your Admin, Space Owner, or Driver workspace for Saddar, Clifton, and
          Gulshan-e-Iqbal.
        </p>
        <ul className="pw-auth-highlights">
          <li><MapPin size={18} /><span>Verified driveways, lots & basements</span></li>
          <li><QrCode size={18} /><span>Instant QR check-in passes</span></li>
          <li><ShieldCheck size={18} /><span>Role-based access & audit trails</span></li>
        </ul>
      </aside>

      <div className="pw-auth-card">
        <h2>Log in</h2>
        <GoogleAuthButton label="Sign in with Google" />
        <div className="pw-divider">or</div>
        <form onSubmit={handleSubmit} className="pw-auth-form">
          <input
            type="email"
            required
            placeholder="Email address"
            value={form.email}
            onChange={(e) => setForm({ ...form, email: e.target.value })}
          />
          <PasswordInput
            value={form.password}
            onChange={(e) => setForm({ ...form, password: e.target.value })}
          />
          <button type="submit" className="pw-btn pw-btn-primary" disabled={submitting}>
            {submitting ? 'Signing in...' : 'Log in'}
          </button>
        </form>
        <p className="pw-auth-switch">
          Don&apos;t have an account? <Link to="/register">Create one</Link>
        </p>
      </div>
    </div>
  );
}