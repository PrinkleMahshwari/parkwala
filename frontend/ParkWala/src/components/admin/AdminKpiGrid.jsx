import {
  ResponsiveContainer,
  BarChart,
  Bar,
  XAxis,
  YAxis,
  Tooltip,
  CartesianGrid,
} from 'recharts';

const formatCount = (val) => Number(val ?? 0).toLocaleString('en-PK');

export default function AdminKpiGrid({ kpis }) {
  const grossRevenue = kpis?.grossBookingVolume ?? kpis?.totalRevenue ?? 0;
  const commissionRevenue = kpis?.platformCommissionRevenue ?? 0;
  const totalBookings = kpis?.totalBookings ?? kpis?.avgBookings ?? 0;

  const stats = [
    { label: 'Total Users', value: formatCount(kpis?.totalUsers) },
    { label: 'Active Customers', value: formatCount(kpis?.activeCustomers ?? kpis?.totalCustomers) },
    { label: 'Total Owners', value: formatCount(kpis?.totalOwners) },
    { label: 'Listed Spaces', value: formatCount(kpis?.totalSpaces) },
    { label: 'Avg Bookings', value: kpis?.avgBookings ?? 0 },
    { label: 'Gross Revenue (PKR)', value: formatCount(grossRevenue) },
  ];

  const chartData = [
    { name: 'Users', count: Number(kpis?.totalUsers ?? 0) },
    { name: 'Owners', count: Number(kpis?.totalOwners ?? 0) },
    { name: 'Spaces', count: Number(kpis?.totalSpaces ?? 0) },
    { name: 'Bookings', count: Number(totalBookings) },
  ];

  return (
    <div className="pw-admin-overview">
      <div className="pw-kpi-grid">
        {stats.map((s) => (
          <div key={s.label} className="pw-kpi-card">
            <span>{s.label}</span>
            <strong>{s.value}</strong>
          </div>
        ))}
      </div>

      <div className="pw-panel" style={{ marginTop: 24, height: 300 }}>
        <div className="pw-action-row" style={{ justifyContent: 'space-between', marginBottom: 12 }}>
          <h3 className="pw-section-title">Platform Snapshot</h3>
          <span className="pw-muted-note">
            15% Commission: PKR {formatCount(commissionRevenue)}
          </span>
        </div>
        <ResponsiveContainer width="100%" height="85%">
          <BarChart data={chartData}>
            <CartesianGrid strokeDasharray="3 3" stroke="#CBD5E1" />
            <XAxis dataKey="name" />
            <YAxis allowDecimals={false} />
            <Tooltip />
            <Bar dataKey="count" fill="#1D4ED8" radius={[8, 8, 0, 0]} />
          </BarChart>
        </ResponsiveContainer>
      </div>
    </div>
  );
}