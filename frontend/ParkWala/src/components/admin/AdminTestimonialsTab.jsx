import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

export default function AdminTestimonialsTab() {
  const [items, setItems] = useState([]);

  const load = () =>
    dashboardService
      .getFeedbacks()
      .then((list) => setItems(Array.isArray(list) ? list : []))
      .catch((err) => {
        setItems([]);
        toast.error(getFriendlyError(err, 'Could not load feedback.'));
      });

  useEffect(() => {
    load();
  }, []);

  const toggleFeature = async (item) => {
    try {
      await dashboardService.featureFeedback(item.id, {
        isApproved: true,
        isFeatured: !item.isFeatured,
      });
      toast.success('Updated testimonial curation.');
      load();
    } catch (err) {
      toast.error(getFriendlyError(err, 'Could not update feedback.'));
    }
  };

  return (
    <div className="pw-panel">
      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>Sender</th>
              <th>Rating</th>
              <th>Message</th>
              <th>Featured</th>
              <th>Action</th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr><td colSpan={5}>No feedback submissions yet.</td></tr>
            ) : (
              items.map((f) => (
                <tr key={f.id}>
                  <td>{f.senderName}</td>
                  <td>{f.rating}/5</td>
                  <td>{f.message}</td>
                  <td>{f.isFeatured ? 'Yes' : 'No'}</td>
                  <td>
                    <button type="button" className="pw-btn pw-btn-primary" onClick={() => toggleFeature(f)}>
                      {f.isFeatured ? 'Unfeature' : 'Approve & Feature'}
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}