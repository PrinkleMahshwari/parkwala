import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { useDebounce } from '../../hooks/useDebounce.js';
import { DUMMY_CUSTOMERS, DUMMY_OWNERS } from '../../data/dummyTestData.js';

const FALLBACK_USERS = [
  ...DUMMY_CUSTOMERS.map((c) => ({ ...c, role: 'Customer', warningCount: c.warnings ?? 0 })),
  ...DUMMY_OWNERS.map((o) => ({ ...o, role: 'Owner', status: o.verification, warningCount: 0 })),
];

export default function AdminUsersTable() {
  const [users, setUsers] = useState([]);
  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [sortDir, setSortDir] = useState('desc');
  const [blockHours, setBlockHours] = useState(24);
  const [loading, setLoading] = useState(false);

  const debouncedSearch = useDebounce(search, 350);

  const loadUsers = async () => {
    setLoading(true);
    try {
      const res = await dashboardService.getAdminUsers({
        search: debouncedSearch || undefined,
        role: roleFilter || undefined,
        sortBy: 'createdAt',
        sortDir,
      });
      const list = Array.isArray(res.data) ? res.data : res.data?.items || [];
      setUsers(list);
    } catch {
      const q = debouncedSearch.toLowerCase();
      setUsers(
        FALLBACK_USERS.filter(
          (u) =>
            (!roleFilter || u.role === roleFilter) &&
            (!q || u.fullName.toLowerCase().includes(q) || u.email.toLowerCase().includes(q))
        )
      );
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadUsers();
  }, [debouncedSearch, roleFilter, sortDir]);

  const handleModerate = async (userId, action) => {
    const payload =
      action === 'TempBlock'
        ? { action, hours: Number(blockHours) || 24, reason: 'Temporary moderation action' }
        : { action, reason: `${action} from Admin Dashboard` };

    try {
      await dashboardService.moderateUser(userId, payload);
      toast.success(`Applied ${action}`);
      loadUsers();
    } catch (err) {
      toast.error(err.response?.data?.message || `Failed to apply ${action}`);
    }
  };

  return (
    <div className="pw-panel">
      <div className="pw-toolbar">
        <input
          type="search"
          placeholder="Search name or email (350ms debounce)..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <select value={roleFilter} onChange={(e) => setRoleFilter(e.target.value)}>
          <option value="">All Roles</option>
          <option value="Customer">Customer</option>
          <option value="Owner">Owner</option>
          <option value="Admin">Admin</option>
        </select>
        <select value={sortDir} onChange={(e) => setSortDir(e.target.value)}>
          <option value="desc">Newest First</option>
          <option value="asc">Oldest First</option>
        </select>
        <label className="pw-inline-field">
          Temp Block (hrs):
          <input
            type="number"
            min={1}
            max={720}
            value={blockHours}
            onChange={(e) => setBlockHours(e.target.value)}
            style={{ width: 76, marginLeft: 6 }}
          />
        </label>
      </div>

      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>Name</th>
              <th>Email</th>
              <th>Role</th>
              <th>Status</th>
              <th>Warnings</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={6}>Loading users...</td></tr>
            ) : users.length === 0 ? (
              <tr><td colSpan={6}>No users match current filters.</td></tr>
            ) : (
              users.map((u) => (
                <tr key={u.id}>
                  <td>{u.fullName}</td>
                  <td>{u.email}</td>
                  <td>{u.role}</td>
                  <td>{u.accountStatus || u.status || 'Active'}</td>
                  <td>{u.warningCount ?? 0}</td>
                  <td className="pw-action-row">
                    <button type="button" className="pw-btn pw-btn-outline" onClick={() => handleModerate(u.id, 'Warn')}>
                      Warn
                    </button>
                    <button type="button" className="pw-btn pw-btn-outline" onClick={() => handleModerate(u.id, 'TempBlock')}>
                      Temp Block
                    </button>
                    <button type="button" className="pw-btn pw-btn-outline" onClick={() => handleModerate(u.id, 'PermBlock')}>
                      Perm Block
                    </button>
                    <button type="button" className="pw-btn pw-btn-primary" onClick={() => handleModerate(u.id, 'Unblock')}>
                      Unblock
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