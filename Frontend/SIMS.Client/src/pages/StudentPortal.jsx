import React, { useState, useEffect } from 'react';
import api from '../services/api';
import { getClassDisplayName } from '../constants/academic';
import { 
  BookOpen, 
  Award, 
  Filter, 
} from 'lucide-react';

export const StudentCourses = () => {
  const [courses, setCourses] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const fetchCourses = async () => {
      try {
        setLoading(true);
        const res = await api.get('/student/courses');
        setCourses(res.data || []);
      } catch (err) {
        console.error(err);
      } finally {
        setLoading(false);
      }
    };
    fetchCourses();
  }, []);

  return (
    <div className="student-courses">
      <div className="sims-card p-4 mb-4">
        <h5 className="fw-bold mb-1 d-flex align-items-center gap-2">
          <BookOpen size={24} style={{ color: 'var(--sims-accent)' }} />
          Course Overview
        </h5>
        <p className="text-muted small mb-0">Courses assigned to your class for each semester</p>
      </div>

      <div className="row g-4">
        {loading ? (
          <div className="col-12 text-center py-5">
            <div className="spinner-border text-teal" style={{ color: 'var(--sims-accent)' }} role="status"></div>
          </div>
        ) : courses.length > 0 ? (
          courses.map((e) => (
            <div key={e.enrollmentId} className="col-12 col-md-6 col-lg-4">
              <div className="sims-card p-4 h-100 d-flex flex-column justify-content-between">
                <div>
                  <div className="d-flex align-items-center justify-content-between mb-2">
                    <span className="badge bg-primary bg-opacity-10 text-primary font-monospace fw-bold">{e.courseCode}</span>
                    <span className="badge bg-light text-dark border">{e.semester || 'Spring'}</span>
                  </div>
                  <h5 className="fw-bold text-dark mb-2">{e.courseName}</h5>
                  <div className="small text-muted mb-2">
                    Class: <strong className="font-monospace text-primary">{getClassDisplayName(e.className) || 'SE0101'}</strong>
                  </div>
                  <div className="small text-secondary mb-3">
                    <span className="text-muted">Lecturer: </span>
                    <strong className="text-dark">{e.lecturerName ? e.lecturerName : 'Unassigned'}</strong>
                  </div>
                </div>
                <div className="border-top pt-3 mt-3 d-flex align-items-center justify-content-between">
                  <span className={`badge ${e.status === 'Passed' || e.status === 'Đạt' ? 'bg-success' : (e.status === 'Not Passed' || e.status === 'Không đạt' ? 'bg-danger' : 'bg-secondary')} bg-opacity-10 text-${e.status === 'Passed' || e.status === 'Đạt' ? 'success' : (e.status === 'Not Passed' || e.status === 'Không đạt' ? 'danger' : 'secondary')}`}>
                    {e.status === 'Passed' || e.status === 'Đạt' ? 'Passed' : (e.status === 'Not Passed' || e.status === 'Không đạt' ? 'Not Passed' : 'In Progress')}
                  </span>
                  <small className="text-muted">{new Date(e.enrollmentDate).toLocaleDateString('en-US')}</small>
                </div>
              </div>
            </div>
          ))
        ) : (
          <div className="col-12 text-center text-muted py-5">
            No courses have been assigned to your class.
          </div>
        )}
      </div>
    </div>
  );
};

