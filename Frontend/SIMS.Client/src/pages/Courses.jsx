import React, { useState, useEffect } from 'react';
import api from '../services/api';
import { useDialog } from '../context/DialogContext';
import { 
  Search, 
  Plus, 
  Edit, 
  Trash2, 
  AlertCircle, 
  BookOpen, 
  Layers,
  GraduationCap
} from 'lucide-react';
import { STANDARD_MAJORS, getMajorDisplayName } from '../constants/academic';

const Courses = () => {
  const [courses, setCourses] = useState([]);
  const [loading, setLoading] = useState(true);
  const [selectedMajor, setSelectedMajor] = useState(null);
  const [searchTerm, setSearchTerm] = useState('');
  const { alert, confirm } = useDialog();

  // Modal State
  const [showModal, setShowModal] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [currentId, setCurrentId] = useState(null);
  const [formData, setFormData] = useState({ 
    courseCode: '', 
    courseName: '', 
    major: STANDARD_MAJORS[0] 
  });
  const [modalError, setModalError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const fetchCourses = async () => {
    try {
      setLoading(true);
      const res = await api.get('/courses', { params: { pageSize: 200 } });
      setCourses(res.data.items || []);
    } catch (err) {
      console.error('Failed to load courses:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchCourses();
  }, []);

  const handleOpenCreateModal = () => {
    setIsEditing(false);
    setCurrentId(null);
    setFormData({ 
      courseCode: '', 
      courseName: '', 
      major: selectedMajor || STANDARD_MAJORS[0] 
    });
    setModalError('');
    setShowModal(true);
  };

  const handleOpenEditModal = (course) => {
    setIsEditing(true);
    setCurrentId(course.courseId);
    setFormData({ 
      courseCode: course.courseCode, 
      courseName: course.courseName, 
      major: course.major || STANDARD_MAJORS[0] 
    });
    setModalError('');
    setShowModal(true);
  };

  const handleSaveCourse = async (e) => {
    e.preventDefault();
    setModalError('');

    try {
      setSubmitting(true);
      if (isEditing) {
        await api.put(`/courses/${currentId}`, formData);
      } else {
        await api.post('/courses', formData);
      }
      setShowModal(false);
      fetchCourses();
      await alert(
        isEditing ? 'Course updated successfully!' : 'Course created successfully!',
        'SIMS Notification',
        'primary'
      );
    } catch (err) {
      setModalError(err.response?.data?.message || 'An error occurred while saving the course.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleDeleteCourse = async (id, code, name) => {
    const confirmed = await confirm(
      `Are you sure you want to delete course [${code}] - ${name}? Related enrollments and grades will also be affected.`,
      'Confirm Action',
      'danger'
    );

    if (!confirmed) return;

    try {
      await api.delete(`/courses/${id}`);
      fetchCourses();
      await alert('Course deleted successfully!', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while deleting the course.');
    }
  };

  // Toggle major filter selection
  const handleToggleMajor = (major) => {
    if (selectedMajor === major) {
      setSelectedMajor(null);
    } else {
      setSelectedMajor(major);
    }
  };

  // Filter courses by selected major and search term
  const filteredCourses = selectedMajor 
    ? courses.filter((c) => {
        const matchesMajor = c.major === selectedMajor;
        if (!searchTerm.trim()) return matchesMajor;
        const term = searchTerm.toLowerCase();
        const matchesSearch = 
          c.courseCode?.toLowerCase().includes(term) || 
          c.courseName?.toLowerCase().includes(term);
        return matchesMajor && matchesSearch;
      })
    : [];

  return (
    <div className="courses-page">
      {/* 5 Majors Tabs */}
      <div className="sims-card p-3 mb-4">
        <div className="d-flex align-items-center justify-content-between flex-wrap gap-2 mb-3">
          <div className="d-flex align-items-center gap-2">
            <Layers size={20} className="text-teal" style={{ color: 'var(--sims-accent)' }} />
            <span className="fw-bold text-dark">Academic majors (5 standard programs):</span>
          </div>
          <button onClick={handleOpenCreateModal} className="btn btn-sm btn-sims-primary d-flex align-items-center gap-1">
            <Plus size={16} /> Add Course
          </button>
        </div>

        <div className="d-flex flex-wrap gap-2">
          {STANDARD_MAJORS.map((m) => {
            const count = courses.filter((c) => c.major === m).length;
            const isActive = selectedMajor === m;
            return (
              <button
                key={m}
                onClick={() => handleToggleMajor(m)}
                className={`btn btn-sm d-flex align-items-center gap-2 px-3 py-2 rounded-3 transition-all ${
                  isActive 
                    ? 'btn-primary text-white shadow-sm' 
                    : 'btn-light border text-secondary'
                }`}
                style={{
                  backgroundColor: isActive ? 'var(--sims-accent)' : undefined,
                  borderColor: isActive ? 'var(--sims-accent)' : undefined
                }}
              >
                <span className="fw-semibold">{getMajorDisplayName(m)}</span>
                <span className={`badge rounded-pill ${isActive ? 'bg-white text-dark' : 'bg-secondary bg-opacity-25 text-dark'}`}>
                  {count}
                </span>
              </button>
            );
          })}
        </div>
      </div>

      {/* Filter and Search or Unselected Prompt */}
      {selectedMajor ? (
        <>
          <div className="sims-card p-4 mb-4">
            <div className="row g-3 align-items-center justify-content-between">
              <div className="col-12 col-md-6">
                <div className="input-group">
                  <span className="input-group-text bg-light border-end-0">
                    <Search size={18} className="text-muted" />
                  </span>
                  <input 
                    type="text" 
                    className="form-control border-start-0" 
                    placeholder={`Search courses in ${getMajorDisplayName(selectedMajor)}...`}
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                  />
                </div>
              </div>
              <div className="col-12 col-md-auto text-muted small">
                Showing <strong>{filteredCourses.length}</strong> courses in <strong>{getMajorDisplayName(selectedMajor)}</strong>
              </div>
            </div>
          </div>

          {/* Courses Table for Selected Major */}
          <div className="sims-card overflow-hidden">
            <div className="table-responsive">
              <table className="sims-table">
                <thead>
                  <tr>
                    <th>Course Code</th>
                    <th>Course Name</th>
                    <th>Assigned Lecturer</th>
                    <th className="text-end">Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {loading ? (
                    <tr>
                      <td colSpan="4" className="text-center py-5">
                        <div className="spinner-border text-teal" style={{ color: 'var(--sims-accent)' }} role="status"></div>
                      </td>
                    </tr>
                  ) : filteredCourses.length > 0 ? (
                    filteredCourses.map((c) => (
                      <tr key={c.courseId}>
                        <td className="fw-bold text-dark font-monospace">{c.courseCode}</td>
                        <td className="fw-semibold">{c.courseName}</td>
                        <td>
                          {c.lecturerName ? (
                            <span className="badge bg-light text-dark border d-inline-flex align-items-center gap-1">
                              <GraduationCap size={14} className="text-primary" /> {c.lecturerName}
                            </span>
                          ) : (
                            <span className="text-muted small">Unassigned</span>
                          )}
                        </td>
                        <td className="text-end">
                          <div className="d-flex align-items-center justify-content-end gap-2">
                            <button 
                              onClick={() => handleOpenEditModal(c)} 
                              className="btn btn-sm btn-outline-primary" 
                              title="Edit course"
                            >
                              <Edit size={16} />
                            </button>
                            <button 
                              onClick={() => handleDeleteCourse(c.courseId, c.courseCode, c.courseName)} 
                              className="btn btn-sm btn-outline-danger" 
                              title="Delete course"
                            >
                              <Trash2 size={16} />
                            </button>
                          </div>
                        </td>
                      </tr>
                    ))
                  ) : (
                    <tr>
                      <td colSpan="4" className="text-center py-5 text-muted">
                        No courses found in <strong>"{getMajorDisplayName(selectedMajor)}"</strong>. Select "Add Course" to create one for this major.
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </>
      ) : (
        /* Empty Prompt State when no major is selected */
        <div className="sims-card p-5 text-center my-4">
          <div 
            className="d-inline-flex align-items-center justify-content-center p-3.5 rounded-circle mb-3"
            style={{ backgroundColor: 'rgba(13, 148, 136, 0.1)', color: 'var(--sims-accent)' }}
          >
            <BookOpen size={36} />
          </div>
          <h5 className="fw-bold text-dark mb-2">No major selected</h5>
          <p className="text-muted mb-0 mx-auto" style={{ maxWidth: '480px' }}>
            Select a major above to view its courses.
          </p>
        </div>
      )}

      {/* Modal Create/Edit */}
      {showModal && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content border-0 shadow-lg rounded-4">
              <div className="modal-header border-bottom px-4 py-3">
                <h5 className="modal-title fw-bold text-dark">
                  {isEditing ? 'Edit Course' : 'Create Course'}
                </h5>
                <button type="button" className="btn-close" onClick={() => setShowModal(false)}></button>
              </div>
              <form onSubmit={handleSaveCourse}>
                <div className="modal-body p-4">
                  {modalError && (
                    <div className="alert alert-danger d-flex align-items-center gap-2 py-2 px-3 small rounded-3 mb-3">
                      <AlertCircle size={18} className="flex-shrink-0" />
                      <div>{modalError}</div>
                    </div>
                  )}

                  {/* Major Selector */}
                  <div className="mb-3">
                    <label className="form-label small fw-semibold">
                      Major <span className="text-danger">*</span>
                    </label>
                    <select 
                      className="form-select"
                      required
                      value={formData.major}
                      onChange={(e) => setFormData({ ...formData, major: e.target.value })}
                      disabled={!isEditing && Boolean(selectedMajor)}
                      style={!isEditing && Boolean(selectedMajor) ? { cursor: 'not-allowed', backgroundColor: '#f1f5f9' } : {}}
                    >
                      {STANDARD_MAJORS.map((m) => (
                        <option key={m} value={m}>{getMajorDisplayName(m)}</option>
                      ))}
                    </select>
                    {!isEditing && selectedMajor && (
                      <small className="text-muted d-block mt-1">
                        The major is fixed to the currently selected program (<strong>{getMajorDisplayName(selectedMajor)}</strong>).
                      </small>
                    )}
                  </div>

                  <div className="mb-3">
                    <label className="form-label small fw-semibold">
                      Course Code <span className="text-danger">*</span>
                    </label>
                    <input 
                      type="text" 
                      className="form-control font-monospace" 
                      required 
                      placeholder="Enter course code..."
                      value={formData.courseCode}
                      onChange={(e) => setFormData({ ...formData, courseCode: e.target.value })}
                    />
                  </div>

                  <div className="mb-3">
                    <label className="form-label small fw-semibold">
                      Course Name <span className="text-danger">*</span>
                    </label>
                    <input 
                      type="text" 
                      className="form-control" 
                      required 
                      placeholder="Enter course name..."
                      value={formData.courseName}
                      onChange={(e) => setFormData({ ...formData, courseName: e.target.value })}
                    />
                  </div>
                </div>

                <div className="modal-footer border-top px-4 py-3">
                  <button type="button" className="btn btn-light" onClick={() => setShowModal(false)}>Cancel</button>
                  <button type="submit" className="btn btn-sims-primary" disabled={submitting}>
                    {submitting ? 'Saving...' : (isEditing ? 'Save Changes' : 'Create Course')}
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

export default Courses;
