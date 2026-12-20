// src/components/JourneySection.jsx
import { useEffect, useState } from 'react';
import { X } from 'lucide-react';
import MockupCard from './MockupCard.jsx';
import loginMockup from '../assets/mokcups/login-mokcup.png';
import homeMockup from '../assets/mokcups/home-mokcup.png';
import listSpaceMockup from '../assets/mokcups/list-space-mockup.png';
import confirmationMockup from '../assets/mokcups/confrimation-mockup.png';
import supportChatMockup from '../assets/mokcups/support-chat-mockup.png';

const JOURNEY_STAGES = [
  { step: 'Stage 1', status: 'Completed', title: 'Idea Approval', detail: 'Pivoted from Ghar Fix and approved the ParkWala two-sided marketplace concept.' },
  { step: 'Stage 2', status: 'Completed', title: 'Idea Validation', detail: 'Validated at the ITCN Asia Expo event and through social media feedback.' },
  { step: 'Stage 3', status: 'Completed', title: 'Proposal, BMC & PRD', detail: 'Finalized Business Model Canvas, project proposal, and product requirements.' },
  { step: 'Stage 4', status: 'In Progress', title: 'Design & Development', detail: 'UI mockups, RBAC dashboards, and API integration actively underway.' },
  { step: 'Stage 5', status: 'Coming Soon', title: 'Live App Coming Soon', detail: 'Pilot rollout for Saddar, Clifton, and Gulshan-e-Iqbal cars & motorcycles.' },
];

const DEFAULT_MOCKUPS = [
  { id: 'login', image: loginMockup, title: 'Sign In & OAuth', description: 'Email/password and Google OAuth sign-in screen.' },
  { id: 'home', image: homeMockup, title: 'Karachi Spot Discovery', description: 'Nearby verified parking spaces with hourly rates.' },
  { id: 'list', image: listSpaceMockup, title: 'List Your Space', description: 'Owners set pricing, rules, and availability.' },
  { id: 'confirm', image: confirmationMockup, title: 'Booking & QR Pass', description: 'Instant confirmation and arrival QR code.' },
  { id: 'chat', image: supportChatMockup, title: 'Support Chat', description: 'In-app assistance for riders and space owners.' },
];

export default function JourneySection({ mockups = DEFAULT_MOCKUPS }) {
  const [showScreens, setShowScreens] = useState(true);
  const [activeModal, setActiveModal] = useState(null);

  useEffect(() => {
    if (!activeModal) return;
    const onKey = (e) => e.key === 'Escape' && setActiveModal(null);
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [activeModal]);

  return (
    <section className="pw-section" id="journey">
      <div className="pw-container">
        <div className="pw-section-head">
          <h2 className="pw-heading-l">Our Journey</h2>
          <p>From initial validation to our upcoming Karachi launch.</p>
        </div>

        <div className="pw-journey-steps pw-journey-steps--5">
          {JOURNEY_STAGES.map((stage) => (
            <div key={stage.step} className="pw-step-card">
              <span className="pw-step-tag">{stage.step} • {stage.status}</span>
              <h3>{stage.title}</h3>
              <p>{stage.detail}</p>
            </div>
          ))}
        </div>

        <div className="pw-update-strip" id="mockups">
          <div>
            <strong>Quick Update:</strong> Live App Coming Soon — mobile-friendly web pilot in progress.
          </div>
          <button
            type="button"
            className="pw-btn pw-btn-outline"
            onClick={() => setShowScreens((v) => !v)}
          >
            {showScreens ? 'Hide Design Screens' : 'View Few Design Screens'}
          </button>
        </div>

        {showScreens && (
          <div className="pw-mockup-grid" style={{ marginTop: 24 }}>
            {mockups.map((item) => (
              <MockupCard
                key={item.id || item.title}
                {...item}
                onExpand={setActiveModal}
              />
            ))}
          </div>
        )}
      </div>

      {activeModal && (
        <div
          className="pw-lightbox-backdrop"
          role="dialog"
          aria-modal="true"
          aria-label={activeModal.title}
          onClick={() => setActiveModal(null)}
        >
          <div className="pw-lightbox-card" onClick={(e) => e.stopPropagation()}>
            <div className="pw-lightbox-head">
              <div>
                <h3>{activeModal.title}</h3>
                <p>{activeModal.description}</p>
              </div>
              <button
                type="button"
                className="pw-btn pw-btn-outline"
                aria-label="Close full screen preview"
                onClick={() => setActiveModal(null)}
              >
                <X size={18} />
              </button>
            </div>
            <div className="pw-lightbox-img-wrap">
              <img src={activeModal.image} alt={activeModal.title} className="pw-lightbox-img" />
            </div>
          </div>
        </div>
      )}
    </section>
  );
}