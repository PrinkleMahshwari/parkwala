import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Menu, X } from 'lucide-react';
import logoHorizontalDark from '../assets/logos/logo-horizontal-dark.svg';

export default function Header() {
  const [navOpen, setNavOpen] = useState(false);

  return (
    <header className="pw-header">
      <div className="pw-header-inner">
        <Link to="/" className="pw-logo-link" onClick={() => setNavOpen(false)}>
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

        <nav className={`pw-nav ${navOpen ? 'open' : ''}`} aria-label="Primary Navigation">
          <a href="/#journey" onClick={() => setNavOpen(false)}>Journey</a>
          <a href="/#mockups" onClick={() => setNavOpen(false)}>Mockups</a>
          <a href="/#about-app" onClick={() => setNavOpen(false)}>About App</a>
          <a href="/#founder" onClick={() => setNavOpen(false)}>Team</a>
          <a href="/#testimonials" onClick={() => setNavOpen(false)}>Testimonials</a>
          <a href="/#footer" onClick={() => setNavOpen(false)}>Contact</a>
        </nav>

        <div className="pw-header-actions pw-action-row">
          <Link to="/login" className="pw-btn pw-btn-primary">
            Log in
          </Link>
          <button
            type="button"
            className="pw-hamburger-btn"
            aria-label="Toggle navigation"
            onClick={() => setNavOpen((v) => !v)}
          >
            {navOpen ? <X size={22} /> : <Menu size={22} />}
          </button>
        </div>
      </div>
    </header>
  );
}