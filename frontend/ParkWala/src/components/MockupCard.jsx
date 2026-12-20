// src/components/MockupCard.jsx
import { Maximize2 } from 'lucide-react';

export default function MockupCard({ image, title, description, tag, onExpand }) {
  return (
    <article className="pw-mockup-card">
      <div className="pw-mockup-frame">
        {image ? (
          <img src={image} alt={title} className="pw-mockup-img" />
        ) : (
          <div className="pw-mockup-placeholder">{tag || 'Screen Mockup'}</div>
        )}
      </div>
      <div className="pw-mockup-body">
        <h3>{title}</h3>
        <p>{description}</p>
        {image && (
          <button
            type="button"
            className="pw-btn pw-btn-outline pw-mockup-expand"
            onClick={() => onExpand({ image, title, description })}
          >
            <Maximize2 size={15} />
            <span>View Full Screen</span>
          </button>
        )}
      </div>
    </article>
  );
}