import { Mail, Code2 } from 'lucide-react';
import logoHorizontalDark from '../assets/logos/logo-horizontal-dark.svg';
import avatarPlaceholder from '../assets/placeholders/avatar-placeholder.svg';
import prinklePhoto from '../assets/about/Prinkle.jpeg';

const SPECS = [
  { label: 'Project Name', value: 'ParkWala' },
  { label: 'Type', value: 'Two-sided marketplace (space owners & vehicle users)' },
  { label: 'Industry', value: 'Urban mobility and parking' },
  { label: 'Target City', value: 'Karachi (Saddar, Clifton & Gulshan-e-Iqbal)' },
  { label: 'Revenue Model', value: '15% commission per booking + monthly passes' },
  { label: 'Founder', value: 'Prinkle Kella' },
];

function InstagramIcon({ size = 18 }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect x="2" y="2" width="20" height="20" rx="5" ry="5" />
      <path d="M16 11.37A4 4 0 1 1 12.63 8 4 4 0 0 1 16 11.37z" />
      <line x1="17.5" y1="6.5" x2="17.51" y2="6.5" />
    </svg>
  );
}

function YoutubeIcon({ size = 18 }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
      <path d="M23.5 6.2a3 3 0 0 0-2.1-2.1C19.5 3.6 12 3.6 12 3.6s-7.5 0-9.4.5A3 3 0 0 0 .5 6.2 31.4 31.4 0 0 0 0 12a31.4 31.4 0 0 0 .5 5.8 3 3 0 0 0 2.1 2.1c1.9.5 9.4.5 9.4.5s7.5 0 9.4-.5a3 3 0 0 0 2.1-2.1A31.4 31.4 0 0 0 24 12a31.4 31.4 0 0 0-.5-5.8zM9.6 15.6V8.4l6.3 3.6-6.3 3.6z" />
    </svg>
  );
}

function GithubIcon({ size = 18 }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
      <path d="M12 .5A12 12 0 0 0 8.2 23.9c.6.1.8-.3.8-.6v-2.2c-3.3.7-4-1.4-4-1.4-.5-1.4-1.3-1.8-1.3-1.8-1.1-.7.1-.7.1-.7 1.2.1 1.8 1.2 1.8 1.2 1.1 1.8 2.8 1.3 3.5 1 .1-.8.4-1.3.8-1.6-2.7-.3-5.5-1.3-5.5-6 0-1.3.5-2.4 1.2-3.2-.1-.3-.5-1.5.1-3.2 0 0 1-.3 3.3 1.2a11.5 11.5 0 0 1 6 0C17.2 4.7 18.2 5 18.2 5c.6 1.7.2 2.9.1 3.2.8.8 1.2 1.9 1.2 3.2 0 4.7-2.8 5.7-5.5 6 .4.4.8 1.1.8 2.2v3.3c0 .3.2.7.8.6A12 12 0 0 0 12 .5z" />
    </svg>
  );
}

function LinkedinIcon({ size = 18 }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
      <path d="M19 3a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h14m-.5 15.5v-5.3a3.26 3.26 0 0 0-3.26-3.26c-.85 0-1.84.52-2.28 1.3v-1.11h-2.79v8.37h2.79v-4.93c0-.77.62-1.4 1.39-1.4a1.4 1.4 0 0 1 1.4 1.4v4.93h2.75M6.88 8.56a1.68 1.68 0 0 0 1.68-1.68c0-.93-.75-1.69-1.68-1.69a1.69 1.69 0 0 0-1.69 1.69c0 .93.76 1.68 1.69 1.68m1.39 9.94v-8.37H5.5v8.37h2.77z" />
    </svg>
  );
}

