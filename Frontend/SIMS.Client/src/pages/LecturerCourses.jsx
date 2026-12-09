import React, { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import api from '../services/api';
import { BookMarked, ChevronRight, Users } from 'lucide-react';

export const LecturerCourses = () => {
  const navigate = useNavigate();
  const [classCourses, setClassCourses] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    api.get('/lecturer/class-courses')
      .then((response) => setClassCourses(response.data || []))
      .catch((requestError) => setError(requestError.response?.data?.message || 'Unable to load assigned classes.'))
      .finally(() => setLoading(false));
  }, []);

  const classes = [...classCourses.reduce((items, item) => {
    const key = item.classId;
    const existing = items.get(key) || { ...item, courses: [] };
    existing.courses.push(item);
    items.set(key, existing);
    return items;
  }, new Map()).values()];

  return (
    <div className="container-fluid p-0">
      <div className="mb-4"><h4 className="fw-bold mb-1">Assigned Classes &amp; Courses</h4><p className="text-muted mb-0">Select a class to open its timetable and attendance.</p></div>
      {error && <div className="alert alert-danger">{error}</div>}
      {loading ? <div className="text-center p-5">Loading assigned classes…</div> : classes.length ? (
        <div className="row g-3">
          {classes.map((cls) => <div className="col-xl-4 col-md-6" key={cls.classId}>
            <button type="button" className="card h-100 w-100 border-0 shadow-sm text-start hover-card" onClick={() => navigate('/lecturer/timetable')}>
              <div className="card-body">
                <div className="d-flex justify-content-between align-items-start">
                  <div><h5 className="fw-bold text-primary mb-1">{cls.classCode}</h5><span className="badge bg-info-subtle text-info-emphasis">{cls.termName || cls.semester || 'Academic Term'}</span></div>
                  <ChevronRight size={20} className="text-muted" />
                </div>
                <div className="d-flex align-items-center gap-2 text-muted small mt-3"><Users size={15} />{cls.enrolledStudentsCount} students</div>
                <hr />
                {cls.courses.map((course) => <div key={course.classCourseId} className="d-flex gap-2 align-items-start mb-2">
                  <BookMarked size={16} className="text-success mt-1 flex-shrink-0" />
                  <div><div className="fw-semibold">{course.courseName}</div><small className="text-muted">{course.courseCode}</small></div>
                </div>)}
              </div>
            </button>
          </div>)}
        </div>
      ) : <div className="card border-0 shadow-sm"><div className="card-body text-center text-muted p-5">No classes have been assigned to you.</div></div>}
    </div>
  );
};
