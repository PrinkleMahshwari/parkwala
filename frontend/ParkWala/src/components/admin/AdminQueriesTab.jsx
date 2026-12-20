import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

export default function AdminQueriesTab() {
  const [queries, setQueries] = useState([]);
  const [replies, setReplies] = useState({});

  const load = () =>
    dashboardService
      .getQueries()
      .then((list) => setQueries(Array.isArray(list) ? list : []))
      .catch((err) => {
        setQueries([]);
        toast.error(getFriendlyError(err, 'Could not load support queries.'));
      });

  useEffect(() => {
    load();
  }, []);

  const handleResolve = async (id) => {
    const adminReply = replies[id];
    if (!adminReply?.trim()) return toast.error('Enter a reply first.');
    try {
      await dashboardService.resolveQuery(id, { adminReply });
      toast.success('Query resolved.');
      load();
    } catch (err) {
      toast.error(getFriendlyError(err, 'Failed to resolve query.'));
    }
  };

  return (
    <div className="pw-panel">
      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>Sender</th>
              <th>Subject</th>
              <th>Status</th>
              <th>Reply</th>
              <th>Action</th>
            </tr>
          </thead>
          <tbody>
            {queries.length === 0 ? (
              <tr><td colSpan={5}>No support queries.</td></tr>
            ) : (
              queries.map((q) => (
                <tr key={q.id}>
                  <td>{q.senderName}</td>
                  <td>{q.subject}</td>
                  <td>{q.status}</td>
                  <td>
                    <input
                      type="text"
                      placeholder="Write admin reply..."
                      value={replies[q.id] ?? q.adminReply ?? ''}
                      onChange={(e) => setReplies((prev) => ({ ...prev, [q.id]: e.target.value }))}
                    />
                  </td>
                  <td>
                    <button type="button" className="pw-btn pw-btn-primary" onClick={() => handleResolve(q.id)}>
                      Resolve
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