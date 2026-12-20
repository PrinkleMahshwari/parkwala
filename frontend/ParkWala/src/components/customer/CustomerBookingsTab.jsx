import { useEffect, useRef, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

export default function CustomerBookingsTab() {
  const notifiedRef = useRef(false);
  const [bookings, setBookings] = useState([]);
  const [scoreById, setScoreById] = useState({});
  const [errorMsg, setErrorMsg] = useState('');

  const load = (notify = true) =>
    dashboardService
      .getCustomerBookings()
      .then((list) => {
        setBookings(Array.isArray(list) ? list : []);
        setErrorMsg('');
      })
      .catch((err) => {
        setBookings([]);
        const status = err?.response?.status;
        const msg =
          status === 403
            ? "You don't have permission to view bookings with this account yet."
            : getFriendlyError(err, 'Could not load bookings.');
        setErrorMsg(msg);
        if (notify && !notifiedRef.current) {
          notifiedRef.current = true;
          toast.error(msg);
        }
      });

  useEffect(() => {
    load(true);
  }, []);

  const handlePay = async (b) => {
    try {
      await dashboardService.payBooking(b.id, { methodType: 'JazzCash' });
      toast.success('Payment completed!');
      load(false);
    } catch (err) {
      toast.error(getFriendlyError(err, 'Payment failed.'));
    }
  };

  const handleCancel = async (b) => {
    try {
      await dashboardService.cancelBooking(b.id, { reason: 'Cancelled by customer' });
      toast.success('Booking cancelled.');
      load(false);
    } catch (err) {
      toast.error(getFriendlyError(err, 'Cancel failed.'));
    }
  };

  const handleRateSpace = async (b) => {
    const score = Number(scoreById[b.id] ?? 5);
    try {
      await dashboardService.rateSpace({
        bookingId: b.id,
        parkingSpaceId: b.parkingSpaceId,
        score,
        comment: 'Rated space from Customer Dashboard',
      });
      toast.success('Space rated!');
    } catch (err) {
      toast.error(getFriendlyError(err, 'Space rating failed.'));
    }
  };

  const handleRateOwner = async (b) => {
    const score = Number(scoreById[b.id] ?? 5);
    try {
      await dashboardService.rateOwner({
        bookingId: b.id,
        ownerId: b.ownerId,
        score,
        comment: 'Rated owner from Customer Dashboard',
      });
      toast.success('Owner rated!');
    } catch (err) {
      toast.error(getFriendlyError(err, 'Owner rating failed.'));
    }
  };

  return (
    <div className="pw-panel">
      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>ID</th>
              <th>Space</th>
              <th>Amount (PKR)</th>
              <th>QR Ref</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {bookings.length === 0 ? (
              <tr>
                <td colSpan={6}>{errorMsg || 'No bookings yet.'}</td>
              </tr>
            ) : (
              bookings.map((b) => (
                <tr key={b.id}>
                  <td>#{b.id}</td>
                  <td>{b.parkingSpaceTitle || b.spaceTitle || `Space #${b.parkingSpaceId}`}</td>
                  <td>{b.totalAmount}</td>
                  <td>{b.qrCodeReference || b.passCode || `PW-BK-${b.id}`}</td>
                  <td>{b.status}</td>
                  <td className="pw-action-row">
                    {(b.status === 'Pending' || b.status === 'Confirmed') && (
                      <>
                        <button type="button" className="pw-btn pw-btn-green" onClick={() => handlePay(b)}>
                          Pay
                        </button>
                        <button type="button" className="pw-btn pw-btn-outline" onClick={() => handleCancel(b)}>
                          Cancel
                        </button>
                      </>
                    )}
                    {b.status === 'Completed' && (
                      <>
                        <select
                          value={scoreById[b.id] ?? 5}
                          onChange={(e) => setScoreById((prev) => ({ ...prev, [b.id]: e.target.value }))}
                        >
                          {[5, 4, 3, 2, 1].map((n) => (
                            <option key={n} value={n}>{n} ★</option>
                          ))}
                        </select>
                        <button type="button" className="pw-btn pw-btn-outline" onClick={() => handleRateSpace(b)}>
                          Rate Space
                        </button>
                        <button type="button" className="pw-btn pw-btn-outline" onClick={() => handleRateOwner(b)}>
                          Rate Owner
                        </button>
                      </>
                    )}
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