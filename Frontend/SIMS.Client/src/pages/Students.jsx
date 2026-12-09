import React, { useState, useEffect } from 'react';
import api from '../services/api';
import { useDialog } from '../context/DialogContext';
import { 
  Search, 
  Plus, 
  Edit, 
  Trash2, 
  ChevronLeft, 
  ChevronRight, 
  AlertCircle,
  X,
  Filter
} from 'lucide-react';
import { STANDARD_MAJORS, getMajorDisplayName } from '../constants/academic';
import { AccountCredentialsModal } from '../components/AccountCredentialsModal';

const Students = () => {
  const [students, setStudents] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = useState(8);
  const { alert } = useDialog();
  const [searchTerm, setSearchTerm] = useState('');
  const [academicProgram, setAcademicProgram] = useState('');
  const [loading, setLoading] = useState(true);

  // Modal State
  const [showModal, setShowModal] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [currentId, setCurrentId] = useState(null);
  const [formData, setFormData] = useState({
    fullName: '',
    email: '',
    studentNumber: '',
    academicProgram: STANDARD_MAJORS[0]
  });
  const [modalError, setModalError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  // Created Account Credentials Feedback Modal
  const [credentialsData, setCredentialsData] = useState(null);
  const [showCredentialsModal, setShowCredentialsModal] = useState(false);

  // Delete Confirm State
  const [deleteId, setDeleteId] = useState(null);
  const [showDeleteModal, setShowDeleteModal] = useState(false);

  const fetchStudents = async () => {
    try {
      setLoading(true);
      const params = {
        pageNumber,
        pageSize,
        searchTerm: searchTerm.trim() || undefined,
        academicProgram: academicProgram || undefined,
        sortBy: 'StudentNumber',
        isDescending: false
      };
      const res = await api.get('/students', { params });
      setStudents(res.data.items);
      setTotalCount(res.data.totalCount);
      setTotalPages(res.data.totalPages || 1);
    } catch (err) {
      console.error('Failed to load students:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchStudents();
  }, [pageNumber, academicProgram]);

  const handleSearchSubmit = (e) => {
    e.preventDefault();
    setPageNumber(1);
    fetchStudents();
  };

  const handleOpenCreateModal = () => {
    setIsEditing(false);
    setCurrentId(null);
    setFormData({
      fullName: '',
      email: '',
      studentNumber: '',
      academicProgram: STANDARD_MAJORS[0]
    });
    setModalError('');
    setShowModal(true);
  };

  const handleOpenEditModal = (student) => {
    setIsEditing(true);
    setCurrentId(student.personId);
    setFormData({
      fullName: student.fullName,
      email: student.email,
      studentNumber: student.studentNumber,
      academicProgram: student.academicProgram
    });
    setModalError('');
    setShowModal(true);
  };

  const handleSaveStudent = async (e) => {
    e.preventDefault();
    setModalError('');

    try {
      setSubmitting(true);
      if (isEditing) {
        await api.put(`/students/${currentId}`, formData);
        setShowModal(false);
        fetchStudents();
      } else {
        const payload = {
          fullName: formData.fullName.trim(),
          academicProgram: formData.academicProgram
        };
        const res = await api.post('/students', payload);
        setShowModal(false);
        fetchStudents();

        // Show credentials modal with generated info
        if (res.data) {
          setCredentialsData({
            fullName: res.data.fullName,
            role: 'Student',
            code: res.data.studentNumber,
            email: res.data.email,
            temporaryPassword: res.data.generatedPassword || res.data.studentNumber
          });
          setShowCredentialsModal(true);
        }
      }
    } catch (err) {
      setModalError(err.response?.data?.message || 'An error occurred while saving the student record.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleDeleteConfirm = async () => {
    try {
      await api.delete(`/students/${deleteId}`);
      setShowDeleteModal(false);
      fetchStudents();
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while deleting the student.');
    }
  };

  return (
    <div className="students-page">
      {/* Action Header */}
      <div className="sims-card p-4 mb-4">
        <div className="row g-3 align-items-center justify-content-between">
          <div className="col-12 col-md-5">
            <form onSubmit={handleSearchSubmit} className="input-group">
              <span className="input-group-text bg-light border-end-0">
                <Search size={18} className="text-muted" />
              </span>
              <input 
                type="text" 
                className="form-control border-start-0" 
                placeholder="Search by name, student ID, or email..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
              />
              <button type="submit" className="btn btn-outline-secondary">Search</button>
            </form>
          </div>

          <div className="col-12 col-md-4">
            <div className="d-flex align-items-center gap-2">
              <Filter size={18} className="text-muted flex-shrink-0" />
              <select 
                className="form-select" 
                value={academicProgram} 
                onChange={(e) => { setAcademicProgram(e.target.value); setPageNumber(1); }}
              >
                <option value="">All Majors</option>
                {STANDARD_MAJORS.map((m) => (
                  <option key={m} value={m}>{getMajorDisplayName(m)}</option>
                ))}
              </select>
            </div>
          </div>

          <div className="col-12 col-md-auto">
            <button 
              onClick={handleOpenCreateModal} 
              className="btn btn-sims-primary d-flex align-items-center gap-2 w-100 justify-content-center"
            >
              <Plus size={18} /> Add Student
            </button>
          </div>
        </div>
      </div>

      {/* Students Data Table */}
      <div className="sims-card overflow-hidden">
        <div className="table-responsive">
          <table className="sims-table">
            <thead>
              <tr>
                <th>Student ID</th>
                <th>Full Name</th>
                <th>Email</th>
                <th>Major</th>
                <th>Enrolled Courses</th>
                <th className="text-end">Actions</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr>
                  <td colSpan="6" className="text-center py-5">
                    <div className="spinner-border text-teal" style={{ color: 'var(--sims-accent)' }} role="status"></div>
                  </td>
                </tr>
              ) : students.length > 0 ? (
                students.map((s) => (
                  <tr key={s.personId}>
                    <td className="fw-bold text-dark">{s.studentNumber}</td>
                    <td>
                      <div className="d-flex align-items-center gap-2">
                        <div className="bg-light text-primary fw-bold rounded-circle d-flex align-items-center justify-content-center border" style={{ width: 32, height: 32, fontSize: '0.85rem' }}>
                          {s.fullName.charAt(0)}
                        </div>
                        <span className="fw-semibold text-dark">{s.fullName}</span>
                      </div>
                    </td>
                    <td className="text-muted">{s.email}</td>
                    <td>
                      <span className="badge bg-light text-dark border">
                        {getMajorDisplayName(s.academicProgram)}
                      </span>
                    </td>
                    <td>
                      <span className="badge bg-info bg-opacity-10 text-info border border-info border-opacity-25">
                        {s.enrolledCoursesCount} courses
                      </span>
                    </td>
                    <td className="text-end">
                      <div className="btn-group btn-group-sm">
                        <button 
                          onClick={() => handleOpenEditModal(s)}
                          className="btn btn-outline-primary" 
                          title="Edit"
                        >
                          <Edit size={16} />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              ) : (
                <tr>
                  <td colSpan="6" className="text-center py-5 text-muted">
                    No students match your search filters.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination Footer */}
        <div className="p-3 border-top d-flex align-items-center justify-content-between flex-wrap gap-2">
          <small className="text-muted">
            Showing <strong>{students.length}</strong> of <strong>{totalCount}</strong> students
          </small>
          <div className="d-flex align-items-center gap-2">
            <button 
              className="btn btn-sm btn-outline-secondary"
              onClick={() => setPageNumber(pageNumber - 1)}
              disabled={pageNumber <= 1}
            >
              <ChevronLeft size={16} /> Previous
            </button>
            <span className="small text-muted px-2">
              Page {pageNumber} / {totalPages || 1}
            </span>
            <button 
              className="btn btn-sm btn-outline-secondary"
              onClick={() => setPageNumber(pageNumber + 1)}
              disabled={pageNumber >= totalPages}
            >
              Next <ChevronRight size={16} />
            </button>
          </div>
        </div>
      </div>

      {/* Create / Edit Student Modal */}
      {showModal && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content border-0 shadow-lg rounded-4">
              <div className="modal-header border-bottom px-4 py-3">
                <h5 className="modal-title fw-bold text-dark">
                  {isEditing ? 'Edit Student Record' : 'Create Student Record'}
                </h5>
                <button type="button" className="btn-close" onClick={() => setShowModal(false)}></button>
              </div>
              <form onSubmit={handleSaveStudent}>
                <div className="modal-body p-4">
                  {modalError && (
                    <div className="alert alert-danger d-flex align-items-center gap-2 py-2 px-3 small rounded-3 mb-3">
                      <AlertCircle size={18} className="flex-shrink-0" />
                      <div>{modalError}</div>
                    </div>
                  )}

                  {/* When creating, Code and Email are auto-generated */}
                  {!isEditing ? (
                    <div className="alert alert-info py-2 px-3 small rounded-3 mb-3">
                      💡 <strong>Student ID</strong> (format <code>BSxxxx</code>), <strong>school email</strong> (<code>@btec.edu.vn</code>), and sign-in account will be <strong>generated automatically</strong> when saved.
                    </div>
                  ) : (
                    <>
                      <div className="mb-3">
                        <label className="form-label small fw-semibold">Student ID *</label>
                        <input 
                          type="text" 
                          className="form-control font-monospace" 
                          required 
                          disabled
                          value={formData.studentNumber}
                          onChange={(e) => setFormData({ ...formData, studentNumber: e.target.value })}
                        />
                      </div>

                      <div className="mb-3">
                        <label className="form-label small fw-semibold">School Email *</label>
                        <input 
                          type="email" 
                          className="form-control font-monospace" 
                          required 
                          disabled
                          value={formData.email}
                          onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                        />
                      </div>
                    </>
                  )}

                  <div className="mb-3">
                    <label className="form-label small fw-semibold">Student Full Name *</label>
                    <input 
                      type="text" 
                      className="form-control" 
                      required 
                      placeholder="e.g., Alex Smith"
                      value={formData.fullName}
                      onChange={(e) => setFormData({ ...formData, fullName: e.target.value })}
                    />
                  </div>

                  <div className="mb-3">
                    <label className="form-label small fw-semibold">Academic Program / Major *</label>
                    <select 
                      className="form-select"
                      value={formData.academicProgram}
                      onChange={(e) => setFormData({ ...formData, academicProgram: e.target.value })}
                    >
                      {STANDARD_MAJORS.map((m) => (
                        <option key={m} value={m}>{getMajorDisplayName(m)}</option>
                      ))}
                    </select>
                  </div>
                </div>
                <div className="modal-footer border-top px-4 py-3">
                  <button type="button" className="btn btn-light" onClick={() => setShowModal(false)}>Cancel</button>
                  <button type="submit" className="btn btn-sims-primary" disabled={submitting}>
                    {submitting ? 'Saving...' : (isEditing ? 'Save Changes' : 'Add Student')}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {/* Delete Confirmation Modal */}
      {showDeleteModal && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered modal-sm">
            <div className="modal-content border-0 shadow-lg rounded-4 p-3 text-center">
              <div className="p-3 d-inline-flex bg-danger bg-opacity-10 text-danger rounded-circle mx-auto mb-3">
                <Trash2 size={32} />
              </div>
              <h5 className="fw-bold mb-2">Confirm Deletion</h5>
              <p className="text-muted small mb-4">
                Are you sure you want to delete this student record? This action cannot be undone.
              </p>
              <div className="d-flex gap-2">
                <button className="btn btn-light w-50" onClick={() => setShowDeleteModal(false)}>Cancel</button>
                <button className="btn btn-danger w-50" onClick={handleDeleteConfirm}>Delete Permanently</button>
              </div>
            </div>
          </div>
        </div>
      )}
      {/* Credentials Summary Modal after creation */}
      <AccountCredentialsModal 
        isOpen={showCredentialsModal}
        onClose={() => setShowCredentialsModal(false)}
        data={credentialsData}
      />
    </div>
  );
};

export default Students;
