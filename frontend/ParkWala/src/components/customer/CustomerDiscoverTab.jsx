import { useEffect, useRef, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { useDebounce } from '../../hooks/useDebounce.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

export default function CustomerDiscoverTab({ onBooked }) {
  const notified404Ref = useRef(false);
  const [spaces, setSpaces] = useState([]);
  const [vehicles, setVehicles] = useState([]);
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState('');
  const [sortDir, setSortDir] = useState('asc');
  const [vehicleId, setVehicleId] = useState('');
  const [hours, setHours] = useState(2);
  const [loading, setLoading] = useState(true);
  const [unavailable, setUnavailable] = useState(false);

  const debouncedSearch = useDebounce(search, 350);

  const loadSpaces = async (notify = true) => {
    setLoading(true);
    try {
      const list = await dashboardService.discoverSpaces({
        search: debouncedSearch || undefined,
        category: category || undefined,
        sortBy: 'hourlyRate',
        sortDir,
      });
      setSpaces(Array.isArray(list) ? list : []);
      setUnavailable(false);
    } catch (err) {
      setSpaces([]);
      const is404 = err?.response?.status === 404;
      setUnavailable(is404);
      if (notify && (!is404 || !notified404Ref.current)) {
        if (is404) notified404Ref.current = true;
        toast.error(
          is404
            ? 'Parking space discovery is currently unavailable on the server.'
            : getFriendlyError(err, 'Could not load parking spaces.')
        );
      }
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadSpaces(true);
  }, [debouncedSearch, category, sortDir]);

  useEffect(() => {
    dashboardService
      .getCustomerVehicles()
      .then((list) => {
        const arr = Array.isArray(list) ? list : [];
        setVehicles(arr);
        const def = arr.find((v) => v.isDefault) || arr[0];
        if (def) setVehicleId(String(def.id));
      })
      .catch(() => setVehicles([]));
  }, []);

  const handleBook = async (space) => {
    if (!vehicleId) return toast.error('Add a vehicle first in the Vehicles tab.');
    const start = new Date();
    const end = new Date(start.getTime() + Number(hours) * 3600 * 1000);
    try {
      await dashboardService.createBooking({
        parkingSpaceId: space.id,
        vehicleId: Number(vehicleId),
        startTime: start.toISOString(),
        endTime: end.toISOString(),
      });
      toast.success(`Booked ${space.title}!`);
      loadSpaces(false);
      onBooked?.();
    } catch (err) {
      toast.error(getFriendlyError(err, 'Booking failed.'));
    }
  };

  return (
    <div className="pw-panel">
      <div className="pw-toolbar">
        <input
          type="search"
          placeholder="Search area or title (Clifton, Saddar...)"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <select value={category} onChange={(e) => setCategory(e.target.value)}>
          <option value="">All Categories</option>
          <option value="Covered">Covered</option>
          <option value="OpenAir">OpenAir</option>
          <option value="Basement">Basement</option>
        </select>
        <select value={sortDir} onChange={(e) => setSortDir(e.target.value)}>
          <option value="asc">Price: Low to High</option>
          <option value="desc">Price: High to Low</option>
        </select>
        <select value={vehicleId} onChange={(e) => setVehicleId(e.target.value)}>
          <option value="">Select vehicle</option>
          {vehicles.map((v) => (
            <option key={v.id} value={v.id}>
              {v.make} {v.model} ({v.registrationPlate})
            </option>
          ))}
        </select>
        <input
          type="number"
          min={1}
          max={24}
          value={hours}
          onChange={(e) => setHours(e.target.value)}
          style={{ width: 90 }}
          title="Duration in hours"
        />
      </div>

      {loading ? (
        <div className="pw-empty-state">Loading available parking spaces...</div>
      ) : unavailable ? (
        <div className="pw-empty-state">Parking space discovery is currently unavailable on the backend.</div>
      ) : spaces.length === 0 ? (
        <div className="pw-empty-state">No approved parking spaces match your search.</div>
      ) : (
        <div className="pw-mockup-grid">
          {spaces.map((s) => (
            <article key={s.id} className="pw-mockup-card">
              <div className="pw-mockup-frame">
                {s.thumbnailUrl ? (
                  <img src={s.thumbnailUrl} alt={s.title} className="pw-mockup-img" />
                ) : (
                  <div className="pw-mockup-placeholder">{s.category}</div>
                )}
              </div>
              <h3>{s.title}</h3>
              <p>
                {s.area} • PKR {s.hourlyRate}/hr • {s.availableSlots} slots open
              </p>
              <button
                type="button"
                className="pw-btn pw-btn-green"
                disabled={s.availableSlots <= 0}
                onClick={() => handleBook(s)}
              >
                {s.availableSlots <= 0 ? 'Full' : `Book ${hours}h`}
              </button>
            </article>
          ))}
        </div>
      )}
    </div>
  );
}