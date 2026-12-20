import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Car, Wallet, CheckCircle2 } from 'lucide-react';
import { authService } from '../../services/authService.js';
import { usePopupToast } from '../../context/PopupToastContext.jsx';
import { getFriendlyError } from '../../utils/errorMessages.js';
import GoogleAuthButton from '../../components/GoogleAuthButton.jsx';
import PasswordInput from '../../components/PasswordInput.jsx';

export default function RegisterPage() {
  const navigate = useNavigate();
  const popup = usePopupToast();
  const [form, setForm] = useState({
    fullName: '',
    email: '',
    password: '',
    confirmPassword: '',
    phoneNumber: '',
    role: 'Customer',
  });
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();

    if (form.password !== form.confirmPassword) {
      popup.error('Passwords do not match.');
      return;
    }

    setSubmitting(true);
    try {
      await authService.register({
        fullName: form.fullName,
        email: form.email,
        password: form.password,
        phoneNumber: form.phoneNumber,
        role: form.role,
      });
      popup.success('Account created. Please log in.');
      navigate('/login');
    } catch (err) {
      popup.error(getFriendlyError(err, 'Registration failed.'));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="pw-auth-split pw-auth-split--form-left">
      <div className="pw-auth-card">
        <h2>Register</h2>
        <GoogleAuthButton label="Sign up with Google" />
        <div className="pw-divider">or</div>
        <form onSubmit={handleSubmit} className="pw-auth-form">
          <input
            required
            placeholder="Full name"
            value={form.fullName}
            onChange={(e) => setForm({ ...form, fullName: e.target.value })}
          />
          <input
            type="email"
            required
            placeholder="Email address"
            value={form.email}
            onChange={(e) => setForm({ ...form, email: e.target.value })}
          />
          <input
            required
            placeholder="Phone (+92 3xx...)"
            value={form.phoneNumber}
            onChange={(e) => setForm({ ...form, phoneNumber: e.target.value })}
          />
          <select
            value={form.role}
            onChange={(e) => setForm({ ...form, role: e.target.value })}
          >
            <option value="Customer">Customer</option>
            <option value="Owner">Owner</option>
          </select>
          <PasswordInput
            value={form.password}
            onChange={(e) => setForm({ ...form, password: e.target.value })}
          />
          <PasswordInput
            placeholder="Confirm password"
            value={form.confirmPassword}
            onChange={(e) => setForm({ ...form, confirmPassword: e.target.value })}
          />
          <button type="submit" className="pw-btn pw-btn-primary" disabled={submitting}>
            {submitting ? 'Creating...' : 'Register'}
          </button>
        </form>
        <p className="pw-auth-switch">
          Already have an account? <Link to="/login">Log in</Link>
        </p>
      </div>

      <aside className="pw-auth-showcase">
        <span className="pw-badge">Two-Sided Marketplace</span>
        <h1 className="pw-heading-xl">Join ParkWala.</h1>
        <p>
          List unused spaces for hourly, daily, or monthly rent—or book verified spots in seconds.
        </p>
        <ul className="pw-auth-highlights">
          <li><Car size={18} /><span>Cars & motorcycles supported</span></li>
          <li><Wallet size={18} /><span>Transparent commission & payouts</span></li>
          <li><CheckCircle2 size={18} /><span>Pre-checked listings before going live</span></li>
        </ul>
      </aside>
    </div>
  );
}