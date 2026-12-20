import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { useDebounce } from '../../hooks/useDebounce.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

export default function AdminActivityLogsTab() {
  const [logs, setLogs] = useState([]);
  const [search, setSearch] = useState('');
  const debounced = useDebounce(search, 350);

  useEffect(() => {
    dashboardService
      .getActivityLogs({ search: debounced || undefined })
      .then((list) => setLogs(Array.isArray(list) ? list : []))
      .catch((err) => {
        setLogs([]);
        toast.error(getFriendlyError(err, 'Could not load activity logs.'));
      });
  }, [debounced]);

  return (
    <div className="pw-panel">
      <div className="pw-toolbar">
        <input
          type="search"
          placeholder="Filter audit logs by action or entity..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
      </div>
      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>Action</th>
              <th>Entity</th>
              <th>Details</th>
              <th>Timestamp (UTC)</th>
            </tr>
          </thead>
          <tbody>
            {logs.length === 0 ? (
              <tr><td colSpan={4}>No audit logs found.</td></tr>
            ) : (
              logs.map((l) => (
                <tr key={l.id}>
                  <td>{l.action}</td>
                  <td>{l.entityName || '—'}</td>
                  <td>{l.details || '—'}</td>
                  <td>{l.timestamp}</td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}