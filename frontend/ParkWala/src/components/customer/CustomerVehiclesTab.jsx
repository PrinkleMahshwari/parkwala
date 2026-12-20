import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { dashboardService } from '../../services/dashboardService.js';
import { getFriendlyError } from '../../utils/errorMessages.js';

const EMPTY = {
  vehicleType: 'Car',
  make: '',
  model: '',
  registrationPlate: '',
  color: '',
  isDefault: true,
};

export default function CustomerVehiclesTab() {
  const [vehicles, setVehicles] = useState([]);
  const [form, setForm] = useState(EMPTY);

  const load = () =>
    dashboardService
      .getCustomerVehicles()
      .then((list) => setVehicles(Array.isArray(list) ? list : []))
      .catch((err) => {
        setVehicles([]);
        toast.error(getFriendlyError(err, 'Could not load vehicles.'));
      });

  useEffect(() => {
    load();
  }, []);

  const handleAdd = async (e) => {
    e.preventDefault();
    try {
      await dashboardService.addCustomerVehicle(form);
      toast.success('Vehicle added.');
      setForm(EMPTY);
      load();
    } catch (err) {
      toast.error(getFriendlyError(err, 'Could not add vehicle.'));
    }
  };

  const handleDelete = async (id) => {
    try {
      await dashboardService.deleteCustomerVehicle(id);
      toast.success('Vehicle removed.');
      load();
    } catch (err) {
      toast.error(getFriendlyError(err, 'Could not remove vehicle.'));
    }
  };

  return (
    <div className="pw-panel">
      <h3 className="pw-section-title" style={{ marginBottom: 12 }}>My Vehicles</h3>
      <form onSubmit={handleAdd} className="pw-toolbar" style={{ marginBottom: 20 }}>
        <select value={form.vehicleType} onChange={(e) => setForm({ ...form, vehicleType: e.target.value })}>
          <option value="Car">Car</option>
          <option value="Motorcycle">Motorcycle</option>
          <option value="SUV">SUV</option>
          <option value="Van">Van</option>
        </select>
        <input
          required
          placeholder="Make (e.g. Honda)"
          value={form.make}
          onChange={(e) => setForm({ ...form, make: e.target.value })}
        />
        <input
          required
          placeholder="Model (e.g. Civic)"
          value={form.model}
          onChange={(e) => setForm({ ...form, model: e.target.value })}
        />
        <input
          required
          placeholder="Plate (e.g. KHI-2026)"
          value={form.registrationPlate}
          onChange={(e) => setForm({ ...form, registrationPlate: e.target.value })}
        />
        <input
          placeholder="Color"
          value={form.color}
          onChange={(e) => setForm({ ...form, color: e.target.value })}
        />
        <button type="submit" className="pw-btn pw-btn-primary">Add Vehicle</button>
      </form>

      <div className="pw-table-wrap">
        <table className="pw-table">
          <thead>
            <tr>
              <th>Type</th>
              <th>Vehicle</th>
              <th>Plate</th>
              <th>Color</th>
              <th>Action</th>
            </tr>
          </thead>
          <tbody>
            {vehicles.length === 0 ? (
              <tr><td colSpan={5}>No vehicles added yet.</td></tr>
            ) : (
              vehicles.map((v) => (
                <tr key={v.id}>
                  <td>{v.vehicleType}</td>
                  <td>{v.make} {v.model}</td>
                  <td>{v.registrationPlate}</td>
                  <td>{v.color || '—'}</td>
                  <td>
                    <button type="button" className="pw-btn pw-btn-outline" onClick={() => handleDelete(v.id)}>
                      Delete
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