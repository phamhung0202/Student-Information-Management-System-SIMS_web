import React, { useEffect, useState } from 'react';
import api from '../services/api';
import { useDialog } from '../context/DialogContext';
import { Building2, Check, Plus, Pencil, Trash2 } from 'lucide-react';

const emptyRoom = { roomName: '', building: '', capacity: '', isActive: false };
const getRoomValidationErrors = (form, roomNumber) => {
  const errors = {};
  if (!form.building) errors.building = 'Select a building.';
  if (!roomNumber) errors.roomNumber = 'Enter a room number.';
  else if (!/^\d{2}$/.test(roomNumber)) errors.roomNumber = 'Enter exactly two digits.';
  const capacity = Number(form.capacity);
  if (!form.capacity || !Number.isInteger(capacity) || capacity < 1) {
    errors.capacity = 'Enter a whole-number capacity of at least 1.';
  }
  return errors;
};
const toRoomPayload = (form, roomNumber) => ({
  ...form,
  roomName: `${form.building} ${roomNumber}`,
  capacity: Number(form.capacity)
});

export default function Rooms() {
  const { alert, confirm } = useDialog();
  const [rooms, setRooms] = useState([]);
  const [form, setForm] = useState(emptyRoom);
  const [roomNumber, setRoomNumber] = useState('');
  const [editingId, setEditingId] = useState(null);
  const [editForm, setEditForm] = useState(emptyRoom);
  const [editRoomNumber, setEditRoomNumber] = useState('');
  const [loading, setLoading] = useState(true);
  const [addValidationErrors, setAddValidationErrors] = useState({});
  const [editValidationErrors, setEditValidationErrors] = useState({});
  const [savingAdd, setSavingAdd] = useState(false);
  const [savingEdit, setSavingEdit] = useState(false);

  const resetAddForm = () => {
    setForm(emptyRoom);
    setRoomNumber('');
    setAddValidationErrors({});
  };

  const closeEditModal = () => {
    setEditingId(null);
    setEditForm(emptyRoom);
    setEditRoomNumber('');
    setEditValidationErrors({});
  };

  const loadRooms = async () => {
    try {
      setRooms((await api.get('/rooms')).data);
    } catch (error) {
      await alert(error.response?.data?.message || 'Unable to load rooms.', 'Rooms', 'danger');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { loadRooms(); }, []);

  const saveAdd = async (event) => {
    event.preventDefault();
    const errors = getRoomValidationErrors(form, roomNumber);
    setAddValidationErrors(errors);
    if (Object.keys(errors).length) return;

    setSavingAdd(true);
    try {
      await api.post('/rooms', toRoomPayload(form, roomNumber));
      resetAddForm();
      await loadRooms();
    } catch (error) {
      await alert(error.response?.data?.message || 'Unable to save room.', 'Rooms', 'danger');
    } finally {
      setSavingAdd(false);
    }
  };

  const saveEdit = async (event) => {
    event.preventDefault();
    const errors = getRoomValidationErrors(editForm, editRoomNumber);
    setEditValidationErrors(errors);
    if (Object.keys(errors).length || !editingId) return;

    setSavingEdit(true);
    try {
      const response = await api.put(`/rooms/${editingId}`, toRoomPayload(editForm, editRoomNumber));
      setRooms((current) => current.map((room) => room.id === response.data.id ? response.data : room));
      closeEditModal();
    } catch (error) {
      await alert(error.response?.data?.message || 'Unable to save room.', 'Rooms', 'danger');
    } finally {
      setSavingEdit(false);
    }
  };

  const remove = async (room) => {
    if (!await confirm(`Delete ${room.roomName}?`, 'Delete room', 'danger')) return;
    try {
      await api.delete(`/rooms/${room.id}`);
      await loadRooms();
    } catch (error) {
      await alert(error.response?.data?.message || 'Unable to delete room.', 'Rooms', 'danger');
    }
  };

  return (
    <div className="container-fluid p-0">
      <div className="d-flex align-items-center gap-3 mb-4">
        <Building2 size={26} className="text-primary" />
        <div><h4 className="fw-bold mb-0">Classroom Management</h4><small className="text-muted">Manage active teaching rooms</small></div>
      </div>
      <div className="card border-0 shadow-sm mb-4">
        <div className="card-header bg-white fw-bold">Add room</div>
        <form className="card-body row g-3 align-items-end" noValidate onSubmit={saveAdd}>
          <div className="col-md-3">
            <label className="form-label">Building</label>
            <select className={`form-select ${addValidationErrors.building ? 'is-invalid' : ''}`} value={form.building} required onChange={(event) => {
              const building = event.target.value;
              setForm((current) => ({ ...current, building, roomName: roomNumber ? `${building} ${roomNumber}` : '' }));
              setAddValidationErrors((current) => ({ ...current, building: '' }));
            }}>
              <option value="">Select building</option><option value="London">London</option><option value="Manchester">Manchester</option>
            </select>
            {addValidationErrors.building && <div className="invalid-feedback">{addValidationErrors.building}</div>}
          </div>
          <div className="col-md-3">
            <label className="form-label">Room name (XX)</label>
            <input className={`form-control ${addValidationErrors.roomNumber ? 'is-invalid' : ''}`} type="text" inputMode="numeric" required pattern="[0-9]{2}" maxLength={2} placeholder="e.g. 05" value={roomNumber} onChange={(event) => {
              const value = event.target.value;
              setRoomNumber(value);
              setForm((current) => ({ ...current, roomName: current.building && value ? `${current.building} ${value}` : '' }));
              setAddValidationErrors((current) => ({ ...current, roomNumber: '' }));
            }} />
            {addValidationErrors.roomNumber && <div className="invalid-feedback">{addValidationErrors.roomNumber}</div>}
          </div>
          <div className="col-md-2">
            <label className="form-label">Capacity</label>
            <input className={`form-control ${addValidationErrors.capacity ? 'is-invalid' : ''}`} type="number" min="1" step="1" required placeholder="Enter capacity" value={form.capacity} onChange={(event) => {
              setForm((current) => ({ ...current, capacity: event.target.value }));
              setAddValidationErrors((current) => ({ ...current, capacity: '' }));
            }} />
            {addValidationErrors.capacity && <div className="invalid-feedback">{addValidationErrors.capacity}</div>}
          </div>
          <div className="col-md-2 form-check ms-2">
            <input className="form-check-input" id="room-active" type="checkbox" checked={form.isActive} onChange={(event) => setForm({ ...form, isActive: event.target.checked })} />
            <label className="form-check-label" htmlFor="room-active">Active</label>
          </div>
          <div className="col-md-2 d-flex gap-2">
            <button className="btn btn-primary flex-fill" type="submit" disabled={savingAdd}>
              <Plus size={16} className="me-1" />{savingAdd ? 'Adding…' : 'Add room'}
            </button>
          </div>
        </form>
      </div>
      <div className="card border-0 shadow-sm">
        <div className="table-responsive">
          <table className="table align-middle mb-0">
            <thead className="table-light"><tr><th>Room</th><th>Building</th><th>Capacity</th><th>Status</th><th className="text-end">Actions</th></tr></thead>
            <tbody>{loading ? <tr><td colSpan="5" className="text-center p-4">Loading rooms…</td></tr> : rooms.map((room) => (
              <tr key={room.id}><td className="fw-semibold">{room.roomName}</td><td>{room.building}</td><td>{room.capacity}</td><td><span className={`badge ${room.isActive ? 'bg-success' : 'bg-secondary'}`}>{room.isActive ? 'Active' : 'Inactive'}</span></td>
                <td className="text-end">
                  <button type="button" className="btn btn-sm btn-outline-primary me-2" title="Edit room" onClick={() => {
                    setEditingId(room.id);
                    setEditRoomNumber(room.roomName.match(/\d{2}$/)?.[0] || '');
                    setEditForm({ roomName: room.roomName, building: room.building, capacity: String(room.capacity), isActive: room.isActive });
                    setEditValidationErrors({});
                  }}><Pencil size={15} /></button>
                  <button className="btn btn-sm btn-outline-danger" title="Delete room" onClick={() => remove(room)}><Trash2 size={15} /></button>
                </td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      </div>
      {editingId && <div className="modal show d-block" tabIndex="-1" role="dialog" aria-modal="true" aria-labelledby="edit-room-title" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }} onClick={(event) => {
        if (event.target === event.currentTarget && !savingEdit) closeEditModal();
      }}>
        <div className="modal-dialog modal-dialog-centered">
          <div className="modal-content border-0 shadow-lg rounded-4">
            <div className="modal-header border-bottom px-4 py-3">
              <h5 className="modal-title fw-bold text-dark" id="edit-room-title">Edit Room</h5>
              <button type="button" className="btn-close" aria-label="Close" onClick={closeEditModal} disabled={savingEdit} />
            </div>
            <form noValidate onSubmit={saveEdit}>
              <div className="modal-body p-4">
                <div className="mb-3">
                  <label className="form-label" htmlFor="edit-room-building">Building</label>
                  <select id="edit-room-building" className={`form-select ${editValidationErrors.building ? 'is-invalid' : ''}`} value={editForm.building} required onChange={(event) => {
                    const building = event.target.value;
                    setEditForm((current) => ({ ...current, building, roomName: editRoomNumber ? `${building} ${editRoomNumber}` : '' }));
                    setEditValidationErrors((current) => ({ ...current, building: '' }));
                  }}>
                    <option value="">Select building</option><option value="London">London</option><option value="Manchester">Manchester</option>
                  </select>
                  {editValidationErrors.building && <div className="invalid-feedback">{editValidationErrors.building}</div>}
                </div>
                <div className="mb-3">
                  <label className="form-label" htmlFor="edit-room-number">Room name (XX)</label>
                  <input id="edit-room-number" className={`form-control ${editValidationErrors.roomNumber ? 'is-invalid' : ''}`} type="text" inputMode="numeric" required pattern="[0-9]{2}" maxLength={2} placeholder="e.g. 05" value={editRoomNumber} onChange={(event) => {
                    const value = event.target.value;
                    setEditRoomNumber(value);
                    setEditForm((current) => ({ ...current, roomName: current.building && value ? `${current.building} ${value}` : '' }));
                    setEditValidationErrors((current) => ({ ...current, roomNumber: '' }));
                  }} />
                  {editValidationErrors.roomNumber && <div className="invalid-feedback">{editValidationErrors.roomNumber}</div>}
                </div>
                <div className="mb-3">
                  <label className="form-label" htmlFor="edit-room-capacity">Capacity</label>
                  <input id="edit-room-capacity" className={`form-control ${editValidationErrors.capacity ? 'is-invalid' : ''}`} type="number" min="1" step="1" required placeholder="Enter capacity" value={editForm.capacity} onChange={(event) => {
                    setEditForm((current) => ({ ...current, capacity: event.target.value }));
                    setEditValidationErrors((current) => ({ ...current, capacity: '' }));
                  }} />
                  {editValidationErrors.capacity && <div className="invalid-feedback">{editValidationErrors.capacity}</div>}
                </div>
                <div className="form-check">
                  <input className="form-check-input" id="edit-room-active" type="checkbox" checked={editForm.isActive} onChange={(event) => setEditForm((current) => ({ ...current, isActive: event.target.checked }))} />
                  <label className="form-check-label" htmlFor="edit-room-active">Active</label>
                </div>
              </div>
              <div className="modal-footer border-top px-4 py-3">
                <button type="button" className="btn btn-outline-secondary" onClick={closeEditModal} disabled={savingEdit}>Cancel</button>
                <button type="submit" className="btn btn-primary d-inline-flex align-items-center gap-2" disabled={savingEdit}>
                  <Check size={16} />{savingEdit ? 'Saving…' : 'Save Changes'}
                </button>
              </div>
            </form>
          </div>
        </div>
      </div>}
    </div>
  );
}
