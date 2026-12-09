import React, { useState, useEffect } from 'react';
import api from '../services/api';
import { useDialog } from '../context/DialogContext';
import { 
  Award, 
  BookMarked, 
  Users, 
  Edit3, 
  Save, 
  AlertCircle, 
  CheckCircle2, 
  Filter,
  Eye,
  X
} from 'lucide-react';

export const LecturerGrades = () => {
  const [classCourses, setClassCourses] = useState([]);
  const [selectedClassCourseId, setSelectedClassCourseId] = useState('');
  const [selectedClassCourse, setSelectedClassCourse] = useState(null);
  const [students, setStudents] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadingStudents, setLoadingStudents] = useState(false);
  const { alert } = useDialog();

  // Student Grade & Info Detail Modal State
  const [showDetailModal, setShowDetailModal] = useState(false);
  const [selectedStudent, setSelectedStudent] = useState(null);
  const [studentIndex, setStudentIndex] = useState(1);
  const [gradeValue, setGradeValue] = useState('');
  const [commentValue, setCommentValue] = useState('');
  const [modalError, setModalError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    fetchClassCourses();
  }, []);

  const fetchClassCourses = async () => {
    try {
      setLoading(true);
      const res = await api.get('/lecturer/class-courses');
      const list = res.data || [];
      setClassCourses(list);
      setSelectedClassCourseId('');
      setSelectedClassCourse(null);
      setStudents([]);
    } catch (err) {
      console.error('Failed to load class list:', err);
    } finally {
      setLoading(false);
    }
  };

  const handleClassCourseChange = async (e) => {
    const classCourseId = e.target.value;
    setSelectedClassCourseId(classCourseId);
    const cc = classCourses.find((c) => String(c.classCourseId) === classCourseId);
    setSelectedClassCourse(cc || null);
    setStudents([]);
    setShowDetailModal(false);
    if (cc) {
      await loadStudents(cc);
    } else {
      setLoadingStudents(false);
    }
  };

  const loadStudents = async (cc) => {
    try {
      setLoadingStudents(true);
      const res = await api.get(`/lecturer/classes/${cc.classCode}/courses/${cc.courseId}/students`, {
        params: { semester: cc.semester }
      });
      setStudents(res.data || []);
    } catch (err) {
      console.error('Failed to load students for grading:', err);
    } finally {
      setLoadingStudents(false);
    }
  };

  const handleOpenStudentDetail = (student, index) => {
    setSelectedStudent(student);
    setStudentIndex(index + 1);
    setGradeValue(student.finalGrade !== null && student.finalGrade !== undefined ? student.finalGrade : '');
    setCommentValue(student.comment || '');
    setModalError('');
    setShowDetailModal(true);
  };

  const handleSaveGrade = async (e) => {
    e.preventDefault();
    setModalError('');

    const numericGrade = gradeValue === '' ? null : parseFloat(gradeValue);
    if (numericGrade !== null && (isNaN(numericGrade) || numericGrade < 0 || numericGrade > 10)) {
      setModalError('The grade must be a number between 0.0 and 10.0.');
      return;
    }

    try {
      setSubmitting(true);
      const res = await api.post('/lecturer/submit-grade', {
        enrollmentId: selectedStudent.enrollmentId,
        grade: numericGrade,
        comment: commentValue.trim() || null
      });

      // Update local student row state
      setStudents(prev => prev.map(s => s.enrollmentId === selectedStudent.enrollmentId ? {
        ...s,
        finalGrade: res.data.finalGrade,
        status: res.data.status,
        comment: res.data.comment
      } : s));

      // Also update selectedStudent for live modal view
      setSelectedStudent(prev => ({
        ...prev,
        finalGrade: res.data.finalGrade,
        status: res.data.status,
        comment: res.data.comment
      }));

      setShowDetailModal(false);
      await alert('Grade and course feedback updated successfully!', 'SIMS Notification', 'primary');
    } catch (err) {
      setModalError(err.response?.data?.message || 'An error occurred while saving the grade.');
    } finally {
      setSubmitting(false);
    }
  };

  const getStatusBadge = (status, grade) => {
    if (status === 'Passed' || (grade !== null && grade !== undefined && grade >= 5.0)) {
      return <span className="badge bg-success bg-opacity-10 text-success border border-success border-opacity-25 px-2 py-1">Passed</span>;
    }
    if (status === 'Not Passed' || (grade !== null && grade !== undefined && grade < 5.0)) {
      return <span className="badge bg-danger bg-opacity-10 text-danger border border-danger border-opacity-25 px-2 py-1">Not Passed</span>;
    }
    return <span className="badge bg-secondary bg-opacity-10 text-secondary border px-2 py-1">In Progress</span>;
  };

  return (
    <div className="lecturer-grades-page">
      {/* Header */}
      <div className="sims-card p-4 mb-4">
        <div className="d-flex align-items-center justify-content-between flex-wrap gap-3">
          <div>
            <h5 className="fw-bold mb-1 d-flex align-items-center gap-2">
              <Award size={24} style={{ color: 'var(--sims-accent)' }} />
              Class Grades & Feedback
            </h5>
            <p className="text-muted small mb-0">
              Enter and update final course grades for your assigned classes. Select a student row to view details and enter a grade.
            </p>
          </div>
        </div>
      </div>

      {/* Class & Course Selection Bar */}
      <div className="sims-card p-4 mb-4">
        <div className="row g-3 align-items-center">
          <div className="col-12 col-md-3">
            <label className="form-label small fw-semibold text-muted d-flex align-items-center gap-1 mb-1">
              <Filter size={16} /> Select an assigned class and course:
            </label>
          </div>
          <div className="col-12 col-md-9">
            <select
              className="form-select fw-semibold"
              value={selectedClassCourseId}
              onChange={handleClassCourseChange}
              disabled={loading || classCourses.length === 0}
            >
              <option value="">{loading ? 'Loading assigned classes…' : classCourses.length ? '-- Select an assigned class and course --' : 'No assigned classes available'}</option>
              {classCourses.map((c) => (
                <option key={c.classCourseId} value={c.classCourseId}>
                  [Class {c.classCode}] {c.courseName} ({c.courseCode}) - Semester: {c.semester} ({c.studentCount} students)
                </option>
              ))}
            </select>
          </div>
        </div>
      </div>

      {selectedClassCourse ? (
      <div className="sims-card overflow-hidden">
        <div className="p-4 border-bottom d-flex align-items-center justify-content-between flex-wrap gap-2">
          <div>
            <h5 className="fw-bold mb-0 text-dark">
              Gradebook: {selectedClassCourse ? `Class ${selectedClassCourse.classCode} - ${selectedClassCourse.courseName} (${selectedClassCourse.courseCode})` : '...'}
            </h5>
            <small className="text-muted">
              Semester: <b>{selectedClassCourse?.semester}</b> | Grading: Single final grade (0-10 scale)
            </small>
          </div>
          <span className="badge bg-light text-dark border px-3 py-2 rounded-pill">
            Total Students: <strong>{students.length}</strong>
          </span>
        </div>

        <div className="table-responsive">
          <table className="sims-table mb-0">
            <thead>
              <tr>
                <th style={{ width: 60 }}>#</th>
                <th>Student ID</th>
                <th>Full Name</th>
                <th>Email</th>
                <th>Final Grade (0-10)</th>
                <th>Feedback</th>
                <th>Status</th>
                <th className="text-end">Actions</th>
              </tr>
            </thead>
            <tbody>
              {loadingStudents ? (
                <tr>
                  <td colSpan="8" className="text-center py-5">
                    <div className="spinner-border text-teal" style={{ color: 'var(--sims-accent)' }} role="status"></div>
                  </td>
                </tr>
              ) : students.length > 0 ? (
                students.map((s, index) => (
                  <tr 
                    key={s.enrollmentId} 
                    onClick={() => handleOpenStudentDetail(s, index)}
                    style={{ cursor: 'pointer' }}
                    className="hover-row"
                  >
                    <td className="text-muted fw-bold">{index + 1}</td>
                    <td className="fw-bold font-monospace text-teal" style={{ color: 'var(--sims-accent)' }}>
                      {s.studentNumber}
                    </td>
                    <td className="fw-semibold text-dark">{s.studentName}</td>
                    <td className="text-muted small">{s.studentEmail}</td>
                    <td>
                      {s.finalGrade !== null && s.finalGrade !== undefined ? (
                        <span className={`fw-bold fs-6 ${s.finalGrade >= 5.0 ? 'text-success' : 'text-danger'}`}>
                          {parseFloat(s.finalGrade).toFixed(1)}
                        </span>
                      ) : (
                        <span className="text-muted small fst-italic">Not graded</span>
                      )}
                    </td>
                    <td>
                      <span className="small text-secondary text-truncate d-inline-block" style={{ maxWidth: 220 }}>
                        {s.comment || <span className="text-muted fst-italic">No feedback</span>}
                      </span>
                    </td>
                    <td>
                      {getStatusBadge(s.status, s.finalGrade)}
                    </td>
                    <td className="text-end" onClick={(e) => e.stopPropagation()}>
                      <button
                        onClick={() => handleOpenStudentDetail(s, index)}
                        className="btn btn-sm btn-outline-primary d-inline-flex align-items-center gap-1"
                      >
                        <Eye size={14} /> Details & Grade
                      </button>
                    </td>
                  </tr>
                ))
              ) : (
                <tr>
                  <td colSpan="8" className="text-center py-5 text-muted">
                    No students are enrolled in this class.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>
      ) : (
        <div className="sims-card p-5 text-center">
          <Award size={32} className="text-muted mb-3" />
          <p className="text-muted mb-0">Select an assigned class and course above to view or enter grades.</p>
        </div>
      )}

      {/* Student Grade & Info Detail Modal/Drawer */}
      {showDetailModal && selectedStudent && selectedClassCourse && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered modal-lg">
            <div className="modal-content border-0 shadow-lg rounded-4">
              <div className="modal-header border-bottom px-4 py-3 bg-light">
                <div>
                  <h5 className="modal-title fw-bold text-dark mb-0">
                    Student Details & Course Grading
                  </h5>
                  <small className="text-muted">
                    Class <b>{selectedClassCourse.classCode}</b> | Course: <b>{selectedClassCourse.courseName} ({selectedClassCourse.courseCode})</b>
                  </small>
                </div>
                <button type="button" className="btn-close" onClick={() => setShowDetailModal(false)}></button>
              </div>

              <form onSubmit={handleSaveGrade}>
                <div className="modal-body p-4">
                  {modalError && (
                    <div className="alert alert-danger d-flex align-items-center gap-2 py-2 px-3 small rounded-3 mb-3">
                      <AlertCircle size={18} className="flex-shrink-0" />
                      <div>{modalError}</div>
                    </div>
                  )}

                  {/* Read-only Student & Course Info Grid */}
                  <div className="row g-3 mb-4 p-3 bg-light rounded-3 border">
                    <div className="col-md-4 col-sm-6">
                      <span className="text-muted small d-block">Class No.:</span>
                      <strong className="fs-6">{studentIndex}</strong>
                    </div>
                    <div className="col-md-4 col-sm-6">
                      <span className="text-muted small d-block">Full Name:</span>
                      <strong className="fs-6 text-primary">{selectedStudent.studentName}</strong>
                    </div>
                    <div className="col-md-4 col-sm-6">
                      <span className="text-muted small d-block">Student ID:</span>
                      <strong className="fs-6 font-monospace">{selectedStudent.studentNumber}</strong>
                    </div>
                    <div className="col-md-4 col-sm-6">
                      <span className="text-muted small d-block">Course Name:</span>
                      <strong className="fs-6">{selectedClassCourse.courseName}</strong>
                    </div>
                    <div className="col-md-4 col-sm-6">
                      <span className="text-muted small d-block">Course Code:</span>
                      <strong className="fs-6 font-monospace">{selectedClassCourse.courseCode}</strong>
                    </div>
                    <div className="col-md-4 col-sm-6">
                      <span className="text-muted small d-block">Semester:</span>
                      <span className="badge bg-primary fs-6">{selectedClassCourse.semester}</span>
                    </div>
                    <div className="col-md-4 col-sm-6">
                      <span className="text-muted small d-block">Class:</span>
                      <strong className="fs-6 font-monospace">{selectedClassCourse.classCode}</strong>
                    </div>
                    <div className="col-md-8 col-sm-6">
                      <span className="text-muted small d-block">Current Status:</span>
                      <div>{getStatusBadge(selectedStudent.status, selectedStudent.finalGrade)}</div>
                    </div>
                  </div>

                  {/* Editable Grading Section */}
                  <div className="row g-3">
                    <div className="col-md-6">
                      <label className="form-label fw-bold">
                        Grade (0-10 scale) <span className="text-danger">*</span>
                      </label>
                      <input 
                        type="number"
                        step="0.1"
                        min="0"
                        max="10"
                        className="form-control form-control-lg fw-bold"
                        placeholder="0.0 - 10.0"
                        value={gradeValue}
                        onChange={(e) => setGradeValue(e.target.value)}
                        autoFocus
                      />
                      <small className="text-muted d-block mt-1">
                        * A grade of 5.0 or above is <b>Passed</b>; below 5.0 is <b>Not Passed</b>.
                      </small>
                    </div>

                    <div className="col-md-6">
                      <label className="form-label fw-bold">
                        Expected Status:
                      </label>
                      <div className="p-2 border rounded bg-white">
                        {gradeValue !== '' && !isNaN(parseFloat(gradeValue)) ? (
                          parseFloat(gradeValue) >= 5.0 ? (
                            <span className="text-success fw-bold d-flex align-items-center gap-1">
                              <CheckCircle2 size={16} /> Passed
                            </span>
                          ) : (
                            <span className="text-danger fw-bold d-flex align-items-center gap-1">
                              <AlertCircle size={16} /> Not Passed
                            </span>
                          )
                        ) : (
                          <span className="text-muted fst-italic">In Progress</span>
                        )}
                      </div>
                    </div>

                    <div className="col-12">
                      <label className="form-label fw-bold">
                        Lecturer Feedback (Optional)
                      </label>
                      <textarea 
                        className="form-control"
                        rows={3}
                        placeholder="Enter detailed feedback on attendance, participation, or assessments..."
                        value={commentValue}
                        onChange={(e) => setCommentValue(e.target.value)}
                      ></textarea>
                    </div>
                  </div>
                </div>

                <div className="modal-footer border-top px-4 py-3 d-flex justify-content-between">
                  <button type="button" className="btn btn-light" onClick={() => setShowDetailModal(false)}>
                    Close
                  </button>
                  <button 
                    type="submit" 
                    className="btn btn-primary d-inline-flex align-items-center gap-2 px-4"
                    disabled={submitting}
                  >
                    <Save size={16} />
                    {submitting ? 'Saving...' : 'Save Grade & Feedback'}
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
