import React, { useState, useEffect } from 'react';
import api from '../services/api';
import { useDialog } from '../context/DialogContext';
import { 
  Calendar, 
  Plus, 
  Edit, 
  Trash2, 
  AlertCircle, 
  Clock, 
  Layers
} from 'lucide-react';
import { SEMESTER_OPTIONS } from '../constants/academic';

const Semesters = () => {
  const [semesters, setSemesters] = useState([]);
  const [loading, setLoading] = useState(true);
  const { alert, confirm } = useDialog();

  // Create / Edit Modal State
  const [showModal, setShowModal] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [currentId, setCurrentId] = useState(null);
  const [formData, setFormData] = useState({
    semesterName: 'Spring',
    academicYear: new Date().getFullYear().toString(),
    startDate: '',
    endDate: '',
    termStatus: 'Upcoming'
  });
  const [modalError, setModalError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const fetchSemesters = async () => {
    try {
      setLoading(true);
      const res = await api.get('/semesters');
      setSemesters(res.data);
    } catch (err) {
      console.error('Failed to load academic terms:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchSemesters();
  }, []);

  const handleOpenCreateModal = () => {
    setIsEditing(false);
    setCurrentId(null);
    setFormData({
      semesterName: 'Spring',
      academicYear: new Date().getFullYear().toString(),
      startDate: '',
      endDate: '',
      termStatus: 'Upcoming'
    });
    setModalError('');
    setShowModal(true);
  };

  const handleOpenEditModal = (s) => {
    setIsEditing(true);
    setCurrentId(s.semesterId);
    setFormData({
      semesterName: s.semesterName,
      academicYear: s.academicYear,
      startDate: s.startDate ? s.startDate.substring(0, 10) : '',
      endDate: s.endDate ? s.endDate.substring(0, 10) : '',
      termStatus: s.termStatus || 'Upcoming'
    });
    setModalError('');
    setShowModal(true);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setModalError('');

    if (!formData.startDate || !formData.endDate) {
      setModalError('Please select both a start date and an end date.');
      return;
    }

    if (new Date(formData.endDate) < new Date(formData.startDate)) {
      setModalError('The end date must be after the start date.');
      return;
    }

    try {
      setSubmitting(true);
      const payload = {
        semesterName: formData.semesterName.trim(),
        academicYear: formData.academicYear.trim(),
        startDate: new Date(formData.startDate).toISOString(),
        endDate: new Date(formData.endDate).toISOString(),
        termStatus: formData.termStatus
      };

      if (isEditing) {
        await api.put(`/semesters/${currentId}`, payload);
      } else {
        await api.post('/semesters', payload);
      }

      setShowModal(false);
      fetchSemesters();
      await alert(
        isEditing ? 'Academic term updated successfully!' : 'Academic term created successfully!',
        'SIMS Notification',
        'primary'
      );
    } catch (err) {
      setModalError(err.response?.data?.message || 'An error occurred while saving the academic term.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleDelete = async (id, name) => {
    const confirmed = await confirm(
      `Are you sure you want to delete the academic term "${name}"? Related classes and enrollments may be affected.`,
      'Confirm Action',
      'danger'
    );

    if (!confirmed) return;

    try {
      await api.delete(`/semesters/${id}`);
      fetchSemesters();
      await alert('Academic term deleted successfully!', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while deleting the academic term.');
    }
  };

  const getSemesterBadge = (name) => {
    if (name === 'Spring') return <span className="badge bg-success bg-opacity-10 text-success border border-success border-opacity-25 px-2 py-1">Spring</span>;
    if (name === 'Summer') return <span className="badge bg-warning bg-opacity-10 text-warning border border-warning border-opacity-25 px-2 py-1">Summer</span>;
    if (name === 'Fall') return <span className="badge bg-primary bg-opacity-10 text-primary border border-primary border-opacity-25 px-2 py-1">Fall</span>;
    return <span className="badge bg-secondary px-2 py-1">{name}</span>;
  };

  return (
    <div className="semesters-page">
      {/* Top action card */}
      <div className="sims-card p-4 mb-4">
        <div className="d-flex align-items-center justify-content-between flex-wrap gap-3">
          <div className="d-flex align-items-center gap-3">
            <div className="p-3 rounded-3 bg-primary bg-opacity-10 text-primary">
              <Calendar size={28} />
            </div>
            <div>
              <h5 className="fw-bold mb-1 text-dark">Academic Term Management</h5>
              <p className="text-muted small mb-0">Set up Spring, Summer, and Fall terms with start and end dates</p>
            </div>
          </div>
          <button onClick={handleOpenCreateModal} className="btn btn-sims-primary d-flex align-items-center gap-2">
            <Plus size={18} /> Add Academic Term
          </button>
        </div>
      </div>

      {/* Main Table */}
      <div className="sims-card overflow-hidden">
        <div className="table-responsive">
          <table className="sims-table">
            <thead>
              <tr>
                <th>#</th>
                <th>Semester</th>
                <th>Academic Year</th>
                <th>Start Date</th>
                <th>End Date</th>
                <th>Term Status</th>
                <th className="text-end">Actions</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr>
                  <td colSpan="7" className="text-center py-5">
                    <div className="spinner-border text-teal" style={{ color: 'var(--sims-accent)' }} role="status"></div>
                  </td>
                </tr>
              ) : semesters.length > 0 ? (
                semesters.map((s, index) => {
                  const now = new Date();
                  const start = new Date(s.startDate);
                  const end = new Date(s.endDate);
                  let status = s.termStatus || 'Upcoming';
                  if (status !== 'Completed' && now >= start && now <= end) status = 'In Progress';
                  else if (status !== 'Completed' && now > end) status = 'Completed';
                  else if (status !== 'Completed' && now < start) status = 'Upcoming';
                  const timeStatus = status === 'In Progress'
                    ? <span className="badge bg-success bg-opacity-10 text-success border border-success border-opacity-25">In Progress</span>
                    : status === 'Completed'
                    ? <span className="badge bg-secondary bg-opacity-10 text-muted border">Completed</span>
                    : <span className="badge bg-light text-secondary border">Upcoming</span>;

                  return (
                    <tr key={s.semesterId}>
                      <td className="fw-semibold text-muted">{index + 1}</td>
                      <td>
                        <div className="d-flex align-items-center gap-2">
                          {getSemesterBadge(s.semesterName)}
                          <span className="fw-bold text-dark">{s.academicYear}</span>
                        </div>
                      </td>
                      <td className="fw-bold text-dark font-monospace">{s.academicYear}</td>
                      <td>
                        <span className="small text-dark fw-semibold">
                          {new Date(s.startDate).toLocaleDateString('en-US')}
                        </span>
                      </td>
                      <td>
                        <span className="small text-dark fw-semibold">
                          {new Date(s.endDate).toLocaleDateString('en-US')}
                        </span>
                      </td>
                      <td>{timeStatus}</td>
                      <td className="text-end">
                        <div className="d-flex align-items-center justify-content-end gap-2">
                          <button 
                            onClick={() => handleOpenEditModal(s)}
                            className="btn btn-sm btn-outline-primary"
                            title="Edit academic term"
                          >
                            <Edit size={16} />
                          </button>
                          <button 
                            onClick={() => handleDelete(s.semesterId, `${s.semesterName} ${s.academicYear}`)}
                            className="btn btn-sm btn-outline-danger"
                            title="Delete academic term"
                          >
                            <Trash2 size={16} />
                          </button>
                        </div>
                      </td>
                    </tr>
                  );
                })
              ) : (
                <tr>
                  <td colSpan="7" className="text-center py-5 text-muted">
                    No academic terms have been set up. Select "Add Academic Term" to get started.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* Modal Create/Edit */}
      {showModal && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content border-0 shadow-lg rounded-4">
              <div className="modal-header border-bottom px-4 py-3">
                <h5 className="modal-title fw-bold text-dark">
                  {isEditing ? 'Edit Academic Term' : 'Add Academic Term'}
                </h5>
                <button type="button" className="btn-close" onClick={() => setShowModal(false)}></button>
              </div>
              <form onSubmit={handleSave}>
                <div className="modal-body p-4">
                  {modalError && (
                    <div className="alert alert-danger d-flex align-items-center gap-2 py-2 px-3 small rounded-3 mb-3">
                      <AlertCircle size={18} className="flex-shrink-0" />
                      <div>{modalError}</div>
                    </div>
                  )}

                  <div className="row g-3 mb-3">
                    <div className="col-12 col-sm-6">
                      <label className="form-label small fw-semibold">Semester *</label>
                      <select 
                        className="form-select"
                        required
                        value={formData.semesterName}
                        onChange={(e) => setFormData({ ...formData, semesterName: e.target.value })}
                      >
                        {SEMESTER_OPTIONS.map((name) => (
                          <option key={name} value={name}>{name}</option>
                        ))}
                      </select>
                    </div>

                    <div className="col-12 col-sm-6">
                      <label className="form-label small fw-semibold">Academic Year *</label>
                      <input 
                        type="text" 
                        className="form-control font-monospace" 
                        required 
                        placeholder="e.g., 2026 or 2026-2027"
                        value={formData.academicYear}
                        onChange={(e) => setFormData({ ...formData, academicYear: e.target.value })}
                      />
                    </div>
                  </div>

                  <div className="row g-3">
                    <div className="col-12 col-sm-6">
                      <label className="form-label small fw-semibold">Start Date *</label>
                      <input 
                        type="date" 
                        className="form-control" 
                        required 
                        value={formData.startDate}
                        onChange={(e) => setFormData({ ...formData, startDate: e.target.value })}
                      />
                    </div>

                    <div className="col-12 col-sm-6">
                      <label className="form-label small fw-semibold">End Date *</label>
                      <input 
                        type="date" 
                        className="form-control" 
                        required 
                        value={formData.endDate}
                        onChange={(e) => setFormData({ ...formData, endDate: e.target.value })}
                      />
                    </div>
                    <div className="col-12">
                      <label className="form-label small fw-semibold">Term Status *</label>
                      <select className="form-select" value={formData.termStatus} onChange={(e) => setFormData({ ...formData, termStatus: e.target.value })}>
                        <option value="Upcoming">Upcoming</option>
                        <option value="In Progress">In Progress</option>
                        <option value="Completed">Completed</option>
                      </select>
                    </div>
                  </div>
                </div>

                <div className="modal-footer border-top px-4 py-3">
                  <button type="button" className="btn btn-light" onClick={() => setShowModal(false)}>Cancel</button>
                  <button type="submit" className="btn btn-sims-primary" disabled={submitting}>
                    {submitting ? 'Saving...' : (isEditing ? 'Save Changes' : 'Create Term')}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export default Semesters;
