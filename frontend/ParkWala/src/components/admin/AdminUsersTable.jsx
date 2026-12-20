import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { useDebounce } from '../../hooks/useDebounce.js';

function normalizeUser(raw) {
  const id = raw?.id ?? raw?.Id;
  const role = raw?.role ?? raw?.Role ?? 'Customer';
  const fullName =
    raw?.fullName ??
    raw?.FullName ??
    raw?.customerProfile?.fullName ??
    raw?.CustomerProfile?.FullName ??
    raw?.ownerProfile?.businessName ??
    raw?.OwnerProfile?.BusinessName ??
    '—';
  const email = raw?.email ?? raw?.Email ?? '—';
  const phoneNumber = raw?.phoneNumber ?? raw?.PhoneNumber ?? '';
  const accountStatus =
    raw?.accountStatus ??
    raw?.AccountStatus ??
    raw?.status ??
    raw?.Status ??
    'Active';
  const warningCount = raw?.warningCount ?? raw?.WarningCount ?? 0;
  const ownerVerification =
    raw?.ownerVerification ??
    raw?.OwnerVerification ??
    raw?.ownerProfile?.verificationStatus ??
    raw?.OwnerProfile?.VerificationStatus ??
    null;

  return {
    id,
    fullName,
    email,
    phoneNumber,
    role,
    accountStatus,
    warningCount,
    ownerVerification,
  };
}

export default function AdminUsersTable() {
  const [users, setUsers] = useState([]);
  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [sortDir, setSortDir] = useState('desc');
  const [blockHours, setBlockHours] = useState(24);
  const [loading, setLoading] = useState(false);
  const [busyUserId, setBusyUserId] = useState(null);
  const [errorMsg, setErrorMsg] = useState('');

  const debouncedSearch = useDebounce(search, 350);

  const loadUsers = async () => {
    setLoading(true);
    setErrorMsg('');
    try {
      const res = await dashboardService.getAdminUsers({
        search: debouncedSearch.trim() || undefined,
        role: roleFilter || undefined,
        sortBy: 'createdAt',
        sortDir,
      });
      const payload = res?.data ?? res;
      const list = Array.isArray(payload) ? payload : payload?.items || payload?.users || [];
      setUsers(list.map(normalizeUser));
    } catch (err) {
      const message = err?.response?.data?.message || 'Failed to load users.';
      setErrorMsg(message);
      setUsers([]);
      toast.error(message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadUsers();
  }, [debouncedSearch, roleFilter, sortDir]);

  const handleModerate = async (userId, action) => {
    const hours = Math.max(1, Number(blockHours) || 24);
    const blockDays = Math.max(1, Math.ceil(hours / 24));
    const payload =
      action === 'TempBlock'
        ? { action, hours, blockDays, reason: 'Temporary moderation action' }
        : { action, reason: `${action} from Admin Dashboard` };

    setBusyUserId(userId);
    try {
      await dashboardService.moderateUser(userId, payload);
      toast.success(`Applied ${action}`);
      await loadUsers();
    } catch (err) {
      toast.error(err?.response?.data?.message || `Failed to apply ${action}`);
    } finally {
      setBusyUserId(null);
    }
  };

  const resetFilters = () => {
    setSearch('');
    setRoleFilter('');
    setSortDir('desc');
  };

  return (
    <div className="pw-panel">
      <div className="pw-toolbar">
        <input
          type="search"
          placeholder="Search name, email, or phone (350ms debounce)..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <select value={roleFilter} onChange={(e) => setRoleFilter(e.target.value)}>
          <option value="">Customers &amp; Owners</option>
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
        <button type="button" className="pw-btn pw-btn-outline" onClick={loadUsers} disabled={loading}>
          Refresh
        </button>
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
              <tr>
                <td colSpan={6}>Loading users...</td>
              </tr>
            ) : errorMsg ? (
              <tr>
                <td colSpan={6}>
                  {errorMsg}{' '}
                  <button type="button" className="pw-btn pw-btn-outline" onClick={loadUsers}>
                    Retry
                  </button>
                </td>
              </tr>
            ) : users.length === 0 ? (
              <tr>
                <td colSpan={6}>
                  No users match current filters.{' '}
                  {(search || roleFilter) && (
                    <button type="button" className="pw-btn pw-btn-outline" onClick={resetFilters}>
                      Reset Filters
                    </button>
                  )}
                </td>
              </tr>
            ) : (
              users.map((u) => {
                const isAdmin = String(u.role).toLowerCase() === 'admin';
                const isBusy = busyUserId === u.id;

                return (
                  <tr key={u.id}>
                    <td>
                      <div>{u.fullName}</div>
                      {u.phoneNumber && <small className="pw-muted">{u.phoneNumber}</small>}
                    </td>
                    <td>{u.email}</td>
                    <td>
                      {u.role}
                      {u.ownerVerification && (
                        <div>
                          <small className="pw-muted">KYC: {u.ownerVerification}</small>
                        </div>
                      )}
                    </td>
                    <td>{u.accountStatus}</td>
                    <td>{u.warningCount}</td>
                    <td className="pw-action-row">
                      {isAdmin ? (
                        <span className="pw-muted">Admin Protected</span>
                      ) : (
                        <>
                          <button
                            type="button"
                            className="pw-btn pw-btn-outline"
                            disabled={isBusy}
                            onClick={() => handleModerate(u.id, 'Warn')}
                          >
                            Warn
                          </button>
                          <button
                            type="button"
                            className="pw-btn pw-btn-outline"
                            disabled={isBusy}
                            onClick={() => handleModerate(u.id, 'TempBlock')}
                          >
                            Temp Block
                          </button>
                          <button
                            type="button"
                            className="pw-btn pw-btn-outline"
                            disabled={isBusy}
                            onClick={() => handleModerate(u.id, 'PermBlock')}
                          >
                            Perm Block
                          </button>
                          <button
                            type="button"
                            className="pw-btn pw-btn-primary"
                            disabled={isBusy}
                            onClick={() => handleModerate(u.id, 'Unblock')}
                          >
                            Unblock
                          </button>
                        </>
                      )}
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}