import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import api from '../services/api';
import { useAuth } from '../context/AuthContext';
import { useDialog } from '../context/DialogContext';
import { BarChart3, ClipboardCheck } from 'lucide-react';
import { TIMETABLE_SLOTS } from '../constants/timetable';

const formatDate = (value) => new Date(value).toLocaleDateString('en-GB');
const startOfDay = (value) => {
  const date = new Date(value);
  date.setHours(0, 0, 0, 0);
  return date;
};
const mapAttendanceRecord = (record) => ({ ...record, absentReason: record.absenceReason || '' });
const getNearestSession = (sessions) => {
  const today = startOfDay(new Date()).getTime();
  return [...sessions].sort((a, b) => {
    const dateA = startOfDay(a.sessionDate).getTime();
    const dateB = startOfDay(b.sessionDate).getTime();
    return Math.abs(dateA - today) - Math.abs(dateB - today) || dateA - dateB || a.slot - b.slot;
  })[0] || null;
};

export default function Attendance() {
  const { user } = useAuth();
  const { alert } = useDialog();
  const [searchParams, setSearchParams] = useSearchParams();
  const sessionId = searchParams.get('sessionId');
  const adminView = user?.role === 'Admin';
  const [records, setRecords] = useState([]);
  const [terms, setTerms] = useState([]);
  const [classCourses, setClassCourses] = useState([]);
  const [adminClasses, setAdminClasses] = useState([]);
  const [adminClassCourses, setAdminClassCourses] = useState([]);
  const [selectedAdminClassId, setSelectedAdminClassId] = useState('');
  const [selectedAdminCourseId, setSelectedAdminCourseId] = useState('');
  const [selectedTerm, setSelectedTerm] = useState('');
  const [selectedClass, setSelectedClass] = useState('');
  const [todayLabel, setTodayLabel] = useState('');
  const [todaySessions, setTodaySessions] = useState([]);
  const [adminSessions, setAdminSessions] = useState([]);
  const [sessionDateFilter, setSessionDateFilter] = useState('');
  const [todayChecked, setTodayChecked] = useState(false);
  const [routeSession, setRouteSession] = useState(null);
  const [nearestSession, setNearestSession] = useState(null);
  const [activeSession, setActiveSession] = useState('');
  const [summary, setSummary] = useState([]);
  const [loadingSession, setLoadingSession] = useState(Boolean(sessionId));
  const [loadingRoster, setLoadingRoster] = useState(false);
  const [loadingAdminCourses, setLoadingAdminCourses] = useState(false);
  const [loadingAdminSessions, setLoadingAdminSessions] = useState(false);
  const [loadingSummary, setLoadingSummary] = useState(false);
  const [saving, setSaving] = useState(false);
  const [showSummary, setShowSummary] = useState(false);
  const classSelectionRequest = useRef(0);
  const preserveFiltersOnSessionClear = useRef(false);
  const sessionRequest = useRef(0);

  const loadSummary = useCallback(async (semesterId, classId, classCourseId) => {
    setLoadingSummary(true);
    try {
      const params = { semesterId, classId };
      if (classCourseId) params.classCourseId = classCourseId;
      const response = await api.get('/schedules/attendance-summary', { params });
      setSummary(response.data || []);
    } catch (error) {
      setSummary([]);
      await alert(error.response?.data?.message || 'Unable to load attendance summary.', 'Attendance', 'danger');
    } finally {
      setLoadingSummary(false);
    }
  }, [alert]);

  useEffect(() => {
    const requests = [api.get('/semesters')];
    if (user?.role === 'Lecturer') requests.push(api.get('/lecturer/class-courses'));
    if (user?.role === 'Admin') requests.push(api.get('/classes'));
    Promise.all(requests)
      .then(([termResponse, optionResponse]) => {
        setTerms(termResponse.data);
        if (user?.role === 'Lecturer') setClassCourses(optionResponse?.data || []);
        if (user?.role === 'Admin') setAdminClasses(optionResponse?.data || []);
      })
      .catch((error) => alert(error.response?.data?.message || 'Unable to load attendance filters.', 'Attendance', 'danger'))
  }, [alert, user?.role]);

  useEffect(() => {
    if (!adminView || !selectedAdminClassId) {
      setAdminClassCourses([]);
      setLoadingAdminCourses(false);
      return undefined;
    }

    let isCurrent = true;
    setLoadingAdminCourses(true);
    api.get(`/classes/${selectedAdminClassId}/courses`)
      .then((response) => {
        if (!isCurrent) return;
        const courses = response.data || [];
        setAdminClassCourses(courses.filter((course) =>
          selectedTerm === 'all' || String(course.semesterId) === selectedTerm
        ));
      })
      .catch((error) => {
        if (isCurrent) {
          setAdminClassCourses([]);
          alert(error.response?.data?.message || 'Unable to load class courses for attendance monitoring.', 'Attendance', 'danger');
        }
      })
      .finally(() => {
        if (isCurrent) setLoadingAdminCourses(false);
      });
    return () => { isCurrent = false; };
  }, [adminView, alert, selectedAdminClassId, selectedTerm]);

  useEffect(() => {
    const requestId = ++sessionRequest.current;
    if (!sessionId) {
      if (preserveFiltersOnSessionClear.current) {
        preserveFiltersOnSessionClear.current = false;
        return;
      }

      classSelectionRequest.current += 1;
      setSelectedTerm('');
      setSelectedClass('');
      setSelectedAdminClassId('');
      setSelectedAdminCourseId('');
      setAdminClassCourses([]);
      setAdminSessions([]);
      setSessionDateFilter('');
      setTodayLabel('');
      setTodaySessions([]);
      setTodayChecked(false);
      setRouteSession(null);
      setNearestSession(null);
      setActiveSession('');
      setRecords([]);
      setSummary([]);
      setLoadingSession(false);
      setLoadingRoster(false);
      setLoadingSummary(false);
      setShowSummary(false);
      return;
    }

    let isCurrent = true;
    setLoadingSession(true);
    setSelectedTerm('');
    setSelectedClass('');
    setTodaySessions([]);
    setTodayChecked(false);
    setRouteSession(null);
    setNearestSession(null);
    setActiveSession('');
    setRecords([]);
    setSummary([]);
    setShowSummary(false);
    api.get(`/schedules/${sessionId}`)
      .then((response) => {
        if (!isCurrent || requestId !== sessionRequest.current) return;
        const session = response.data;
        setRouteSession(session);
        setTodayLabel(formatDate(new Date()));
        setSelectedTerm(String(session.semesterId));
        setSelectedClass(String(session.classCourseId));
        setActiveSession(String(session.id));
      })
      .catch((error) => {
        if (isCurrent) alert(error.response?.data?.message || 'Unable to load the selected attendance session.', 'Attendance', 'danger');
      })
      .finally(() => {
        if (isCurrent) setLoadingSession(false);
      });
    return () => { isCurrent = false; };
  }, [alert, sessionId]);

  useEffect(() => {
    if (!activeSession) {
      setRecords([]);
      return;
    }
    let isCurrent = true;
    setRecords([]);
    setLoadingRoster(true);
    api.get(`/schedules/${activeSession}/attendance`)
      .then((response) => {
        if (isCurrent) setRecords(response.data.map(mapAttendanceRecord));
      })
      .catch((error) => {
        if (isCurrent) alert(error.response?.data?.message || 'Unable to load attendance roster.', 'Attendance', 'danger');
      })
      .finally(() => {
        if (isCurrent) setLoadingRoster(false);
      });
    return () => { isCurrent = false; };
  }, [activeSession, alert]);

  const clearSessionParameter = () => {
    if (!sessionId) return;
    preserveFiltersOnSessionClear.current = true;
    sessionRequest.current += 1;
    setLoadingSession(false);
    const params = new URLSearchParams(searchParams);
    params.delete('sessionId');
    setSearchParams(params, { replace: true });
  };

  const selectTerm = (termId) => {
    clearSessionParameter();
    classSelectionRequest.current += 1;
    setSelectedTerm(termId);
    setSelectedClass('');
    setSelectedAdminClassId('');
    setSelectedAdminCourseId('');
    setTodayLabel('');
    setTodaySessions([]);
    setAdminSessions([]);
    setSessionDateFilter('');
    setAdminClassCourses([]);
    setTodayChecked(false);
    setRouteSession(null);
    setNearestSession(null);
    setActiveSession('');
    setRecords([]);
    setLoadingRoster(false);
    setLoadingAdminSessions(false);
    setSummary([]);
    setShowSummary(false);
  };

  const selectClass = async (classCourseId) => {
    clearSessionParameter();
    const requestId = ++classSelectionRequest.current;
    setSelectedClass(classCourseId);
    setTodayLabel(classCourseId ? formatDate(new Date()) : '');
    setRouteSession(null);
    setNearestSession(null);
    setTodaySessions([]);
    setTodayChecked(false);
    setActiveSession('');
    setRecords([]);
    setLoadingRoster(false);
    setLoadingAdminSessions(false);
    setSummary([]);
    setShowSummary(false);
    const item = classCourses.find((course) => String(course.classCourseId) === classCourseId);
    if (!item) return;
    if (!item.semesterId) {
      setSelectedClass('');
      await alert('Assign an Academic Term to this class before viewing sessions.', 'Attendance', 'warning');
      return;
    }

    let sessionRosterPending = false;
    try {
      setLoadingRoster(true);
      const todayResponse = await api.get('/schedules/today', {
        params: { semesterId: item.semesterId, classId: item.classId, classCourseId: item.classCourseId }
      });
      if (requestId !== classSelectionRequest.current) return;

      const sessions = todayResponse.data || [];
      setTodaySessions(sessions);
      setTodayChecked(true);
      if (sessions.length) {
        sessionRosterPending = true;
        setActiveSession(String(sessions[0].id));
        return;
      }

      let rosterLoaded = false;
      try {
        const sessionResponse = await api.get('/schedules/term', {
          params: { semesterId: item.semesterId, classId: item.classId }
        });
        if (requestId !== classSelectionRequest.current) return;
        const courseSessions = (sessionResponse.data || []).filter(
          (session) => String(session.classCourseId) === String(item.classCourseId)
        );
        const nearest = getNearestSession(courseSessions);
        setNearestSession(nearest);
        if (nearest) {
          const attendanceResponse = await api.get(`/schedules/${nearest.id}/attendance`);
          if (requestId !== classSelectionRequest.current) return;
          setRecords(attendanceResponse.data.map(mapAttendanceRecord));
          rosterLoaded = true;
        }
      } catch (error) {
        if (requestId === classSelectionRequest.current) {
          await alert(error.response?.data?.message || 'Unable to load the nearest scheduled session.', 'Attendance', 'danger');
        }
      }

      if (!rosterLoaded && requestId === classSelectionRequest.current) {
        const rosterResponse = await api.get(`/lecturer/classes/${item.classCode}/courses/${item.courseId}/students`, {
          params: { semester: item.semester }
        });
        if (requestId !== classSelectionRequest.current) return;
        setRecords((rosterResponse.data || []).map((student) => ({
          studentId: student.studentId,
          studentNumber: student.studentNumber,
          fullName: student.studentName || student.fullName,
          email: student.studentEmail || student.email,
          attended: null,
          absentReason: ''
        })));
      }
    } catch (error) {
      if (requestId === classSelectionRequest.current) {
        await alert(error.response?.data?.message || 'Unable to load today’s attendance roster.', 'Attendance', 'danger');
      }
    } finally {
      if (requestId === classSelectionRequest.current && !sessionRosterPending) setLoadingRoster(false);
    }
  };

  const selectAdminClass = (classId) => {
    clearSessionParameter();
    classSelectionRequest.current += 1;
    setSelectedAdminClassId(classId);
    setSelectedAdminCourseId('');
    setAdminClassCourses([]);
    setAdminSessions([]);
    setSessionDateFilter('');
    setActiveSession('');
    setRecords([]);
    setLoadingRoster(false);
    setLoadingAdminSessions(false);
    setLoadingAdminCourses(Boolean(classId));
    setTodaySessions([]);
    setTodayChecked(false);
    setRouteSession(null);
    setNearestSession(null);
    setSummary([]);
    setShowSummary(false);
  };

  const selectAdminCourse = async (classCourseId) => {
    clearSessionParameter();
    const requestId = ++classSelectionRequest.current;
    setSelectedAdminCourseId(classCourseId);
    setAdminSessions([]);
    setSessionDateFilter('');
    setActiveSession('');
    setRecords([]);
    setLoadingRoster(false);
    setLoadingAdminSessions(false);
    setSummary([]);
    setShowSummary(false);
    const item = adminClassCourses.find((course) => String(course.classCourseId) === classCourseId);
    if (!item) return;
    if (!item.semesterId) {
      setSelectedAdminCourseId('');
      await alert('Assign an Academic Term to this class before viewing attendance.', 'Attendance', 'warning');
      return;
    }

    setLoadingAdminSessions(true);
    try {
      const response = await api.get('/schedules/term', {
        params: { semesterId: item.semesterId, classId: item.classId }
      });
      if (requestId !== classSelectionRequest.current) return;
      const sessions = (response.data || [])
        .filter((session) => String(session.classCourseId) === String(item.classCourseId))
        .sort((a, b) => new Date(a.sessionDate) - new Date(b.sessionDate) || a.slot - b.slot);
      setAdminSessions(sessions);
    } catch (error) {
      if (requestId === classSelectionRequest.current) {
        await alert(error.response?.data?.message || 'Unable to load scheduled sessions for this class/course.', 'Attendance', 'danger');
      }
    } finally {
      if (requestId === classSelectionRequest.current) setLoadingAdminSessions(false);
    }
  };

  const save = async () => {
    if (!activeSession || !selectedSession?.canRecordAttendance || readOnly) return;
    setSaving(true);
    try {
      await api.put(`/schedules/${activeSession}/attendance`, {
        records: records.map((record) => ({
          studentId: record.studentId,
          attended: record.attended,
          absenceReason: record.attended === false ? record.absentReason : null
        }))
      });
      if (selectedSession && showSummary) await loadSummary(selectedSession.semesterId, selectedSession.classId);
      await alert('Attendance saved successfully.', 'Attendance', 'primary');
    } catch (error) {
      await alert(error.response?.data?.message || 'Unable to save attendance.', 'Attendance', 'danger');
    } finally {
      setSaving(false);
    }
  };

  const selectedSession = adminSessions.find((session) => String(session.id) === String(activeSession))
    || todaySessions.find((session) => String(session.id) === String(activeSession))
    || (String(routeSession?.id) === String(activeSession) ? routeSession : null);
  const sessionInfo = selectedSession || nearestSession;
  const readOnly = adminView || !selectedSession?.canRecordAttendance;
  const filteredCourses = adminView
    ? adminClassCourses
    : classCourses.filter((course) => !selectedTerm || course.semesterId === Number(selectedTerm));
  const selectedCourse = adminView
    ? adminClassCourses.find((course) => String(course.classCourseId) === String(selectedAdminCourseId))
    : filteredCourses.find((course) => String(course.classCourseId) === String(selectedClass));
  const summaryScope = routeSession || selectedCourse;
  const adminTermClasses = adminClasses.filter((item) =>
    selectedTerm === 'all' || (selectedTerm && String(item.semesterId) === selectedTerm)
  );
  const filteredAdminSessions = sessionDateFilter
    ? adminSessions.filter((session) => String(session.sessionDate).slice(0, 10) === sessionDateFilter)
    : adminSessions;

  const toggleSummary = () => {
    if (showSummary) {
      setShowSummary(false);
      return;
    }

    setShowSummary(true);
    if (summaryScope) {
      loadSummary(
        summaryScope.semesterId,
        summaryScope.classId,
        adminView ? selectedAdminCourseId : undefined
      );
    }
  };

  return (
    <div className="container-fluid p-0">
      <div className="d-flex align-items-center justify-content-between gap-3 mb-4 flex-wrap">
        <div className="d-flex align-items-center gap-3"><ClipboardCheck size={26} className="text-primary" /><div><h4 className="fw-bold mb-0">Attendance</h4><small className="text-muted">{adminView ? 'Read-only attendance monitoring' : 'Real-time attendance for today’s scheduled classes'}</small></div></div>
        {summaryScope && <button type="button" className="btn btn-primary d-inline-flex align-items-center gap-2" onClick={toggleSummary} aria-expanded={showSummary}>
          <BarChart3 size={18} /> {showSummary ? adminView ? 'Back to Session Attendance Logs' : 'Back to Session Attendance' : 'Attendance Summary & Eligibility'}
        </button>}
      </div>
      <div className="card border-0 shadow-sm mb-4"><div className="card-body row g-3">
        <div className={adminView ? 'col-md-4' : 'col-md-6'}><label className="form-label">Academic Term</label><select className="form-select" value={selectedTerm} onChange={(event) => selectTerm(event.target.value)}>
          {adminView
            ? <><option value="">Select term</option><option value="all">All terms</option></>
            : <option value="">All terms</option>}
          {terms.map((term) => <option key={term.semesterId} value={term.semesterId}>{term.semesterName} {term.academicYear}</option>)}
        </select></div>
        {adminView ? <>
          <div className="col-md-4"><label className="form-label">Class</label><select className="form-select" value={selectedAdminClassId} disabled={!selectedTerm} onChange={(event) => selectAdminClass(event.target.value)}>
            <option value="">Select class</option>
            {adminTermClasses.map((item) => <option key={item.classId} value={item.classId}>{item.classCode}</option>)}
          </select></div>
          <div className="col-md-4"><label className="form-label">Course</label><select className="form-select" value={selectedAdminCourseId} disabled={!selectedAdminClassId || loadingAdminCourses} onChange={(event) => selectAdminCourse(event.target.value)}>
            <option value="">{loadingAdminCourses ? 'Loading courses…' : 'Select course'}</option>
            {adminClassCourses.map((course) => <option key={course.classCourseId} value={course.classCourseId}>{course.courseCode} - {course.courseName}</option>)}
          </select></div>
        </> : <div className="col-md-6"><label className="form-label">Class / Course</label><select className="form-select" value={selectedClass} onChange={(event) => selectClass(event.target.value)}>
          <option value="">Select class</option>
          {filteredCourses.map((course) => <option key={course.classCourseId} value={course.classCourseId}>{course.classCode} · {course.courseCode}</option>)}
        </select></div>}
      </div></div>

      {adminView && selectedCourse && !showSummary && <div className="card border-0 shadow-sm mb-4">
        <div className="card-body row g-3">
          <div className="col-md-6">
            <label className="form-label" htmlFor="admin-attendance-date-filter">Search / Filter by Date</label>
            <div className="input-group">
              <input id="admin-attendance-date-filter" type="date" className="form-control" value={sessionDateFilter} onChange={(event) => {
                setSessionDateFilter(event.target.value);
                setActiveSession('');
                setRecords([]);
                setLoadingRoster(false);
              }} />
              <button type="button" className="btn btn-outline-primary" disabled={!sessionDateFilter} onClick={() => {
                setSessionDateFilter('');
                setActiveSession('');
                setRecords([]);
                setLoadingRoster(false);
              }}>Clear</button>
            </div>
          </div>
          <div className="col-md-6">
            <label className="form-label" htmlFor="admin-attendance-session">Scheduled session</label>
            <select id="admin-attendance-session" className="form-select" value={activeSession} onChange={(event) => {
              setActiveSession(event.target.value);
              setRecords([]);
            }}>
              <option value="">Select scheduled session</option>
              {filteredAdminSessions.map((session) => <option key={session.id} value={session.id}>{formatDate(session.sessionDate)} · Slot {session.slot} · {session.roomName}</option>)}
            </select>
          </div>
        </div>
      </div>}

      {adminView && !selectedAdminClassId && !showSummary && <div className="card border-0 shadow-sm mb-4">
        <div className="card-body text-center text-muted p-5">Select an Academic Term, class, and course to view attendance logs and eligibility.</div>
      </div>}
      {adminView && selectedAdminClassId && !selectedAdminCourseId && !showSummary && <div className="card border-0 shadow-sm mb-4">
        <div className="card-body text-center text-muted p-5">{loadingAdminCourses ? 'Loading courses…' : 'Select a course to view its scheduled sessions and attendance logs.'}</div>
      </div>}
      {adminView && selectedCourse && !selectedSession && !showSummary && <div className="card border-0 shadow-sm mb-4">
        <div className="card-body text-center text-muted p-5">{loadingAdminSessions ? 'Loading scheduled sessions…' : !adminSessions.length ? 'No scheduled sessions are available for this class and course.' : filteredAdminSessions.length ? 'Select a scheduled session to inspect its attendance logs.' : 'No sessions match the selected date.'}</div>
      </div>}

      {!adminView && !showSummary && !routeSession && todaySessions.length > 1 && <div className="d-flex flex-wrap gap-2 mb-3" aria-label="Today's scheduled slots">
        {todaySessions.map((session) => <button key={session.id} type="button" className={`btn btn-sm ${String(session.id) === String(activeSession) ? 'btn-primary' : 'btn-outline-primary'}`} onClick={() => setActiveSession(String(session.id))}>
          Slot {session.slot} · {session.courseCode} · {session.roomName}
        </button>)}
      </div>}

      {!adminView && !showSummary && selectedClass && <div className={`alert ${!readOnly && selectedSession ? 'alert-success' : 'alert-light border'} mb-2`}>
        <div className="d-flex flex-wrap gap-2">
          <strong>Today: {todayLabel}</strong>
          <span><strong>Class &amp; Course:</strong> {sessionInfo?.classCode || selectedCourse?.classCode} · {sessionInfo?.courseCode || selectedCourse?.courseCode}</span>
          <span><strong>Session Date:</strong> {sessionInfo ? formatDate(sessionInfo.sessionDate) : '—'}</span>
          <span><strong>Slot &amp; Time:</strong> {sessionInfo ? `Slot ${sessionInfo.slot} · ${TIMETABLE_SLOTS[sessionInfo.slot - 1] || 'Time unavailable'}` : '—'}</span>
          <span><strong>Room:</strong> {sessionInfo?.roomName || '—'}</span>
        </div>
        {!sessionInfo && <div className="small mt-1">{!todayChecked ? 'Checking today’s schedule…' : loadingRoster ? 'Finding the nearest scheduled session…' : 'No scheduled session was found for this class in the selected Academic Term.'}</div>}
        {!readOnly && selectedSession && <div className="small fw-semibold mt-1">Today’s session is active and attendance is editable.</div>}
      </div>}
      {!adminView && !showSummary && selectedClass && readOnly && (todayChecked || routeSession) && <div className="alert alert-secondary py-2">
        {routeSession
          ? 'This session is read-only. Attendance can only be edited on the scheduled class date.'
          : 'No session is scheduled for today. Attendance can only be edited on the scheduled class date.'}
      </div>}

      {!showSummary && (adminView ? Boolean(selectedSession) : Boolean(selectedClass || selectedSession)) && <div className="card border-0 shadow-sm mb-4">
        <div className="table-responsive"><table className="table align-middle mb-0">
          <thead className="table-light"><tr><th>#</th><th>Student ID</th><th>Full Name</th><th>Email</th><th>Attendance</th><th>Absence Reason / Note</th></tr></thead>
          <tbody>{records.length ? records.map((record, index) => <tr key={record.studentId}>
            <td>{index + 1}</td><td>{record.studentNumber}</td><td>{record.fullName}</td><td>{record.email}</td>
            <td>{adminView
              ? <span className={`badge ${record.attended === true ? 'text-bg-success' : record.attended === false ? 'text-bg-danger' : 'text-bg-secondary'}`}>{record.attended === true ? 'Attended' : record.attended === false ? 'Absent' : 'Not yet'}</span>
              : <div className="btn-group btn-group-sm"><button disabled={readOnly} className={`btn ${record.attended === true ? 'btn-success' : 'btn-outline-success'}`} onClick={() => setRecords(records.map((row) => row.studentId === record.studentId ? { ...row, attended: true, absentReason: '' } : row))}>Attended</button><button disabled={readOnly} className={`btn ${record.attended === false ? 'btn-danger' : 'btn-outline-danger'}`} onClick={() => setRecords(records.map((row) => row.studentId === record.studentId ? { ...row, attended: false } : row))}>Absent</button></div>}</td>
            <td>{adminView
              ? record.absentReason || '—'
              : <input className="form-control form-control-sm" disabled={readOnly || record.attended !== false} maxLength="1000" placeholder="Optional absence note" value={record.absentReason} onChange={(event) => setRecords(records.map((row) => row.studentId === record.studentId ? { ...row, absentReason: event.target.value } : row))} />}</td>
          </tr>) : <tr><td colSpan="6" className="text-center text-muted p-5">{loadingSession || loadingRoster ? 'Loading attendance roster…' : 'No students are enrolled in this class.'}</td></tr>}</tbody>
        </table></div>
        {!readOnly && records.length > 0 && <div className="card-footer bg-white text-end"><button className="btn btn-primary" onClick={save} disabled={saving}>{saving ? 'Saving…' : 'Save attendance'}</button></div>}
      </div>}

      {showSummary && summaryScope && <div className="card border-0 shadow-sm">
        <div className="card-header bg-white">
          <div className="fw-bold">Attendance Summary &amp; Eligibility</div>
          {adminView && selectedCourse && <div className="small text-muted mt-1">{selectedCourse.classCode} · {selectedCourse.courseCode} - {selectedCourse.courseName}</div>}
        </div>
        <div className="table-responsive"><table className="table align-middle mb-0">
          <thead className="table-light"><tr><th>#</th><th>Student ID</th><th>Full Name</th><th>Email</th>{adminView && <th>Course</th>}<th>Total Sessions</th><th>Absent</th><th>Absence Rate (%)</th><th>Status</th></tr></thead>
          <tbody>{summary.length ? summary.map((item, index) => <tr key={item.studentId}>
            <td>{index + 1}</td><td>{item.studentNumber}</td><td>{item.fullName}</td><td>{item.email}</td>
            {adminView && <td>{selectedCourse ? `${selectedCourse.courseCode} - ${selectedCourse.courseName}` : '—'}</td>}
            <td>{item.totalSessions}</td><td>{item.absentCount}</td><td>{Number(item.absenceRate).toFixed(1)}%</td>
            <td>{Number(item.absenceRate) <= 20
              ? <span className="badge text-bg-success">Eligible</span>
              : <span className="badge text-bg-danger">Failed Attendance</span>}</td>
          </tr>) : <tr><td colSpan={adminView ? 9 : 8} className="text-center text-muted p-4">{loadingSummary ? 'Loading attendance summary…' : 'No students are enrolled in this class.'}</td></tr>}</tbody>
        </table></div>
      </div>}
    </div>
  );
}
