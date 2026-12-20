import { useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

export default function OwnerVerificationsTab() {
  const [form, setForm] = useState({
    requestType: 'OwnerProfile',
    parkingSpaceId: '',
    documentUrl: '',
  });
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    try {
      await dashboardService.submitOwnerVerification({
        requestType: form.requestType,
        parkingSpaceId: form.parkingSpaceId ? Number(form.parkingSpaceId) : null,
        documentUrl: form.documentUrl,
      });
      toast.success('Verification request sent to Admin.');
      setForm({ requestType: 'OwnerProfile', parkingSpaceId: '', documentUrl: '' });
    } catch (err) {
      toast.error(getFriendlyError(err, 'Submission failed.'));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="pw-panel">
      <h3 className="pw-section-title" style={{ marginBottom: 12 }}>Submit KYC or Space Verification</h3>
      <form onSubmit={handleSubmit} className="pw-toolbar">
        <select
          value={form.requestType}
          onChange={(e) => setForm({ ...form, requestType: e.target.value })}
        >
          <option value="OwnerProfile">Owner KYC Profile</option>
          <option value="ParkingSpaceListing">Parking Space Listing</option>
        </select>
        {form.requestType === 'ParkingSpaceListing' && (
          <input
            type="number"
            placeholder="Parking Space ID"
            value={form.parkingSpaceId}
            onChange={(e) => setForm({ ...form, parkingSpaceId: e.target.value })}
          />
        )}
        <input
          required
          placeholder="Document / CNIC Proof HTTPS URL"
          value={form.documentUrl}
          onChange={(e) => setForm({ ...form, documentUrl: e.target.value })}
        />
        <button type="submit" className="pw-btn pw-btn-primary" disabled={submitting}>
          {submitting ? 'Submitting...' : 'Submit Request'}
        </button>
      </form>
    </div>
  );
}