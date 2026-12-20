import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';

const MAX_BYTES = 2 * 1024 * 1024;
const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

const EMPTY_FORM = {
  title: '',
  description: '',
  category: 'Covered',
  address: '',
  area: 'Clifton',
  hourlyRate: 150,
  totalSlots: 5,
  thumbnailUrl: '',
  imageUrls: [],
};

export default function OwnerSpacesTab() {
  const [spaces, setSpaces] = useState([]);
  const [form, setForm] = useState(EMPTY_FORM);
  const [previews, setPreviews] = useState([]);
  const [uploading, setUploading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [loading, setLoading] = useState(true);

  const load = async () => {
    setLoading(true);
    try {
      const data = await dashboardService.getOwnerSpaces();
      setSpaces(Array.isArray(data) ? data : []);
    } catch {
      setSpaces([]);
      toast.error('Failed to load parking spaces.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    load();
  }, []);

  const handleFiles = async (e) => {
    const files = Array.from(e.target.files || []);
    if (!files.length) return;

    const valid = files.filter((f) => ALLOWED_TYPES.includes(f.type) && f.size <= MAX_BYTES);
    if (valid.length !== files.length) {
      toast.error('Only JPG, PNG, or WEBP under 2 MB are allowed.');
    }
    if (!valid.length) return;

    setPreviews((prev) => [...prev, ...valid.map((f) => URL.createObjectURL(f))]);
    setUploading(true);
    try {
      const uploadedUrls = [];
      for (const file of valid) {
        const fd = new FormData();
        fd.append('file', file);
        const res = await dashboardService.uploadSpaceImage(fd);
        const url = res?.url || res?.imageUrl;
        if (url) uploadedUrls.push(url);
      }
      setForm((prev) => {
        const merged = [...prev.imageUrls, ...uploadedUrls];
        return { ...prev, imageUrls: merged, thumbnailUrl: prev.thumbnailUrl || merged[0] || '' };
      });
      toast.success('Space photos uploaded.');
    } catch {
      toast.error('Photo upload failed; you can paste an image URL instead.');
    } finally {
      setUploading(false);
    }
  };

  const handleCreate = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      await dashboardService.createOwnerSpace({
        ...form,
        hourlyRate: Number(form.hourlyRate),
        totalSlots: Number(form.totalSlots),
        thumbnailUrl: form.thumbnailUrl || form.imageUrls[0] || null,
      });
      toast.success('Space listed! Pending admin verification.');
      setForm(EMPTY_FORM);
      setPreviews([]);
      load();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Could not add parking space.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="pw-panel">
      <h3 className="pw-section-title" style={{ marginBottom: 14 }}>Add New Parking Space</h3>
      <form onSubmit={handleCreate} className="pw-toolbar" style={{ marginBottom: 20 }}>
        <input
          required
          placeholder="Listing title (e.g., Clifton Block 4 Covered Bay)"
          value={form.title}
          onChange={(e) => setForm({ ...form, title: e.target.value })}
        />
        <select value={form.area} onChange={(e) => setForm({ ...form, area: e.target.value })}>
          <option value="Clifton">Clifton</option>
          <option value="Saddar">Saddar</option>
          <option value="Gulshan-e-Iqbal">Gulshan-e-Iqbal</option>
          <option value="DHA">DHA</option>
          <option value="PECHS">PECHS</option>
        </select>
        <select value={form.category} onChange={(e) => setForm({ ...form, category: e.target.value })}>
          <option value="Covered">Covered</option>
          <option value="OpenAir">OpenAir</option>
          <option value="Basement">Basement</option>
          <option value="ResidentialDriveway">ResidentialDriveway</option>
          <option value="CommercialLot">CommercialLot</option>
        </select>
        <input
          required
          placeholder="Street address"
          value={form.address}
          onChange={(e) => setForm({ ...form, address: e.target.value })}
        />
        <input
          type="number"
          min={50}
          required
          placeholder="Hourly PKR"
          value={form.hourlyRate}
          onChange={(e) => setForm({ ...form, hourlyRate: e.target.value })}
          style={{ width: 120 }}
        />
        <input
          type="number"
          min={1}
          max={500}
          required
          placeholder="Slots"
          value={form.totalSlots}
          onChange={(e) => setForm({ ...form, totalSlots: e.target.value })}
          style={{ width: 90 }}
        />
        <input
          placeholder="Short description / amenities"
          value={form.description}
          onChange={(e) => setForm({ ...form, description: e.target.value })}
        />
        <input type="file" accept="image/jpeg,image/png,image/webp" multiple onChange={handleFiles} />
        <input
          placeholder="Or paste thumbnail URL"
          value={form.thumbnailUrl}
          onChange={(e) => setForm({ ...form, thumbnailUrl: e.target.value })}
        />
        <button type="submit" className="pw-btn pw-btn-green" disabled={saving || uploading}>
          {uploading ? 'Uploading...' : saving ? 'Saving...' : 'Add Space'}
        </button>
      </form>

      {previews.length > 0 && (
        <div className="pw-toolbar" style={{ marginBottom: 20 }}>
          {previews.map((src, idx) => (
            <img key={src} src={src} alt={`Space preview ${idx + 1}`} className="pw-thumb-preview" />
          ))}
        </div>
      )}

      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>Photo</th>
              <th>Title</th>
              <th>Area</th>
              <th>Category</th>
              <th>Rate (PKR/hr)</th>
              <th>Slots</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={7}>Loading spaces...</td></tr>
            ) : spaces.length === 0 ? (
              <tr><td colSpan={7}>No parking spaces listed yet.</td></tr>
            ) : (
              spaces.map((s) => (
                <tr key={s.id}>
                  <td>
                    {s.thumbnailUrl ? (
                      <img src={s.thumbnailUrl} alt={s.title} className="pw-table-thumb" />
                    ) : '—'}
                  </td>
                  <td>{s.title}</td>
                  <td>{s.area}</td>
                  <td>{s.category}</td>
                  <td>{s.hourlyRate}</td>
                  <td>{s.availableSlots ?? s.totalSlots}</td>
                  <td>{s.verificationStatus || 'Pending'}</td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}