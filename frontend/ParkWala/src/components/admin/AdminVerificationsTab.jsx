import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

export default function AdminVerificationsTab() {
  const [rows, setRows] = useState([]);
  const [remarksById, setRemarksById] = useState({});

  const load = async () => {
    try {
      const list = await dashboardService.getVerifications({ status: 'Pending' });
      setRows(Array.isArray(list) ? list : []);
    } catch (err) {
      setRows([]);
      toast.error(getFriendlyError(err, 'Could not load verifications.'));
    }
  };

  useEffect(() => {
    load();
  }, []);

  const decide = async (id, decision) => {
    const remarks = remarksById[id] || (decision === 'Reject' ? 'Verification rejected' : 'Approved');
    try {
      await dashboardService.reviewVerification(id, { decision, remarks });
      toast.success(`Request ${decision.toLowerCase()}ed.`);
      load();
    } catch (err) {
      toast.error(getFriendlyError(err, 'Review action failed.'));
    }
  };

  return (
    <div className="pw-panel">
      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>ID</th>
              <th>Type</th>
              <th>Owner</th>
              <th>Status</th>
              <th>Remarks</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {rows.length === 0 ? (
              <tr><td colSpan={6}>No pending verification requests.</td></tr>
            ) : (
              rows.map((r) => (
                <tr key={r.id}>
                  <td>#{r.id}</td>
                  <td>{r.requestType}</td>
                  <td>{r.ownerName || `Owner #${r.ownerId}`}</td>
                  <td>{r.status}</td>
                  <td>
                    <input
                      type="text"
                      placeholder="Optional remarks / reason..."
                      value={remarksById[r.id] || ''}
                      onChange={(e) => setRemarksById((prev) => ({ ...prev, [r.id]: e.target.value }))}
                    />
                  </td>
                  <td className="pw-action-row">
                    <button type="button" className="pw-btn pw-btn-green" onClick={() => decide(r.id, 'Approve')}>
                      Approve
                    </button>
                    <button type="button" className="pw-btn pw-btn-outline" onClick={() => decide(r.id, 'Reject')}>
                      Reject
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