const PRINKLE_LINKS = [
  {
    label: 'Instagram',
    href: 'https://www.instagram.com/prinkle_maheshwari/',
    icon: InstagramIcon,
  },
  {
    label: 'YouTube',
    href: 'https://www.youtube.com/@Prinkle_maheshwari',
    icon: YoutubeIcon,
  },
  {
    label: 'GitHub',
    href: 'https://github.com/PrinkleMahshwari',
    icon: GithubIcon,
  },
  {
    label: 'LinkedIn',
    href: 'https://linkedin.com/in/prinkle-maheshwari-544417292',
    icon: LinkedinIcon,
  },
  {
    label: 'Gmail',
    href: 'mailto:prinklekellabe1st@gmail.com',
    icon: Mail,
  },
  {
    label: 'LeetCode',
    href: 'https://leetcode.com/u/prinkle-kella/',
    icon: Code2,
  },
];

export default function AboutSection({ founderImage = prinklePhoto }) {
  return (
    <>
      <section className="pw-section pw-alt-bg" id="about-app">
        <div className="pw-container">
          <div className="pw-about-card">
            <div className="pw-about-app">
              <img
                src={logoHorizontalDark}
                alt="ParkWala"
                className="pw-about-logo"
                onError={(e) => {
                  e.currentTarget.style.display = 'none';
                }}
              />
              <div>
                <h2 className="pw-heading-l">About ParkWala</h2>
                <p>
                  ParkWala is a web-based marketplace for parking in Karachi. People who have unused
                  parking space, such as a driveway, a shop frontage, an office basement or a private
                  plot, can list it and rent it out by the hour, day or month. Drivers and riders
                  search near their destination, book a space from their phone, pay in the app and
                  get a QR code that is scanned when they arrive.
                </p>
                <p>
                  The first version is for cars and motorcycles, starting in three busy parts of
                  Karachi: Saddar, Clifton and Gulshan-e-Iqbal. It is built as a mobile-friendly web
                  app, so nothing needs to be installed, and every listed space is checked before it
                  goes live.
                </p>
              </div>
            </div>

            <div className="pw-specs-grid">
              {SPECS.map((s) => (
                <div key={s.label} className="pw-spec-item">
                  <span>{s.label}</span>
                  <strong>{s.value}</strong>
                </div>
              ))}
            </div>
          </div>
        </div>
      </section>

      <section className="pw-section" id="founder">
        <div className="pw-container">
          <div className="pw-section-head">
            <h2 className="pw-heading-l">Founder &amp; Teammate</h2>
          </div>
          <div className="pw-team-grid">
            <article className="pw-team-card">
              <img src={founderImage} alt="Prinkle Kella" className="pw-avatar" />
              <h3>Prinkle Kella</h3>
              <span className="pw-role-tag">Founder &amp; Full-Stack / UI-UX Lead</span>
              <p>SZABIST Karachi BSSE 5C — product architecture, frontend, and design systems.</p>

              <div className="pw-connect-block">
                <span className="pw-connect-label">Get Connected on:</span>
                <div className="pw-connect-grid">
                  {PRINKLE_LINKS.map(({ label, href, icon: Icon }) => (
                    <a
                      key={label}
                      href={href}
                      target={href.startsWith('mailto:') ? undefined : '_blank'}
                      rel={href.startsWith('mailto:') ? undefined : 'noreferrer'}
                      className="pw-connect-card"
                      aria-label={label}
                      title={label}
                    >
                      <Icon size={18} />
                      <span>{label}</span>
                    </a>
                  ))}
                </div>
              </div>
            </article>

            <article className="pw-team-card">
              <img src={avatarPlaceholder} alt="Duaa Tariq" className="pw-avatar" />
              <h3>Duaa Tariq</h3>
              <span className="pw-role-tag">Co-Developer &amp; Backend / QA</span>
              <p>SZABIST Karachi BSSE 5C — backend workflows, QA test cases, and evaluation prep.</p>

              <div className="pw-connect-block">
                <span className="pw-connect-label">Connect on Gmail:</span>
                <a
                  href="mailto:bsse2480192@szabist.pk"
                  className="pw-connect-card pw-connect-card--single"
                  aria-label="Connect on Gmail"
                  title="Connect on Gmail"
                >
                  <Mail size={18} />
                  <span>Connect on Gmail</span>
                </a>
              </div>
            </article>
          </div>
        </div>
      </section>
    </>
  );
}