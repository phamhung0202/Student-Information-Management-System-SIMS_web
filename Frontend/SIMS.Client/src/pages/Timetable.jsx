import React, { useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import api from '../services/api';
import { useAuth } from '../context/AuthContext';
import { useDialog } from '../context/DialogContext';
import { CalendarDays } from 'lucide-react';
import { TIMETABLE_SLOTS } from '../constants/timetable';

const weekdays = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
const weekStartOf = (value) => {
  const date = new Date(value);
  date.setHours(0, 0, 0, 0);
  date.setDate(date.getDate() - ((date.getDay() + 6) % 7));
  return date;
};
const dateParam = (date) => `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
const filterSessionsForClass = (items, adminView, classId) =>
  adminView ? items.filter((session) => String(session.classId) === String(classId)) : items;
const sessionCompleted = (session) => {
  const endTime = TIMETABLE_SLOTS[session.slot - 1].split('-')[1];
  const [hours, minutes] = endTime.split(':').map(Number);
  const end = new Date(session.sessionDate);
  end.setHours(hours, minutes, 0, 0);
  return end <= new Date();
};

export default function Timetable() {
  const { user } = useAuth();
  const { alert } = useDialog();
  const navigate = useNavigate();
  const role = user?.role;
  const isAdmin = role === 'Admin';
  const isStudent = role === 'Student';
  const [semesters, setSemesters] = useState([]);
  const [years, setYears] = useState([]);
  const [year, setYear] = useState('');
  const [weeks, setWeeks] = useState([]);
  const [weekStart, setWeekStart] = useState('');
  const [sessions, setSessions] = useState([]);
  const [rooms, setRooms] = useState([]);
  const [classes, setClasses] = useState([]);
  const [courses, setCourses] = useState([]);
  const [selectedClassId, setSelectedClassId] = useState('');
  const [form, setForm] = useState({ classCourseId: '', roomId: '', sessionDate: '', slot: '' });
  const [recurring, setRecurring] = useState(false);
  const [selectedDays, setSelectedDays] = useState([]);
  const [selectedSlots, setSelectedSlots] = useState(['1']);
  const [attendanceSummary, setAttendanceSummary] = useState([]);
  const [loading, setLoading] = useState(true);
  const weekdaysManuallyChanged = useRef(false);

  useEffect(() => {
    let isCurrent = true;
    const load = async () => {
      try {
        const [termResponse, yearResponse] = await Promise.all([api.get('/semesters'), api.get('/schedules/years')]);
        if (!isCurrent) return;
        setSemesters(termResponse.data);
        const availableYears = yearResponse.data || [];
        setYears(availableYears);
        if (!isAdmin) {
          const initialYear = availableYears.includes(String(new Date().getFullYear())) ? String(new Date().getFullYear()) : (availableYears[0] || '');
          setYear(initialYear);
        }
        if (isAdmin) {
          const [roomResponse, classResponse] = await Promise.all([api.get('/rooms'), api.get('/classes')]);
          if (!isCurrent) return;
          setRooms(roomResponse.data.filter((room) => room.isActive));
          setClasses(classResponse.data);
        }
      } catch (error) {
        if (isCurrent) await alert(error.response?.data?.message || 'Unable to load timetable filters.', 'Timetable', 'danger');
      }
    };
    load();
    return () => { isCurrent = false; };
  }, [alert, isAdmin]);

  useEffect(() => {
    if (!weekStart || !role) return;
    if (isAdmin && !selectedClassId) {
      setSessions([]);
      setLoading(false);
      return;
    }
    let isCurrent = true;
    setLoading(true);
    setSessions([]);
    api.get('/schedules', { params: { weekStart: weekStart.substring(0, 10) } })
      .then((response) => {
        if (isCurrent) setSessions(filterSessionsForClass(response.data || [], isAdmin, selectedClassId));
      })
      .catch((error) => {
        if (isCurrent) alert(error.response?.data?.message || 'Unable to load timetable.', 'Timetable', 'danger');
      })
      .finally(() => {
        if (isCurrent) setLoading(false);
      });
    return () => { isCurrent = false; };
  }, [weekStart, role, isAdmin, selectedClassId, alert]);

  useEffect(() => {
    if (!isStudent) return;
    api.get('/schedules/my-attendance-summary')
      .then((response) => setAttendanceSummary(response.data || []))
      .catch((error) => alert(error.response?.data?.message || 'Unable to load attendance summary.', 'Timetable', 'danger'));
  }, [isStudent]);

  useEffect(() => {
    if (!selectedClassId) { setCourses([]); return; }
    api.get(`/classes/${selectedClassId}/courses`)
      .then((response) => setCourses(response.data || []))
      .catch((error) => alert(error.response?.data?.message || 'Unable to load class courses.', 'Timetable', 'danger'));
  }, [selectedClassId]);

  const selectedClass = classes.find((item) => String(item.classId) === String(selectedClassId));
  const currentTerm = semesters.find((term) => term.semesterId === selectedClass?.semesterId);
  useEffect(() => {
    if (isAdmin && !selectedClassId) {
      setWeeks([]);
      setWeekStart('');
      if (year) setYear('');
      return;
    }
    if (!year) {
      setWeeks([]);
      setWeekStart('');
      return;
    }

    let isCurrent = true;
    api.get('/schedules/weeks', { params: { year } }).then((response) => {
      if (!isCurrent) return;
      let availableWeeks = response.data || [];
      if (isAdmin && currentTerm) {
        const termStart = new Date(currentTerm.startDate);
        const termEnd = new Date(currentTerm.endDate);
        const today = new Date();
        termStart.setHours(0, 0, 0, 0);
        termEnd.setHours(0, 0, 0, 0);
        today.setHours(0, 0, 0, 0);
        availableWeeks = availableWeeks.filter((week) => (
          new Date(week.startDate) <= termEnd && new Date(week.endDate) >= termStart
        ));
        const todayIsInTerm = today >= termStart && today <= termEnd;
        const currentWeek = dateParam(weekStartOf(today));
        const defaultWeek = todayIsInTerm
          ? availableWeeks.find((week) => week.startDate.substring(0, 10) === currentWeek)
          : null;
        setWeeks(availableWeeks);
        setWeekStart(defaultWeek?.startDate || availableWeeks[0]?.startDate || '');
        return;
      }
      setWeeks(availableWeeks);
      const currentWeek = dateParam(weekStartOf(new Date()));
      setWeekStart(availableWeeks.find((week) => week.startDate.substring(0, 10) === currentWeek)?.startDate || availableWeeks[0]?.startDate || '');
    }).catch((error) => {
      if (isCurrent) alert(error.response?.data?.message || 'Unable to load weeks.', 'Timetable', 'danger');
    });
    return () => { isCurrent = false; };
  }, [alert, currentTerm, isAdmin, selectedClassId, year]);

  useEffect(() => {
    if (!isAdmin || !selectedClass?.semesterId || !form.classCourseId) return undefined;
    let isCurrent = true;
    api.get('/schedules/term', {
      params: { semesterId: selectedClass.semesterId, classId: selectedClass.classId }
    })
      .then((response) => {
        if (!isCurrent) return;
        const matchingDays = [...new Set((response.data || [])
          .filter((session) => String(session.classCourseId) === String(form.classCourseId))
          .map((session) => ((new Date(session.sessionDate).getDay() + 6) % 7) + 1))];
        if (!weekdaysManuallyChanged.current) setSelectedDays(matchingDays);
      })
      .catch((error) => {
        if (isCurrent) alert(error.response?.data?.message || 'Unable to load scheduled weekdays for this course.', 'Timetable', 'danger');
      });
    return () => { isCurrent = false; };
  }, [alert, form.classCourseId, isAdmin, selectedClass?.classId, selectedClass?.semesterId]);

  const dates = useMemo(() => {
    const monday = weekStartOf(weekStart || new Date());
    return weekdays.map((_, day) => {
      const date = new Date(monday);
      date.setDate(date.getDate() + day);
      return date;
    });
  }, [weekStart]);

  const createSchedule = async (event) => {
    event.preventDefault();
    if (!selectedClass || !currentTerm) {
      await alert('Assign an Academic Term to this class before scheduling sessions.', 'Scheduling validation', 'warning');
      return;
    }
    try {
      if (recurring) {
        const response = await api.post('/schedules/recurring', {
          classId: Number(selectedClassId),
          classCourseId: Number(form.classCourseId),
          roomId: Number(form.roomId),
          weekdays: selectedDays,
          slots: selectedSlots.map(Number)
        });
        const { createdCount, skipped } = response.data;
        const summary = [`${createdCount} session${createdCount === 1 ? '' : 's'} created successfully.`];
        if (skipped?.length) summary.push(`Skipped ${skipped.length} session(s):\n${skipped.join('\n')}`);
        await alert(summary.join('\n\n'), 'Recurring schedule summary', skipped?.length ? 'warning' : 'primary');
      } else {
        const response = await api.post('/schedules', {
          classId: Number(selectedClassId),
          classCourseId: Number(form.classCourseId),
          roomId: Number(form.roomId),
          sessionDate: form.sessionDate,
          slot: Number(form.slot)
        });
        await alert(`${response.data.createdCount} session created successfully.`, 'Timetable', 'primary');
      }
      if (weekStart) setWeekStart(`${weekStart.substring(0, 10)}T00:00:00`);
      const refresh = await api.get('/schedules', { params: { weekStart: weekStart.substring(0, 10) } });
      setSessions(filterSessionsForClass(refresh.data || [], isAdmin, selectedClassId));
    } catch (error) {
      await alert(error.response?.data?.message || 'Unable to schedule the session.', 'Scheduling validation', 'danger');
    }
  };

  const openSession = (session) => {
    if (!isAdmin && !isStudent) navigate(`/lecturer/attendance?sessionId=${session.id}`);
  };

  return (
    <div className="container-fluid p-0">
      <div className="d-flex align-items-center gap-3 mb-4">
        <CalendarDays size={26} className="text-primary" />
        <div><h4 className="fw-bold mb-0">{isAdmin ? 'Timetable Management' : 'Weekly Timetable'}</h4><small className="text-muted">Weekly class schedule and academic-term dates</small></div>
      </div>
      {isAdmin && (
        <form className="card border-0 shadow-sm mb-4" onSubmit={createSchedule}>
          <div className="card-header bg-white fw-bold">Schedule a class session</div>
          <div className="card-body row g-3 align-items-end">
            <div className="col-lg-3"><label className="form-label">Class</label>
              <select className="form-select" value={selectedClassId} required onChange={(event) => {
                const classId = event.target.value;
                const nextClass = classes.find((item) => String(item.classId) === String(classId));
                const nextTerm = semesters.find((term) => term.semesterId === nextClass?.semesterId);
                setSelectedClassId(classId);
                setYear(nextTerm ? String(nextTerm.academicYear) : '');
                setWeeks([]);
                setWeekStart('');
                setCourses([]);
                setSelectedDays([]);
                setSessions([]);
                setForm((current) => ({ ...current, classCourseId: '', slot: '' }));
              }}>
                <option value="">Select a class</option>{classes.map((cls) => <option key={cls.classId} value={cls.classId}>{cls.classCode} {cls.termName ? `(${cls.termName})` : '(No Academic Term)'}</option>)}
              </select>
            </div>
            <div className="col-lg-3"><label className="form-label">Assigned course / lecturer</label>
              <select className="form-select" value={form.classCourseId} required onChange={(event) => {
                weekdaysManuallyChanged.current = false;
                setSelectedDays([]);
                setForm((current) => ({ ...current, classCourseId: event.target.value }));
              }}>
                <option value="">Select a course</option>{courses.map((course) => <option key={course.classCourseId} value={course.classCourseId}>{course.courseCode} - {course.courseName} / {course.lecturerName || 'No lecturer'}</option>)}
              </select>
            </div>
            <div className="col-lg-3"><label className="form-label">Room</label><select className="form-select" value={form.roomId} required onChange={(event) => setForm({ ...form, roomId: event.target.value })}><option value="">Select room</option>{rooms.map((room) => <option key={room.id} value={room.id}>{room.roomName}</option>)}</select></div>
            <div className="col-lg-3">{currentTerm
              ? <div className="alert alert-info py-2 mb-0 small">{currentTerm.semesterName} {currentTerm.academicYear} · {new Date(currentTerm.startDate).toLocaleDateString()} – {new Date(currentTerm.endDate).toLocaleDateString()} · {currentTerm.termStatus}</div>
              : selectedClass && !selectedClass.semesterId && <div className="alert alert-warning py-2 mb-0 small">Selected class has no Academic Term.</div>}</div>
            <div className="col-lg-2 form-check ms-2"><input className="form-check-input" id="recurring" type="checkbox" checked={recurring} onChange={(event) => setRecurring(event.target.checked)} /><label className="form-check-label" htmlFor="recurring">Repeat weekly through term</label></div>
            {recurring ? <>
              <div className="col-lg-5"><label className="form-label d-block">Weekdays</label>{weekdays.map((day, index) => <label key={day} className="form-check form-check-inline"><input className="form-check-input" type="checkbox" checked={selectedDays.includes(index + 1)} onChange={(event) => {
                weekdaysManuallyChanged.current = true;
                setSelectedDays((current) => event.target.checked ? [...current, index + 1] : current.filter((value) => value !== index + 1));
              }} />{day}</label>)}</div>
              <div className="col-lg-4"><label className="form-label d-block">Slots</label>{TIMETABLE_SLOTS.map((time, index) => <label key={time} className="form-check form-check-inline"><input className="form-check-input" type="checkbox" checked={selectedSlots.includes(String(index + 1))} onChange={(event) => setSelectedSlots(event.target.checked ? [...selectedSlots, String(index + 1)] : selectedSlots.filter((value) => value !== String(index + 1)))} />{index + 1}</label>)}</div>
            </> : <>
              <div className="col-lg-3"><label className="form-label">Date</label><input className="form-control" type="date" required min={currentTerm?.startDate.substring(0, 10)} max={currentTerm?.endDate.substring(0, 10)} value={form.sessionDate} onChange={(event) => setForm({ ...form, sessionDate: event.target.value })} /></div>
              <div className="col-lg-2"><label className="form-label">Slot</label><select className="form-select" value={form.slot} required onChange={(event) => setForm({ ...form, slot: event.target.value })}><option value="">Select slot</option>{TIMETABLE_SLOTS.map((time, index) => <option key={time} value={index + 1}>Slot {index + 1} ({time})</option>)}</select></div>
            </>}
            <div className="col-lg-2"><button className="btn btn-primary w-100" type="submit">Create schedule</button></div>
          </div>
        </form>
      )}
      <div className="card border-0 shadow-sm">
        <div className="card-header bg-white d-flex gap-3 flex-wrap align-items-center">
          <label className="fw-semibold">Year <select className="form-select form-select-sm d-inline-block ms-2" style={{ width: 140 }} value={year} disabled={isAdmin && !selectedClassId} onChange={(event) => setYear(event.target.value)}>
            <option value="">Select year</option>{(isAdmin && currentTerm ? [String(currentTerm.academicYear)] : years).map((item) => <option key={item} value={item}>{item}</option>)}
          </select></label>
          <label className="fw-semibold">Week <select className="form-select form-select-sm d-inline-block ms-2" style={{ width: 180 }} value={weekStart} disabled={isAdmin && !selectedClassId} onChange={(event) => setWeekStart(event.target.value)}>
            <option value="">Select week</option>{weeks.map((week) => <option key={week.startDate} value={week.startDate}>{week.label}</option>)}
          </select></label>
        </div>
        {isAdmin && !selectedClassId
          ? <div className="text-center text-muted p-5">Select a class to view and manage its weekly timetable.</div>
          : <div className="table-responsive">
          <table className="table table-bordered align-middle text-center mb-0 timetable-grid">
            <colgroup><col className="timetable-slot-column" /><col span="7" /></colgroup>
            <thead className="table-light"><tr><th className="text-center align-middle">Slot</th>{weekdays.map((day, index) => <th key={day} className="text-center align-middle">{day}<br /><small>{dates[index].toLocaleDateString('en-GB', { day: '2-digit', month: '2-digit' })}</small></th>)}</tr></thead>
            <tbody>{TIMETABLE_SLOTS.map((time, slotIndex) => <tr key={time}>
              <th scope="row" className="text-center align-middle">Slot {slotIndex + 1}<br /><small className="text-muted">({time})</small></th>
              {dates.map((date, dayIndex) => {
                const session = sessions.find((item) => item.slot === slotIndex + 1 && new Date(item.sessionDate).toDateString() === date.toDateString());
                if (!session) return <td key={dayIndex} className="text-center align-middle text-muted">—</td>;
                const attendance = session.attended === null || session.attended === undefined ? 'Not yet' : session.attended ? 'Attended' : 'Absent';
                const title = !isAdmin ? `${session.classCode} · ${session.courseCode} · ${session.roomName} · ${session.lecturerName}${session.absenceReason ? `\nReason: ${session.absenceReason}` : ''}` : undefined;
                const sessionStatus = session.canRecordAttendance ? 'Today · attendance available' : sessionCompleted(session) ? 'Read-only' : 'Upcoming · not yet';
                const sessionContent = <>
                    <strong>{session.classCode} · {session.courseCode}</strong>
                    <small>at {session.roomName}</small>
                    {(isStudent || isAdmin) && <small>{session.lecturerName}</small>}
                    {!isAdmin && <span className={isStudent ? session.attended === null || session.attended === undefined ? 'text-muted' : session.attended ? 'text-success' : 'text-danger' : 'text-muted'}>
                      {isStudent ? `(${attendance})` : sessionStatus}
                    </span>}
                </>;
                return <td key={dayIndex} className="p-2 text-center align-middle">
                  {isAdmin
                    ? <div className="timetable-session d-flex flex-column align-items-center justify-content-center text-center gap-1 py-3 px-2 border rounded bg-light">{sessionContent}</div>
                    : <button type="button" className="btn btn-sm w-100 py-3 px-2 timetable-session btn-light" title={title} onClick={() => openSession(session)}>
                      <span className="d-flex flex-column align-items-center justify-content-center text-center gap-1">{sessionContent}</span>
                    </button>}
                </td>;
              })}
            </tr>)}</tbody>
          </table>
          {loading && <div className="text-center p-3 text-muted">Loading timetable…</div>}
        </div>}
      </div>
      {isStudent && <div className="small text-muted mt-2">Hover an absent session to see the lecturer’s note.</div>}
      {isStudent && <div className="card border-0 shadow-sm mt-4">
        <div className="card-header bg-white fw-bold">Attendance Summary</div>
        <div className="table-responsive"><table className="table align-middle mb-0">
          <thead className="table-light"><tr><th>#</th><th>Class / Course</th><th>Absent / Total Sessions</th><th>Absence Rate (%)</th><th>Status</th></tr></thead>
          <tbody>{attendanceSummary.length ? attendanceSummary.map((item, index) => <tr key={`${item.classId}-${item.semesterId}`}>
            <td>{index + 1}</td><td>{item.classCode}{item.courseCodes ? ` · ${item.courseCodes}` : ''}</td><td>{item.absentCount} / {item.totalSessions}</td><td>{Number(item.absenceRate).toFixed(1)}%</td>
            <td><span className={`badge ${item.status === 'Eligible' ? 'text-bg-success' : 'text-bg-danger'}`}>{item.status}</span></td>
          </tr>) : <tr><td colSpan="5" className="text-center text-muted p-4">No enrolled classes with an assigned Academic Term.</td></tr>}</tbody>
        </table></div>
      </div>}
    </div>
  );
}
