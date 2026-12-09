import React, { useState, useEffect } from 'react';
import api from '../services/api';
import { useDialog } from '../context/DialogContext';
import { 
  Plus, 
  Trash2, 
  ChevronLeft, 
  ChevronRight, 
  AlertCircle, 
  ClipboardCheck, 
  Calendar, 
  BookOpen, 
  Users,
  Layers
} from 'lucide-react';
import { STANDARD_MAJORS, SEMESTER_OPTIONS, getClassDisplayName, getMajorDisplayName } from '../constants/academic';

const Enrollments = () => {
  const [enrollments, setEnrollments] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [loading, setLoading] = useState(true);
  const { alert, confirm } = useDialog();

  // Available students, courses, and semesters for assignment modal
  const [students, setStudents] = useState([]);
  const [courses, setCourses] = useState([]);
  const [semestersList, setSemestersList] = useState([]);
  const [showModal, setShowModal] = useState(false);
  
  // Modal Form State (Starts completely empty/unselected)
  const [formData, setFormData] = useState({
    studentId: '',
    major: '',
    courseId: '',
    className: '',
    semester: ''
  });
  const [modalError, setModalError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const fetchEnrollments = async () => {
    try {
      setLoading(true);
      const res = await api.get('/enrollments', { params: { pageNumber, pageSize } });
      setEnrollments(res.data.items);
      setTotalCount(res.data.totalCount);
      setTotalPages(res.data.totalPages || 1);
    } catch (err) {
      console.error('Failed to load course enrollments:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchEnrollments();
  }, [pageNumber]);

  const handleOpenModal = async () => {
    try {
      setModalError('');
      const [studentsRes, coursesRes, semestersRes] = await Promise.all([
        api.get('/students', { params: { pageSize: 200 } }),
        api.get('/courses', { params: { pageSize: 200 } }),
        api.get('/semesters').catch(() => ({ data: [] }))
      ]);
      setStudents(studentsRes.data.items || []);
      setCourses(coursesRes.data.items || []);
      setSemestersList(semestersRes.data || []);
      
      // All fields start completely empty/unselected
      setFormData({
        studentId: '',
        major: '',
        courseId: '',
        className: '',
        semester: ''
      });
      setShowModal(true);
    } catch (err) {
      await alert('Unable to load students or courses for enrollment.');
    }
  };

  // When student is selected, optionally prefill or match major
  const handleStudentChange = (e) => {
    const studentId = e.target.value;
    const selectedStudent = students.find((s) => s.personId === parseInt(studentId));
    setFormData((prev) => ({
      ...prev,
      studentId,
      // If student has a major, auto-populate while keeping it editable
      major: selectedStudent?.academicProgram || prev.major
    }));
  };

  // Filter available courses based on selected Major (if a major is selected)
  const availableCourses = formData.major
    ? courses.filter((c) => c.major === formData.major)
    : courses;

  const handleAssign = async (e) => {
    e.preventDefault();
    setModalError('');

    if (!formData.studentId) {
      setModalError('Please select a student.');
      return;
    }
    if (!formData.courseId) {
      setModalError('Please select a course.');
      return;
    }
    if (!formData.className.trim()) {
      setModalError('Please enter a class code or name.');
      return;
    }
    if (!formData.semester.trim()) {
      setModalError('Please select a semester.');
      return;
    }

    try {
      setSubmitting(true);
      await api.post('/enrollments', {
        studentId: parseInt(formData.studentId),
        courseId: parseInt(formData.courseId),
        className: formData.className.trim(),
        semester: formData.semester.trim()
      });
      setShowModal(false);
      fetchEnrollments();
      await alert('Student enrolled in the course successfully!', 'SIMS Notification', 'primary');
    } catch (err) {
      setModalError(err.response?.data?.message || 'An error occurred while enrolling the student.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleRemove = async (id) => {
    const confirmed = await confirm(
      'Are you sure you want to cancel this enrollment? All related grades will also be deleted.',
      'Confirm Action',
      'danger'
    );
    if (!confirmed) return;

    try {
      await api.delete(`/enrollments/${id}`);
      fetchEnrollments();
      await alert('Enrollment canceled successfully!', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while canceling the enrollment.');
    }
  };

  const getSemesterBadge = (sem) => {
    if (sem?.includes('Spring')) {
      return <span className="badge bg-success bg-opacity-10 text-success border border-success border-opacity-25 px-2 py-1">Spring</span>;
    }
    if (sem?.includes('Summer')) {
      return <span className="badge bg-warning bg-opacity-10 text-warning border border-warning border-opacity-25 px-2 py-1">Summer</span>;
    }
    if (sem?.includes('Fall')) {
      return <span className="badge bg-primary bg-opacity-10 text-primary border border-primary border-opacity-25 px-2 py-1">Fall</span>;
    }
    return <span className="badge bg-secondary px-2 py-1">{sem || 'N/A'}</span>;
  };

  return (
    <div className="enrollments-page">
      {/* Top Banner & Action */}
      <div className="sims-card p-4 mb-4 d-flex align-items-center justify-content-between flex-wrap gap-3">
        <div className="d-flex align-items-center gap-3">
          <div className="p-3 rounded-3 bg-primary bg-opacity-10 text-primary">
            <ClipboardCheck size={28} />
          </div>
          <div>
            <h5 className="fw-bold mb-1 text-dark">Course Enrollment Management</h5>
            <p className="text-muted small mb-0">Enroll students in courses and manage enrollment by semester</p>
          </div>
        </div>
        <button 
          onClick={handleOpenModal} 
          className="btn btn-sims-primary d-flex align-items-center gap-2"
        >
          <Plus size={18} /> Enroll Student
        </button>
      </div>

      {/* Enrollments Table with Major Column */}
      <div className="sims-card overflow-hidden">
        <div className="table-responsive">
          <table className="sims-table mb-0">
            <thead>
              <tr>
                <th>Student ID</th>
                <th>Full Name</th>
                <th>Major</th>
                <th>Course Code</th>
                <th>Course Name</th>
                <th>Class Code / Name</th>
                <th>Semester</th>
                <th>Enrollment Date</th>
                <th className="text-end">Actions</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr>
                  <td colSpan="9" className="text-center py-5">
                    <div className="spinner-border text-teal" style={{ color: 'var(--sims-accent)' }} role="status"></div>
                  </td>
                </tr>
              ) : enrollments.length > 0 ? (
                enrollments.map((e) => (
                  <tr key={e.enrollmentId}>
                    <td className="fw-bold font-monospace text-teal" style={{ color: 'var(--sims-accent)' }}>
                      {e.studentNumber}
                    </td>
                    <td className="fw-semibold text-dark">{e.studentName}</td>
                    <td>
                      <span className="badge bg-light text-dark border">
                        {getMajorDisplayName(e.major || 'Software Engineering')}
                      </span>
                    </td>
                    <td>
                      <span className="badge bg-light text-primary border font-monospace">
                        {e.courseCode}
                      </span>
                    </td>
                    <td>{e.courseName}</td>
                    <td>
                      <span className="badge bg-info bg-opacity-10 text-info fw-bold font-monospace">
                        {getClassDisplayName(e.className) || 'Not assigned'}
                      </span>
                    </td>
                    <td>
                      {getSemesterBadge(e.semester)}
                    </td>
                    <td className="text-muted small">{new Date(e.enrollmentDate).toLocaleDateString('en-US')}</td>
                    <td className="text-end">
                      <button 
                        onClick={() => handleRemove(e.enrollmentId)} 
                        className="btn btn-sm btn-outline-danger" 
                        title="Cancel enrollment"
                      >
                        <Trash2 size={16} />
                      </button>
                    </td>
                  </tr>
                ))
              ) : (
                <tr>
                  <td colSpan="9" className="text-center py-5 text-muted">
                    There are no course enrollments.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        <div className="p-3 border-top d-flex align-items-center justify-content-between flex-wrap gap-2">
          <small className="text-muted">
            Showing <strong>{enrollments.length}</strong> of <strong>{totalCount}</strong> enrollments
          </small>
          <div className="d-flex align-items-center gap-2">
            <button className="btn btn-sm btn-outline-secondary" onClick={() => setPageNumber(pageNumber - 1)} disabled={pageNumber <= 1}>
              <ChevronLeft size={16} /> Previous
            </button>
            <span className="small text-muted px-2">Trang {pageNumber} / {totalPages || 1}</span>
            <button className="btn btn-sm btn-outline-secondary" onClick={() => setPageNumber(pageNumber + 1)} disabled={pageNumber >= totalPages}>
              Sau <ChevronRight size={16} />
            </button>
          </div>
        </div>
      </div>

      {/* Modal Enroll */}
      {showModal && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content border-0 shadow-lg rounded-4">
              <div className="modal-header border-bottom px-4 py-3">
                <h5 className="modal-title fw-bold text-dark">Enroll Student in Course</h5>
                <button type="button" className="btn-close" onClick={() => setShowModal(false)}></button>
              </div>
              <form onSubmit={handleAssign}>
                <div className="modal-body p-4">
                  {modalError && (
                    <div className="alert alert-danger d-flex align-items-center gap-2 py-2 px-3 small rounded-3 mb-3">
                      <AlertCircle size={18} className="flex-shrink-0" />
                      <div>{modalError}</div>
                    </div>
                  )}

                  {/* 1. Student Selector: shows only Student ID & Full Name, starts empty */}
                  <div className="mb-3">
                    <label className="form-label small fw-semibold">Student *</label>
                    <select 
                      className="form-select"
                      required
                      value={formData.studentId}
                      onChange={handleStudentChange}
                    >
                      <option value="">-- Select a student --</option>
                      {students.map((s) => (
                        <option key={s.personId} value={s.personId}>
                          {s.studentNumber} - {s.fullName}
                        </option>
                      ))}
                    </select>
                  </div>

                  {/* 2. Separate Major Selector for 5 standard majors, starts empty or auto-fills from student */}
                  <div className="mb-3">
                    <label className="form-label small fw-semibold">Major *</label>
                    <select 
                      className="form-select"
                      required
                      value={formData.major}
                      onChange={(e) => setFormData({ ...formData, major: e.target.value, courseId: '' })}
                    >
                      <option value="">-- Select a major --</option>
                      {STANDARD_MAJORS.map((m) => (
                        <option key={m} value={m}>{getMajorDisplayName(m)}</option>
                      ))}
                    </select>
                    {formData.major && (
                      <small className="text-muted mt-1 d-block">
                        Courses filtered by major: <strong>{getMajorDisplayName(formData.major)}</strong>
                      </small>
                    )}
                  </div>

                  {/* 3. Course Selector: filtered by Major if selected, starts empty */}
                  <div className="mb-3">
                    <label className="form-label small fw-semibold">Course *</label>
                    <select 
                      className="form-select"
                      required
                      value={formData.courseId}
                      onChange={(e) => setFormData({ ...formData, courseId: e.target.value })}
                    >
                      <option value="">-- Select a course --</option>
                      {availableCourses.map((c) => (
                        <option key={c.courseId} value={c.courseId}>
                          [{c.courseCode}] -                           {c.courseName} ({getMajorDisplayName(c.major)})
                        </option>
                      ))}
                    </select>
                  </div>

                  <div className="row g-3">
                    {/* 4. Class Code / Class Name: starts empty */}
                    <div className="col-12 col-sm-6">
                      <label className="form-label small fw-semibold">Class Code / Name *</label>
                      <input 
                        type="text" 
                        className="form-control" 
                        required
                        placeholder="e.g., SE08201, CS101.01"
                        value={formData.className}
                        onChange={(e) => setFormData({ ...formData, className: e.target.value })}
                      />
                    </div>

                    {/* 5. Semester Selector: populated from Semesters / options, starts empty */}
                    <div className="col-12 col-sm-6">
                      <label className="form-label small fw-semibold">Semester *</label>
                      <select 
                        className="form-select"
                        required
                        value={formData.semester}
                        onChange={(e) => setFormData({ ...formData, semester: e.target.value })}
                      >
                        <option value="">-- Select a semester --</option>
                        {semestersList.length > 0 ? (
                          semestersList.map((s) => (
                            <option key={s.semesterId} value={s.semesterName}>
                              {s.semesterName} ({s.academicYear})
                            </option>
                          ))
                        ) : (
                          SEMESTER_OPTIONS.map((name) => (
                            <option key={name} value={name}>{name}</option>
                          ))
                        )}
                      </select>
                    </div>
                  </div>
                </div>
                <div className="modal-footer border-top px-4 py-3">
                  <button type="button" className="btn btn-light" onClick={() => setShowModal(false)}>Cancel</button>
                  <button type="submit" className="btn btn-sims-primary" disabled={submitting}>
                    {submitting ? 'Enrolling...' : 'Confirm Enrollment'}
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

export default Enrollments;
