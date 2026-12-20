import { useState } from 'react';
import { Mail } from 'lucide-react';
import { publicService } from '../services/publicService.js';
import { usePopupToast } from '../context/PopupToastContext.jsx';
import { getFriendlyError } from '../utils/errorMessages.js';
import { ENV } from '../config/env.js';

function LinkedinIcon({ size = 18 }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
      <path d="M19 3a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h14m-.5 15.5v-5.3a3.26 3.26 0 0 0-3.26-3.26c-.85 0-1.84.52-2.28 1.3v-1.11h-2.79v8.37h2.79v-4.93c0-.77.62-1.4 1.39-1.4a1.4 1.4 0 0 1 1.4 1.4v4.93h2.75M6.88 8.56a1.68 1.68 0 0 0 1.68-1.68c0-.93-.75-1.69-1.68-1.69a1.69 1.69 0 0 0-1.69 1.69c0 .93.76 1.68 1.69 1.68m1.39 9.94v-8.37H5.5v8.37h2.77z" />
    </svg>
  );
}

function InstagramIcon({ size = 18 }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect x="2" y="2" width="20" height="20" rx="5" ry="5" />
      <path d="M16 11.37A4 4 0 1 1 12.63 8 4 4 0 0 1 16 11.37z" />
      <line x1="17.5" y1="6.5" x2="17.51" y2="6.5" />
    </svg>
  );
}

export default function Footer({ variant = 'default' }) {
  const popup = usePopupToast();
  const [form, setForm] = useState({ senderName: '', senderEmail: '', rating: 5, message: '' });
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    try {
      await publicService.submitFeedback(form);
      popup.success('Feedback sent for review.');
      setForm({ senderName: '', senderEmail: '', rating: 5, message: '' });
    } catch (err) {
      popup.error(getFriendlyError(err, 'Could not submit feedback.'));
    } finally {
      setSubmitting(false);
    }
  };

  const isAdminFooter = variant === 'admin';

  return (
    <footer className="pw-footer" id="footer">
      <div className="pw-container">
        <div className="pw-footer-card">
          {isAdminFooter ? (
            <div className="pw-admin-footer-row">
              <a href={`mailto:${ENV.officialEmail}`} className="pw-contact-card">
                <Mail size={18} />
                <span>{ENV.officialEmail}</span>
              </a>
              <a href={ENV.linkedinUrl} target="_blank" rel="noreferrer" className="pw-contact-card">
                <LinkedinIcon size={18} />
                <span>LinkedIn</span>
              </a>
              <a href={ENV.instagramUrl} target="_blank" rel="noreferrer" className="pw-contact-card">
                <InstagramIcon size={18} />
                <span>Instagram</span>
              </a>
            </div>
          ) : (
            <div className="pw-footer-grid">
              <form className="pw-feedback-form" onSubmit={handleSubmit}>
                <h3>Feedback</h3>
                <input
                  required
                  placeholder="Your name"
                  value={form.senderName}
                  onChange={(e) => setForm({ ...form, senderName: e.target.value })}
                />
                <input
                  type="email"
                  required
                  placeholder="Your email"
                  value={form.senderEmail}
                  onChange={(e) => setForm({ ...form, senderEmail: e.target.value })}
                />
                <textarea
                  required
                  rows={3}
                  placeholder="Your feedback"
                  value={form.message}
                  onChange={(e) => setForm({ ...form, message: e.target.value })}
                />
                <button type="submit" className="pw-btn pw-btn-green" disabled={submitting}>
                  {submitting ? 'Sending...' : 'Send Feedback'}
                </button>
              </form>

              <div className="pw-footer-contact">
                <h3>Contact</h3>
                <a href={`mailto:${ENV.officialEmail}`} className="pw-contact-link">
                  <Mail size={18} />
                  <span>{ENV.officialEmail}</span>
                </a>
                <a href={ENV.linkedinUrl} target="_blank" rel="noreferrer" className="pw-contact-link">
                  <LinkedinIcon size={18} />
                  <span>LinkedIn</span>
                </a>
                <a href={ENV.instagramUrl} target="_blank" rel="noreferrer" className="pw-contact-link">
                  <InstagramIcon size={18} />
                  <span>Instagram</span>
                </a>
              </div>
            </div>
          )}

          <div className="pw-footer-bottom">
            <span>© 2026 ParkWala. All rights reserved.</span>
            <span>Founded by Prinkle Kella • Karachi, Pakistan</span>
          </div>
        </div>
      </div>
    </footer>
  );
}