import { useEffect, useState } from 'react';
import { publicService } from '../services/publicService.js';

export default function TestimonialsSection() {
  const [items, setItems] = useState([]);
  const [loaded, setLoaded] = useState(false);

  useEffect(() => {
    publicService
      .getTestimonials()
      .then((res) => setItems(Array.isArray(res.data) ? res.data : res.data?.items || []))
      .catch(() => setItems([]))
      .finally(() => setLoaded(true));
  }, []);

  return (
    <section className="pw-section pw-alt-bg" id="testimonials">
      <div className="pw-container">
        <h2>Testimonials</h2>
        {loaded && items.length === 0 ? (
          <div className="pw-empty-state">No testimonials added yet.</div>
        ) : (
          <div className="pw-testimonials-grid">
            {items.map((t) => (
              <blockquote key={t.id} className="pw-quote-card">
                <p>{t.message}</p>
                <footer>— {t.senderName}</footer>
              </blockquote>
            ))}
          </div>
        )}
      </div>
    </section>
  );
}