export const StudentRecords = () => {
  const [courses, setCourses] = useState([]);
  const [loading, setLoading] = useState(true);
  const [selectedEnrollmentId, setSelectedEnrollmentId] = useState('');
  const [semesterFilter, setSemesterFilter] = useState('');

  const fetchStudentCoursesWithGrades = async () => {
    try {
      const res = await api.get('/student/courses');
      const list = res.data || [];
      setCourses(list);
    } catch (err) {
      console.error('Failed to load academic results:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchStudentCoursesWithGrades();
  }, []);

  const getAcademicTerm = (course) => course.academicTerm || course.semester || '';
  const academicTerms = [...new Set(courses.map(getAcademicTerm).filter(Boolean))].sort();
  const filteredCourses = semesterFilter
    ? courses.filter((course) => getAcademicTerm(course) === semesterFilter)
    : [];
  const currentCourse = filteredCourses.find(
    (course) => String(course.enrollmentId) === selectedEnrollmentId
  );

  const getStatusBadge = (status, grade) => {
    if (status === 'Passed' || (grade !== null && grade !== undefined && grade >= 5.0)) {
      return (
        <span className="badge bg-success bg-opacity-10 text-success border border-success border-opacity-25 px-2 py-1">
          Passed
        </span>
      );
    }
    if (status === 'Not Passed' || (grade !== null && grade !== undefined && grade < 5.0)) {
      return (
        <span className="badge bg-danger bg-opacity-10 text-danger border border-danger border-opacity-25 px-2 py-1">
          Not Passed
        </span>
      );
    }
    return (
      <span className="badge bg-secondary bg-opacity-10 text-secondary border px-2 py-1">
        Studying
      </span>
    );
  };

  return (
    <div className="student-records-page">
      <div className="sims-card p-4 mb-4 d-flex align-items-center justify-content-between flex-wrap gap-3">
        <div>
          <h5 className="fw-bold mb-1 d-flex align-items-center gap-2">
            <Award size={24} style={{ color: 'var(--sims-accent)' }} />
            Academic Results & Grade Report
          </h5>
          <p className="text-muted small mb-0">Select an academic term and course to view your grade report.</p>
        </div>
      </div>

      {loading ? (
        <div className="sims-card p-5 text-center">
          <div className="spinner-border text-teal mb-3" style={{ color: 'var(--sims-accent)' }} role="status"></div>
          <p className="text-muted small mb-0">Loading course grades...</p>
        </div>
      ) : (
        <>
          <div className="sims-card p-4 mb-4">
            <div className="row g-3 align-items-center">
              <div className="col-12 col-md-4">
                <label className="form-label small fw-semibold text-muted mb-1">
                  <Filter size={14} className="me-1" /> Academic Term
                </label>
                <select
                  className="form-select"
                  value={semesterFilter}
                  onChange={(event) => {
                    setSemesterFilter(event.target.value);
                    setSelectedEnrollmentId('');
                  }}
                >
                  <option value="">Select Academic Term</option>
                  {academicTerms.map((term) => <option key={term} value={term}>{term}</option>)}
                </select>
              </div>

              <div className="col-12 col-md-8">
                <label className="form-label small fw-semibold text-muted mb-1">
                  <BookOpen size={14} className="me-1" /> Course / Class
                </label>
                <select
                  className="form-select"
                  value={selectedEnrollmentId}
                  disabled={!semesterFilter}
                  onChange={(event) => setSelectedEnrollmentId(event.target.value)}
                >
                  <option value="">Select Course / Class</option>
                  {filteredCourses.map((course) => (
                    <option key={course.enrollmentId} value={course.enrollmentId}>
                      [{course.courseCode}] - {course.courseName} (Class: {getClassDisplayName(course.className) || 'SE08201'})
                    </option>
                  ))}
                </select>
                {semesterFilter && filteredCourses.length === 0 && (
                  <div className="form-text">No enrolled courses are available for this Academic Term.</div>
                )}
              </div>
            </div>
          </div>

          {currentCourse ? (
            <div className="sims-card overflow-hidden">
              <div className="p-4 border-bottom bg-light d-flex align-items-center justify-content-between flex-wrap gap-2">
                <div>
                  <h5 className="fw-bold text-dark mb-1">
                    Grade Breakdown: [{currentCourse.courseCode}] {currentCourse.courseName}
                  </h5>
                  <span className="small text-muted me-3">
                    Class: <strong>{getClassDisplayName(currentCourse.className) || 'SE08201'}</strong>
                  </span>
                  <span className="small text-muted">
                    Academic Term: <strong>{getAcademicTerm(currentCourse)}</strong>
                  </span>
                </div>

                <div className="d-flex align-items-center gap-2">
                  <span className="text-muted small">Course Average:</span>
                  <strong className={`fs-5 ${currentCourse.finalGrade >= 5.0 ? 'text-success' : (currentCourse.finalGrade !== null ? 'text-danger' : 'text-muted')}`}>
                    {currentCourse.finalGrade !== null && currentCourse.finalGrade !== undefined 
                      ? parseFloat(currentCourse.finalGrade).toFixed(1) 
                      : 'N/A'}
                  </strong>
                </div>
              </div>

              <div className="table-responsive">
                <table className="sims-table mb-0">
                  <thead>
                    <tr>
                      <th style={{ width: '28%' }}>Grade Category</th>
                      <th style={{ width: '28%' }}>Grade Item</th>
                      <th style={{ width: '18%' }}>Value</th>
                      <th>Comment</th>
                    </tr>
                  </thead>
                  <tbody>
                    {/* Final Category: Single Final row */}
                    <tr>
                      <td className="fw-bold text-dark align-middle" style={{ backgroundColor: '#f8fafc' }}>
                        Final
                      </td>
                      <td className="fw-semibold text-primary">Final</td>
                      <td className="fw-bold">
                        {currentCourse.finalGrade !== null && currentCourse.finalGrade !== undefined
                          ? parseFloat(currentCourse.finalGrade).toFixed(1)
                          : <span className="text-muted small fst-italic">No grade</span>}
                      </td>
                      <td className="text-secondary small">
                        {currentCourse.comment || <span className="text-muted fst-italic">No feedback</span>}
                      </td>
                    </tr>

                    {/* Course total Category: Row Average */}
                    <tr className="border-top-2">
                      <td className="fw-bold text-dark align-middle" rowSpan={2} style={{ backgroundColor: '#f8fafc' }}>
                        Course total
                      </td>
                      <td className="fw-bold text-dark">Average</td>
                      <td className="fw-bold fs-6">
                        {currentCourse.finalGrade !== null && currentCourse.finalGrade !== undefined ? (
                          <span className={currentCourse.finalGrade >= 5.0 ? 'text-success' : 'text-danger'}>
                            {parseFloat(currentCourse.finalGrade).toFixed(1)}
                          </span>
                        ) : (
                          <span className="text-muted small fst-italic">N/A</span>
                        )}
                      </td>
                      <td className="text-muted small">-</td>
                    </tr>
                    {/* Course total Category: Row Status */}
                    <tr>
                      <td className="fw-bold text-dark">Status</td>
                      <td>
                        {getStatusBadge(currentCourse.status, currentCourse.finalGrade)}
                      </td>
                      <td className="text-muted small">-</td>
                    </tr>
                  </tbody>
                </table>
              </div>
            </div>
          ) : (
            <div className="sims-card p-5 text-center text-muted">
              {courses.length
                ? 'Select an Academic Term, then select a course/class to view your grade report.'
                : 'You are not enrolled in any courses.'}
            </div>
          )}
        </>
      )}
    </div>
  );
};
