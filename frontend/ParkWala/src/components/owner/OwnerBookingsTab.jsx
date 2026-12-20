import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

export default function OwnerBookingsTab() {
  const [bookings, setBookings] = useState([]);
  const [scoreById, setScoreById] = useState({});

  useEffect(() => {
    dashboardService
      .getOwnerBookings()
      .then((list) => setBookings(Array.isArray(list) ? list : []))
      .catch((err) => {
        setBookings([]);
        toast.error(getFriendlyError(err, 'Could not load owner bookings.'));
      });
  }, []);

  const handleRate = async (b) => {
    try {
      await dashboardService.rateCustomer({
        bookingId: b.id,
        customerId: b.customerId,
        score: Number(scoreById[b.id] ?? 5),
        comment: 'Rated from Owner Dashboard',
      });
      toast.success('Customer rating submitted.');
    } catch (err) {
      toast.error(getFriendlyError(err, 'Rating failed.'));
    }
  };

  return (
    <div className="pw-panel">
      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>Booking</th>
              <th>Space</th>
              <th>Rider</th>
              <th>Vehicle</th>
              <th>Amount (PKR)</th>
              <th>Status</th>
              <th>Rate Rider</th>
            </tr>
          </thead>
          <tbody>
            {bookings.length === 0 ? (
              <tr><td colSpan={7}>No bookings on your spaces yet.</td></tr>
            ) : (
              bookings.map((b) => (
                <tr key={b.id}>
                  <td>#{b.id}</td>
                  <td>{b.spaceTitle || `Space #${b.parkingSpaceId}`}</td>
                  <td>{b.customerName || `Customer #${b.customerId}`}</td>
                  <td>{b.vehicleLabel || '—'}</td>
                  <td>{b.totalAmount}</td>
                  <td>{b.status}</td>
                  <td className="pw-action-row">
                    <select
                      value={scoreById[b.id] ?? 5}
                      onChange={(e) => setScoreById((prev) => ({ ...prev, [b.id]: e.target.value }))}
                    >
                      {[5, 4, 3, 2, 1].map((n) => (
                        <option key={n} value={n}>{n} ★</option>
                      ))}
                    </select>
                    <button type="button" className="pw-btn pw-btn-outline" onClick={() => handleRate(b)}>
                      Rate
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