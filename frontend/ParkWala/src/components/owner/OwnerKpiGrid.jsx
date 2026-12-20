const formatPkr = (val) =>
  Number(val ?? 0).toLocaleString('en-PK', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });

export default function OwnerKpiGrid({ summary }) {
  const stats = [
    { label: 'Listed Spaces', value: Number(summary?.listedSpaces ?? summary?.totalSpaces ?? 0).toLocaleString('en-PK') },
    { label: 'Active Bookings', value: Number(summary?.activeBookings ?? 0).toLocaleString('en-PK') },
    { label: 'Wallet Balance (PKR)', value: formatPkr(summary?.walletBalance) },
    { label: 'Total Earnings (PKR)', value: formatPkr(summary?.totalEarnings) },
    {
      label: 'Average Rating',
      value: summary?.averageRating ? `${Number(summary.averageRating).toFixed(1)}/5` : '—',
    },
  ];

  return (
    <div className="pw-kpi-grid">
      {stats.map((s) => (
        <div key={s.label} className="pw-kpi-card">
          <span>{s.label}</span>
          <strong>{s.value}</strong>
        </div>
      ))}
    </div>
  );
}