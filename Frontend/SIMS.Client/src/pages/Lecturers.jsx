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
  UserCheck, 
  BookMarked, 
  X, 
  Mail, 
  Building2, 
  BadgeCheck 
} from 'lucide-react';
import { STANDARD_MAJORS, getMajorDisplayName } from '../constants/academic';
import { AccountCredentialsModal } from '../components/AccountCredentialsModal';

const Lecturers = () => {
  const [lecturers, setLecturers] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = useState(8);
  const [searchTerm, setSearchTerm] = useState('');
  const [departmentFilter, setDepartmentFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const { alert, confirm } = useDialog();

  // Create / Edit Modal State
  const [showModal, setShowModal] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [currentId, setCurrentId] = useState(null);
  const [formData, setFormData] = useState({
    staffNumber: '',
    fullName: '',
    email: '',
    department: STANDARD_MAJORS[0]
  });
  const [modalError, setModalError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  // Created Account Credentials Feedback Modal
  const [credentialsData, setCredentialsData] = useState(null);
  const [showCredentialsModal, setShowCredentialsModal] = useState(false);

  // Detail Modal State
  const [showDetailModal, setShowDetailModal] = useState(false);
  const [selectedLecturer, setSelectedLecturer] = useState(null);

  // Assign Courses Modal State
  const [showAssignModal, setShowAssignModal] = useState(false);
  const [assignLecturer, setAssignLecturer] = useState(null);
  const [allCourses, setAllCourses] = useState([]);
  const [selectedCourseIds, setSelectedCourseIds] = useState([]);
  const [assignLoading, setAssignLoading] = useState(false);

  // Delete State
  const [deleteId, setDeleteId] = useState(null);
  const [showDeleteModal, setShowDeleteModal] = useState(false);

  const fetchLecturers = async () => {
    try {
      setLoading(true);
      const params = {
        pageNumber,
        pageSize,
        searchTerm: searchTerm.trim() || undefined,
        department: departmentFilter || undefined,
        sortBy: 'FullName'
      };
      const res = await api.get('/lecturers', { params });
      setLecturers(res.data.items);
      setTotalCount(res.data.totalCount);
      setTotalPages(res.data.totalPages || 1);
    } catch (err) {
      console.error('Failed to load lecturers:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchLecturers();
  }, [pageNumber, departmentFilter]);

  const handleSearchSubmit = (e) => {
    e.preventDefault();
    setPageNumber(1);
    fetchLecturers();
  };

  const handleOpenCreateModal = () => {
    setIsEditing(false);
    setCurrentId(null);
    setFormData({
      staffNumber: '',
      fullName: '',
      email: '',
      department: STANDARD_MAJORS[0]
    });
    setModalError('');
    setShowModal(true);
  };

  const handleOpenEditModal = (lec) => {
    setIsEditing(true);
    setCurrentId(lec.personId);
    setFormData({
      staffNumber: lec.staffNumber,
      fullName: lec.fullName,
      email: lec.email,
      department: lec.department
    });
    setModalError('');
    setShowModal(true);
  };

  const handleOpenDetailModal = (lec) => {
    setSelectedLecturer(lec);
    setShowDetailModal(true);
  };

  const handleOpenAssignModal = async (lec) => {
    try {
      setAssignLecturer(lec);
      setAssignLoading(true);
      setShowAssignModal(true);
      
      const coursesRes = await api.get('/courses', { params: { pageSize: 100 } });
      setAllCourses(coursesRes.data.items || []);

      const assigned = (lec.assignedCourses || []).map(c => c.courseId);
      setSelectedCourseIds(assigned);
    } catch (err) {
      await alert('Unable to load the course catalog for assignment.');
      setShowAssignModal(false);
    } finally {
      setAssignLoading(false);
    }
  };

  const handleToggleCourseSelection = (courseId) => {
    setSelectedCourseIds(prev => 
      prev.includes(courseId) 
        ? prev.filter(id => id !== courseId)
        : [...prev, courseId]
    );
  };

  const handleSaveCourseAssignment = async () => {
    try {
      setAssignLoading(true);
      await api.post(`/lecturers/${assignLecturer.personId}/assign-courses`, {
        courseIds: selectedCourseIds
      });
      setShowAssignModal(false);
      await fetchLecturers();
      await alert('Course assignments updated successfully!', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while assigning courses.');
    } finally {
      setAssignLoading(false);
    }
  };

  const handleSaveLecturer = async (e) => {
    e.preventDefault();
    setModalError('');

    try {
      setSubmitting(true);
      if (isEditing) {
        await api.put(`/lecturers/${currentId}`, formData);
        setShowModal(false);
        fetchLecturers();
      } else {
        const payload = {
          fullName: formData.fullName.trim(),
          department: formData.department
        };
        const res = await api.post('/lecturers', payload);
        setShowModal(false);
        fetchLecturers();

        // Show credentials modal with generated info
        if (res.data) {
          setCredentialsData({
            fullName: res.data.fullName,
            role: 'Lecturer',
            code: res.data.staffNumber,
            email: res.data.email,
            temporaryPassword: res.data.generatedPassword || res.data.staffNumber
          });
          setShowCredentialsModal(true);
        }
      }
    } catch (err) {
      setModalError(err.response?.data?.message || 'An error occurred while saving the lecturer record.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleDeleteConfirm = async () => {
    try {
      await api.delete(`/lecturers/${deleteId}`);
      setShowDeleteModal(false);
      fetchLecturers();
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while deleting the lecturer.');
    }
  };

  return (
    <div className="lecturers-page">
      {/* Header & Controls */}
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
                placeholder="Search by lecturer ID, name, or email..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
              />
              <button type="submit" className="btn btn-outline-secondary">Search</button>
            </form>
          </div>

          <div className="col-12 col-md-4">
            <select 
              className="form-select"
              value={departmentFilter}
              onChange={(e) => { setDepartmentFilter(e.target.value); setPageNumber(1); }}
            >
              <option value="">All Teaching Majors</option>
              {STANDARD_MAJORS.map((m) => (
                <option key={m} value={m}>{getMajorDisplayName(m)}</option>
              ))}
            </select>
          </div>

          <div className="col-12 col-md-auto">
            <button onClick={handleOpenCreateModal} className="btn btn-sims-primary d-flex align-items-center gap-2">
              <Plus size={18} /> Add Lecturer
            </button>
          </div>
        </div>
      </div>

      {/* Main Table */}
      <div className="sims-card overflow-hidden">
        <div className="table-responsive">
          <table className="sims-table mb-0">
            <thead>
              <tr>
                <th>Lecturer ID</th>
                <th>Full Name</th>
                <th>Email</th>
                <th>Department / Major</th>
                <th>Assigned Courses</th>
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
              ) : lecturers.length > 0 ? (
                lecturers.map((lec) => (
                  <tr key={lec.personId}>
                    <td className="fw-bold font-monospace text-teal" style={{ color: 'var(--sims-accent)' }}>
                      {lec.staffNumber}
                    </td>
                    <td>
                      <span 
                        className="fw-bold text-dark cursor-pointer text-decoration-underline"
                        style={{ cursor: 'pointer' }}
                        onClick={() => handleOpenDetailModal(lec)}
                        title="View lecturer details"
                      >
                        {lec.fullName}
                      </span>
                    </td>
                    <td className="text-secondary small">{lec.email}</td>
                    <td>
                      <span className="badge bg-light text-dark border">
                        {getMajorDisplayName(lec.department)}
                      </span>
                    </td>
                    <td>
                      <button
                        onClick={() => handleOpenAssignModal(lec)}
                        className="btn btn-sm btn-outline-primary d-inline-flex align-items-center gap-1 rounded-pill px-3"
                      >
                        <BookMarked size={14} />
                        <strong>{lec.assignedCoursesCount}</strong> courses
                      </button>
                    </td>
                    <td className="text-end">
                      <div className="btn-group btn-group-sm">
                        <button 
                          onClick={() => handleOpenDetailModal(lec)} 
                          className="btn btn-outline-info" 
                          title="View Details"
                        >
                          <BadgeCheck size={16} />
                        </button>
                        <button 
                          onClick={() => handleOpenAssignModal(lec)} 
                          className="btn btn-outline-secondary" 
                          title="Assign Courses"
                        >
                          <BookMarked size={16} />
                        </button>
                        <button 
                          onClick={() => handleOpenEditModal(lec)} 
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
                    No lecturers match your search.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination footer */}
        <div className="p-3 border-top d-flex align-items-center justify-content-between flex-wrap gap-2">
          <small className="text-muted">
            Showing <strong>{lecturers.length}</strong> of <strong>{totalCount}</strong> lecturers
          </small>
          <div className="d-flex align-items-center gap-2">
            <button 
              className="btn btn-sm btn-outline-secondary" 
              onClick={() => setPageNumber(pageNumber - 1)} 
              disabled={pageNumber <= 1}
            >
              <ChevronLeft size={16} /> Previous
            </button>
            <span className="small text-muted px-2">Page {pageNumber} / {totalPages || 1}</span>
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

      {/* Modal Create/Edit */}
      {showModal && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content border-0 shadow-lg rounded-4">
              <div className="modal-header border-bottom px-4 py-3">
                <h5 className="modal-title fw-bold text-dark">
                  {isEditing ? 'Edit Lecturer Record' : 'Add Lecturer'}
                </h5>
                <button type="button" className="btn-close" onClick={() => setShowModal(false)}></button>
              </div>
              <form onSubmit={handleSaveLecturer}>
                <div className="modal-body p-4">
                  {modalError && (
                    <div className="alert alert-danger d-flex align-items-center gap-2 py-2 px-3 small rounded-3 mb-3">
                      <AlertCircle size={18} className="flex-shrink-0" />
                      <div>{modalError}</div>
                    </div>
                  )}
                  {/* When creating, Staff Number and Email are auto-generated */}
                  {!isEditing ? (
                    <div className="alert alert-info py-2 px-3 small rounded-3 mb-3">
                      💡 <strong>Lecturer ID</strong> (format <code>LECxxxx</code>), <strong>school email</strong> (<code>@btec.edu.vn</code>), and sign-in account will be <strong>generated automatically</strong> when saved.
                    </div>
                  ) : (
                    <>
                      <div className="mb-3">
                        <label className="form-label small fw-semibold">Lecturer ID *</label>
                        <input 
                          type="text" 
                          className="form-control font-monospace" 
                          required 
                          disabled
                          value={formData.staffNumber}
                          onChange={(e) => setFormData({ ...formData, staffNumber: e.target.value })}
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
                    <label className="form-label small fw-semibold">Lecturer Full Name *</label>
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
                    <label className="form-label small fw-semibold">Teaching Major *</label>
                    <select 
                      className="form-select"
                      required
                      value={formData.department}
                      onChange={(e) => setFormData({ ...formData, department: e.target.value })}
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
                    {submitting ? 'Saving...' : (isEditing ? 'Save Changes' : 'Add Lecturer')}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {/* Modal Detail */}
      {showDetailModal && selectedLecturer && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content border-0 shadow-lg rounded-4">
              <div className="modal-header border-bottom px-4 py-3">
                <h5 className="modal-title fw-bold text-dark d-flex align-items-center gap-2">
                  <UserCheck size={20} className="text-teal" style={{ color: 'var(--sims-accent)' }} />
                  Lecturer Profile
                </h5>
                <button type="button" className="btn-close" onClick={() => setShowDetailModal(false)}></button>
              </div>
              <div className="modal-body p-4">
                <div className="text-center mb-4">
                  <div className="bg-primary text-white rounded-circle d-flex align-items-center justify-content-center mx-auto mb-2" style={{ width: 64, height: 64, fontSize: '1.5rem', fontWeight: 700 }}>
                    {selectedLecturer.fullName?.charAt(0) || 'G'}
                  </div>
                  <h5 className="fw-bold text-dark mb-0">{selectedLecturer.fullName}</h5>
                  <small className="text-muted font-monospace">{selectedLecturer.staffNumber}</small>
                </div>

                <div className="border rounded-3 p-3 bg-light mb-3">
                  <div className="mb-2 d-flex justify-content-between">
                    <span className="text-muted small">Email:</span>
                    <strong className="text-dark small">{selectedLecturer.email}</strong>
                  </div>
                  <div className="d-flex justify-content-between">
                    <span className="text-muted small">Department:</span>
                    <strong className="text-dark small">{getMajorDisplayName(selectedLecturer.department)}</strong>
                  </div>
                </div>

                <h6 className="fw-bold text-dark mb-2 d-flex align-items-center justify-content-between">
                  <span>Assigned Courses:</span>
                  <span className="badge bg-secondary">{selectedLecturer.assignedCourses?.length || 0}</span>
                </h6>
                {selectedLecturer.assignedCourses && selectedLecturer.assignedCourses.length > 0 ? (
                  <ul className="list-group list-group-flush border rounded-3 overflow-hidden">
                    {selectedLecturer.assignedCourses.map((c) => (
                      <li key={c.courseId} className="list-group-item d-flex justify-content-between align-items-center small">
                        <div>
                          <strong className="text-primary font-monospace me-2">{c.courseCode}</strong>
                          <span>{c.courseName}</span>
                        </div>
                        <span className="badge bg-light text-dark border">
                          {c.enrolledStudentsCount || 0} students
                        </span>
                      </li>
                    ))}
                  </ul>
                ) : (
                  <p className="text-muted small fst-italic mb-0">No courses assigned.</p>
                )}
              </div>
              <div className="modal-footer border-top px-4 py-3">
                <button type="button" className="btn btn-secondary px-4" onClick={() => setShowDetailModal(false)}>Close</button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Modal Assign Courses */}
      {showAssignModal && assignLecturer && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered modal-lg">
            <div className="modal-content border-0 shadow-lg rounded-4">
              <div className="modal-header border-bottom px-4 py-3">
                <div>
                  <h5 className="modal-title fw-bold text-dark mb-1">
                    Assign Courses to Lecturer
                  </h5>
                  <p className="text-muted small mb-0">
                    Lecturer: <strong>{assignLecturer.fullName}</strong> ({assignLecturer.staffNumber})
                  </p>
                </div>
                <button type="button" className="btn-close" onClick={() => setShowAssignModal(false)}></button>
              </div>
              <div className="modal-body p-4">
                <p className="text-secondary small mb-3">
                  Select the courses this lecturer will teach and grade:
                </p>

                {assignLoading ? (
                  <div className="text-center py-4">
                    <div className="spinner-border text-teal" style={{ color: 'var(--sims-accent)' }} role="status"></div>
                  </div>
                ) : allCourses.length > 0 ? (
                  <div className="list-group">
                    {allCourses.map((c) => {
                      const isSelected = selectedCourseIds.includes(c.courseId);
                      const isAssignedToOther = c.lecturerId && c.lecturerId !== assignLecturer.personId;
                      return (
                        <label 
                          key={c.courseId} 
                          className={`list-group-item list-group-item-action d-flex align-items-center justify-content-between p-3 rounded-3 mb-2 border ${
                            isSelected ? 'bg-light border-primary' : ''
                          }`}
                          style={{ cursor: 'pointer' }}
                        >
                          <div className="d-flex align-items-center gap-3">
                            <input 
                              type="checkbox" 
                              className="form-check-input mt-0"
                              checked={isSelected}
                              onChange={() => handleToggleCourseSelection(c.courseId)}
                            />
                            <div>
                              <div className="fw-bold text-dark">
                                <span className="font-monospace text-primary me-2">{c.courseCode}</span>
                                {c.courseName}
                              </div>
                              {isAssignedToOther && (
                                <small className="text-warning d-block">
                                  Currently assigned to: {c.lecturerName || `Lecturer #${c.lecturerId}`}
                                </small>
                              )}
                            </div>
                          </div>
                          <span className="badge bg-secondary bg-opacity-10 text-secondary">
                            {c.enrolledStudentsCount || 0} enrolled students
                          </span>
                        </label>
                      );
                    })}
                  </div>
                ) : (
                  <div className="text-center py-4 text-muted">No courses are available.</div>
                )}
              </div>
              <div className="modal-footer border-top px-4 py-3">
                <button type="button" className="btn btn-light" onClick={() => setShowAssignModal(false)}>Cancel</button>
                <button 
                  type="button" 
                  className="btn btn-sims-primary" 
                  onClick={handleSaveCourseAssignment}
                  disabled={assignLoading}
                >
                  {assignLoading ? 'Saving...' : 'Save Assignments'}
                </button>
              </div>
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
              <p className="text-muted small mb-4">Are you sure you want to delete this lecturer from the system?</p>
              <div className="d-flex gap-2">
                <button className="btn btn-light w-50" onClick={() => setShowDeleteModal(false)}>Cancel</button>
                <button className="btn btn-danger w-50" onClick={handleDeleteConfirm}>Delete</button>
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

export default Lecturers;
