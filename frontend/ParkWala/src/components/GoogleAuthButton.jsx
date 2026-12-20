import { authService } from '../services/authService.js';
import googleIcon from '../assets/brand-badge/google-icon.svg';

export default function GoogleAuthButton({ label = 'Sign in with Google' }) {
  return (
    <button
      type="button"
      className="pw-btn pw-btn-google"
      onClick={() => {
        window.location.href = authService.getGoogleLoginUrl();
      }}
    >
      <img src={googleIcon} alt="" className="pw-google-icon" />
      <span>{label}</span>
    </button>
  );
}