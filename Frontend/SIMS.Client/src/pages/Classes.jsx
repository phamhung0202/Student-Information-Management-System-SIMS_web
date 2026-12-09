import React, { useState, useEffect } from 'react';
import api from '../services/api';
import { useDialog } from '../context/DialogContext';
import { getClassDisplayName, getCohortDisplayName, getMajorDisplayName } from '../constants/academic';
import { 
  Users, 
  Plus, 
  BookOpen, 
  GraduationCap, 
  Calendar, 
  ArrowRightLeft, 
  Trash2, 
  ChevronRight, 
  UserPlus, 
  Layers, 
  Search, 
  X, 
  Check, 
  AlertCircle 
} from 'lucide-react';

const STANDARD_MAJORS = [
  'Software Engineering',
  'Semiconductor Technology',
  'Business Administration',
  'Marketing',
  'Graphic Design'
];

const MAJOR_BADGES = {
  'Software Engineering': 'badge-primary',
  'Semiconductor Technology': 'badge-info',
  'Business Administration': 'badge-success',
  'Marketing': 'badge-warning',
  'Graphic Design': 'badge-danger'
};

export default function Classes() {
  const { alert, confirm } = useDialog();
  const [cohorts, setCohorts] = useState([]);
  const [selectedCohort, setSelectedCohort] = useState('01');
  const [classes, setClasses] = useState([]);
  const [academicTerms, setAcademicTerms] = useState([]);
  const [selectedTermId, setSelectedTermId] = useState('');
  const [loading, setLoading] = useState(false);
  const [creatingMajor, setCreatingMajor] = useState(null);

  // Modals
  const [showCohortModal, setShowCohortModal] = useState(false);
  const [newCohortCode, setNewCohortCode] = useState('');
  const [newCohortName, setNewCohortName] = useState('');

  // Selected Class for Detail View
  const [selectedClass, setSelectedClass] = useState(null);
  const [activeTab, setActiveTab] = useState('students'); // 'students' | 'courses'
  const [classStudents, setClassStudents] = useState([]);
  const [classCourses, setClassCourses] = useState([]);
  const [loadingDetail, setLoadingDetail] = useState(false);

  // Add Candidate Students Modal
  const [showCandidateModal, setShowCandidateModal] = useState(false);
  const [candidateStudents, setCandidateStudents] = useState([]);
  const [selectedCandidateIds, setSelectedCandidateIds] = useState([]);
  const [candidateSearch, setCandidateSearch] = useState('');
  const [submittingCandidate, setSubmittingCandidate] = useState(false);

  // Transfer Student Modal
  const [showTransferModal, setShowTransferModal] = useState(false);
  const [studentToTransfer, setStudentToTransfer] = useState(null);
  const [targetClassId, setTargetClassId] = useState('');
  const [submittingTransfer, setSubmittingTransfer] = useState(false);

  // Assign Course Modal
  const [showAssignCourseModal, setShowAssignCourseModal] = useState(false);
  const [availableCourses, setAvailableCourses] = useState([]);
  const [availableLecturers, setAvailableLecturers] = useState([]);
  const [availableSemesters, setAvailableSemesters] = useState(['Spring', 'Summer', 'Fall']);
  const [assignForm, setAssignForm] = useState({
    courseId: '',
    semester: 'Spring',
    lecturerId: ''
  });
  const [submittingAssign, setSubmittingAssign] = useState(false);

  // Load cohorts and classes
  useEffect(() => {
    fetchCohorts();
    api.get('/semesters').then((response) => setAcademicTerms(response.data || [])).catch((error) => console.error(error));
  }, []);

  useEffect(() => {
    if (selectedCohort) {
      fetchClasses(selectedCohort);
    }
  }, [selectedCohort]);

  const fetchCohorts = async () => {
    try {
      const res = await api.get('/classes/cohorts');
      setCohorts(res.data);
      if (res.data.length > 0 && !selectedCohort) {
        setSelectedCohort(res.data[0].cohortCode);
      }
    } catch (err) {
      console.error(err);
      await alert('Unable to load academic terms.', 'Data Loading Error', 'danger');
    }
  };

  const fetchClasses = async (cohortCode) => {
    setLoading(true);
    try {
      const res = await api.get('/classes', { params: { cohortCode } });
      setClasses(res.data || []);
    } catch (err) {
      console.error(err);
      await alert('Unable to load classes.', 'Data Loading Error', 'danger');
    } finally {
      setLoading(false);
    }
  };

  const handleCreateCohort = async (e) => {
    e.preventDefault();
    if (!newCohortCode.trim()) {
      await alert('Enter a cohort code (e.g., 03).', 'Notice', 'warning');
      return;
    }
    try {
      await api.post('/classes/cohorts', {
        cohortCode: newCohortCode.trim(),
        cohortName: newCohortName.trim() || `Cohort ${newCohortCode.trim()}`
      });
      setShowCohortModal(false);
      setNewCohortCode('');
      setNewCohortName('');
      await fetchCohorts();
      setSelectedCohort(newCohortCode.trim());
      await alert('Cohort created successfully!', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while creating the cohort.', 'Error', 'danger');
    }
  };

  const handleCreateClass = async (major) => {
    setCreatingMajor(major);
    try {
      const res = await api.post('/classes', {
        major,
        cohortCode: selectedCohort
      });
      
      // Update UI state immediately by appending newly created class or re-fetching
      if (res.data) {
        setClasses(prev => [...prev, res.data]);
      }
      await fetchClasses(selectedCohort);
      await alert(`Class ${res.data?.classCode || ''} created successfully!`, 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while creating the class.', 'Error', 'danger');
    } finally {
      setCreatingMajor(null);
    }
  };

  const handleDeleteClass = async (cls, e) => {
    if (e) {
      e.preventDefault();
      e.stopPropagation();
    }
    const confirmed = await confirm(
      `Are you sure you want to delete class ${cls.classCode} (${getClassDisplayName(cls.className)})?\nAll student assignments and courses for this class will be deleted.`,
      'Confirm Class Deletion',
      { confirmText: 'Delete Class', cancelText: 'Cancel', variant: 'danger' }
    );
    if (!confirmed) return;

    try {
      await api.delete(`/classes/${cls.classId}`);
      // Immediately remove from local state
      setClasses(prev => prev.filter(c => c.classId !== cls.classId));
      if (selectedClass && selectedClass.classId === cls.classId) {
        setSelectedClass(null);
      }
      await fetchClasses(selectedCohort);
      await alert(`Class ${cls.classCode} deleted successfully.`, 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while deleting the class.', 'Error', 'danger');
    }
  };

  // Open Class Detail
  const openClassDetail = async (cls) => {
    setSelectedClass(cls);
    setSelectedTermId(String(cls.semesterId || ''));
    setActiveTab('students');
    await loadClassDetail(cls.classId);
  };

  const saveClassTerm = async () => {
    if (!selectedClass || !selectedTermId) {
      await alert('Select an Academic Term for this class.', 'Academic Term', 'warning');
      return;
    }
    try {
      const response = await api.put(`/classes/${selectedClass.classId}/term`, { semesterId: Number(selectedTermId) });
      const updated = { ...selectedClass, semesterId: response.data.semesterId, termName: response.data.termName };
      setSelectedClass(updated);
      setClasses((previous) => previous.map((cls) => cls.classId === updated.classId ? updated : cls));
      await alert(`Academic Term assigned: ${response.data.termName}.`, 'Academic Term', 'primary');
    } catch (error) {
      await alert(error.response?.data?.message || 'Unable to assign Academic Term.', 'Academic Term', 'danger');
    }
  };

  const loadClassDetail = async (classId) => {
    setLoadingDetail(true);
    try {
      const [stuRes, crsRes] = await Promise.all([
        api.get(`/classes/${classId}/students`),
        api.get(`/classes/${classId}/courses`)
      ]);
      setClassStudents(stuRes.data || []);
      setClassCourses(crsRes.data || []);
      // Synchronize studentCount and courseCount in selectedClass
      setSelectedClass(prev => prev ? {
        ...prev,
        studentCount: stuRes.data?.length || 0,
        courseCount: crsRes.data?.length || 0
      } : prev);
    } catch (err) {
      console.error(err);
      await alert('An error occurred while loading class details.', 'Error', 'danger');
    } finally {
      setLoadingDetail(false);
    }
  };

  // Open candidate students modal
  const handleOpenAddStudents = async () => {
    if (!selectedClass) return;
    try {
      const res = await api.get(`/classes/${selectedClass.classId}/candidate-students`);
      setCandidateStudents(res.data || []);
      setSelectedCandidateIds([]);
      setCandidateSearch('');
      setShowCandidateModal(true);
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while loading students.', 'Error', 'danger');
    }
  };

  const handleToggleCandidate = (id) => {
    setSelectedCandidateIds(prev => 
      prev.includes(id) ? prev.filter(x => x !== id) : [...prev, id]
    );
  };

  const handleSelectAllCandidates = (filtered) => {
    if (selectedCandidateIds.length === filtered.length) {
      setSelectedCandidateIds([]);
    } else {
      setSelectedCandidateIds(filtered.map(s => s.personId));
    }
  };

  const handleSubmitAddStudents = async () => {
    if (selectedCandidateIds.length === 0) {
      await alert('Select at least one student.', 'Notice', 'warning');
      return;
    }

    const confirmed = await confirm(
      `Add ${selectedCandidateIds.length} selected student(s) to class ${selectedClass.classCode}?`,
      'Confirm Student Addition',
      { confirmText: 'Confirm', cancelText: 'Cancel', variant: 'primary' }
    );
    if (!confirmed) return;

    setSubmittingCandidate(true);
    try {
      await api.post(`/classes/${selectedClass.classId}/students`, {
        studentIds: selectedCandidateIds
      });
      // 1. Immediately close modal and reset selected checkboxes
      setShowCandidateModal(false);
      setSelectedCandidateIds([]);
      // 2. Immediately re-fetch student roster and update class list
      await loadClassDetail(selectedClass.classId);
      await fetchClasses(selectedCohort);
      // 3. Show notification
      await alert(`Students added to class ${selectedClass.classCode} successfully!`, 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while adding students.', 'Error', 'danger');
    } finally {
      setSubmittingCandidate(false);
    }
  };

  const handleRemoveStudent = async (student) => {
    const confirmed = await confirm(
      `Are you sure you want to remove ${student.fullName} (${student.studentNumber}) from class ${selectedClass.classCode}?`,
      'Confirm Student Removal',
      { confirmText: 'Remove Student', cancelText: 'Cancel', variant: 'danger' }
    );
    if (!confirmed) return;

    try {
      await api.delete(`/classes/${selectedClass.classId}/students/${student.studentId}`);
      await loadClassDetail(selectedClass.classId);
      await fetchClasses(selectedCohort);
      await alert('Student removed from class.', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while removing the student.', 'Error', 'danger');
    }
  };

  // Transfer Student
  const handleOpenTransfer = (student) => {
    setStudentToTransfer(student);
    setTargetClassId('');
    setShowTransferModal(true);
  };

  const handleSubmitTransfer = async () => {
    if (!targetClassId) {
      await alert('Select a target class.', 'Notice', 'warning');
      return;
    }
    setSubmittingTransfer(true);
    try {
      await api.post(`/classes/${selectedClass.classId}/transfer-student`, {
        studentId: studentToTransfer.studentId,
        targetClassId: parseInt(targetClassId)
      });
      setShowTransferModal(false);
      setStudentToTransfer(null);
      await loadClassDetail(selectedClass.classId);
      await fetchClasses(selectedCohort);
      await alert('Student transferred successfully!', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while transferring the student.', 'Error', 'danger');
    } finally {
      setSubmittingTransfer(false);
    }
  };

  // Assign Course
  const handleOpenAssignCourse = async () => {
    if (!selectedClass) return;
    try {
      const [crsRes, lecRes, semRes] = await Promise.all([
        api.get('/courses', { params: { pageSize: 500 } }),
        api.get('/lecturers/all').catch(() => api.get('/lecturers', { params: { pageSize: 500 } })),
        api.get('/semesters').catch(() => ({ data: [] }))
      ]);

      // 1. Filter courses matching class major
      const allCourses = crsRes.data?.items || (Array.isArray(crsRes.data) ? crsRes.data : []);
      const filteredCourses = allCourses.filter(c => c.major === selectedClass.major);
      setAvailableCourses(filteredCourses);

      // 2. Available lecturers: Filter ONLY lecturers matching the class major (department === selectedClass.major)
      const rawLecturers = Array.isArray(lecRes.data) ? lecRes.data : (lecRes.data?.items || []);
      const filteredLecturers = rawLecturers.filter(l => l.department === selectedClass.major);
      setAvailableLecturers(filteredLecturers);

      // 3. Available Semesters: Display with year & filter out past semesters (EndDate < CurrentDate)
      const rawSemesters = semRes.data || [];
      const now = new Date();
      // Keep only active or upcoming semesters (endDate >= now)
      const activeSemestersList = rawSemesters
        .filter(s => !s.endDate || new Date(s.endDate) >= now)
        .map(s => s.displayName || `${s.semesterName} ${s.academicYear}`.trim())
        .filter(Boolean);

      // Fallback to standard terms with current and next year if no future semesters configured
      const currentYear = now.getFullYear();
      const fallbackSemesters = [
        `Spring ${currentYear}`,
        `Summer ${currentYear}`,
        `Fall ${currentYear}`,
        `Spring ${currentYear + 1}`
      ];

      const combinedSemesters = activeSemestersList.length > 0 
        ? Array.from(new Set(activeSemestersList))
        : fallbackSemesters;

      setAvailableSemesters(combinedSemesters);

      setAssignForm({
        courseId: filteredCourses.length > 0 ? String(filteredCourses[0].courseId) : '',
        semester: combinedSemesters[0] || `Spring ${currentYear}`,
        lecturerId: ''
      });
      setShowAssignCourseModal(true);
    } catch (err) {
      console.error('Failed to load course assignment data:', err);
      await alert('Unable to load courses and lecturers.', 'Error', 'danger');
    }
  };

  const handleSubmitAssignCourse = async (e) => {
    e.preventDefault();
    if (!assignForm.courseId) {
      await alert('Select a course.', 'Notice', 'warning');
      return;
    }
    setSubmittingAssign(true);
    try {
      await api.post(`/classes/${selectedClass.classId}/courses`, {
        courseId: parseInt(assignForm.courseId),
        semester: assignForm.semester,
        lecturerId: assignForm.lecturerId ? parseInt(assignForm.lecturerId) : null
      });
      setShowAssignCourseModal(false);
      await loadClassDetail(selectedClass.classId);
      await fetchClasses(selectedCohort);
      await alert('Course assigned to class successfully! All students in the class have been synchronized.', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while assigning the course to the class.', 'Error', 'danger');
    } finally {
      setSubmittingAssign(false);
    }
  };

  const handleRemoveClassCourse = async (course) => {
    const confirmed = await confirm(
      `Are you sure you want to remove ${course.courseName} (${course.courseCode}) from this class?\nRelated grades will be deleted.`,
      'Confirm Course Removal',
      { confirmText: 'Remove Course', cancelText: 'Close', variant: 'danger' }
    );
    if (!confirmed) return;

    try {
      await api.delete(`/classes/${selectedClass.classId}/courses/${course.classCourseId}`);
      await loadClassDetail(selectedClass.classId);
      await fetchClasses(selectedCohort);
      await alert('Course removed from class successfully.', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while removing the course.', 'Error', 'danger');
    }
  };

  // Filter candidate students in modal
  const filteredCandidates = candidateStudents.filter(s => {
    const q = candidateSearch.toLowerCase();
    return (
      (s.fullName && s.fullName.toLowerCase().includes(q)) || 
      (s.studentNumber && s.studentNumber.toLowerCase().includes(q)) || 
      (s.email && s.email.toLowerCase().includes(q))
    );
  });

  return (
    <div className="container-fluid p-0">
      {/* Top Bar: Cohort selector & Add Cohort button */}
      <div className="d-flex flex-wrap justify-content-between align-items-center mb-4 pb-2 border-bottom">
        <div className="d-flex align-items-center gap-3">
          <div className="d-flex align-items-center gap-2">
            <Layers className="text-teal" size={24} style={{ color: 'var(--sims-accent)' }} />
            <h4 className="m-0 fw-bold">Class Management</h4>
          </div>
          <div className="d-flex align-items-center gap-2 ms-4">
            <span className="text-secondary fw-semibold">Cohort:</span>
            <select 
              className="form-select form-select-sm w-auto fw-bold"
              value={selectedCohort}
              onChange={(e) => {
                setSelectedCohort(e.target.value);
                setSelectedClass(null);
              }}
            >
              {cohorts.map(c => (
                <option key={c.cohortId} value={c.cohortCode}>
                  {getCohortDisplayName(c.cohortName)} ({c.cohortCode})
                </option>
              ))}
            </select>
          </div>
        </div>

        <button 
          className="btn btn-sm d-flex align-items-center gap-1 fw-semibold"
          style={{ color: '#0d9488', borderColor: '#99f6e4', backgroundColor: '#f0fdfa' }}
          onClick={() => setShowCohortModal(true)}
        >
          <Plus size={16} /> Add Cohort
        </button>
      </div>

      {/* Main Content Area */}
      {!selectedClass ? (
        /* View 1: 5 Major Sections with Class Cards */
        <div className="row g-4">
          {STANDARD_MAJORS.map(major => {
            const majorClasses = classes.filter(c => c.major === major);
            const badgeClass = MAJOR_BADGES[major] || 'badge-secondary';
            const isCreating = creatingMajor === major;

            return (
              <div key={major} className="col-12">
                <div className="card shadow-sm border-0 mb-3">
                  <div className="card-header bg-white py-3 d-flex justify-content-between align-items-center border-bottom flex-wrap gap-2">
                    <div className="d-flex align-items-center gap-2 flex-wrap">
                      <h5 className="m-0 fw-bold text-dark">{getMajorDisplayName(major)}</h5>
                      <span className={`badge ${badgeClass} fs-6`}>{majorClasses.length} classes</span>
                    </div>
                    <button 
                      className="btn btn-sm btn-sims-primary d-flex align-items-center gap-1"
                      onClick={() => handleCreateClass(major)}
                      disabled={isCreating}
                    >
                      <Plus size={15} /> {isCreating ? 'Creating...' : 'Create Class'}
                    </button>
                  </div>
                  <div className="card-body p-3">
                    {majorClasses.length === 0 ? (
                      <div className="text-center py-4 text-muted">
                        No classes found for <b>{getMajorDisplayName(major)}</b> in Cohort {selectedCohort}. Select <b>"+ Create Class"</b> to create the next class.
                      </div>
                    ) : (
                      <div className="row g-3">
                        {majorClasses.map(cls => (
                          <div key={cls.classId} className="col-md-4 col-sm-6">
                            <div 
                              className="card border h-100 shadow-none hover-card position-relative"
                              style={{ cursor: 'pointer', transition: 'all 0.2s', borderColor: '#e2e8f0' }}
                              onClick={() => openClassDetail(cls)}
                            >
                              <div className="card-body p-3">
                                <div className="d-flex justify-content-between align-items-start mb-2">
                                  <div>
                                    <h5 className="fw-bold m-0" style={{ color: '#0d9488' }}>{cls.classCode}</h5>
                                    <span className="badge bg-light text-secondary border mt-1">Cohort {cls.cohortCode}</span>
                                  </div>
                                  <button 
                                    type="button"
                                    className="btn btn-outline-danger btn-sm p-1 border-0"
                                    title="Delete class"
                                    onClick={(e) => handleDeleteClass(cls, e)}
                                  >
                                    <Trash2 size={16} />
                                  </button>
                                </div>
                                <div className="text-secondary small mb-3">{getClassDisplayName(cls.className)}</div>
                                <div className="small mb-2"><span className={`badge ${cls.termName ? 'bg-info-subtle text-info-emphasis' : 'bg-warning-subtle text-warning-emphasis'}`}>{cls.termName || 'Academic Term required'}</span></div>
                                <div className="d-flex justify-content-between border-top pt-2 small text-muted">
                                  <span className="d-flex align-items-center gap-1">
                                    <Users size={14} style={{ color: '#0d9488' }} /> {cls.studentCount} students
                                  </span>
                                  <span className="d-flex align-items-center gap-1">
                                    <BookOpen size={14} className="text-success" /> {cls.courseCount} courses
                                  </span>
                                </div>
                              </div>
                            </div>
                          </div>
                        ))}
                      </div>
                    )}
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      ) : (
        /* View 2: Class Detail View with 2 Tabs */
        <div className="card shadow-sm border-0">
          <div className="card-header bg-white py-3 border-bottom d-flex justify-content-between align-items-center flex-wrap gap-2">
            <div className="d-flex align-items-center gap-3">
              <button 
                className="btn btn-outline-secondary btn-sm"
                onClick={() => setSelectedClass(null)}
              >
                &larr; Back to List
              </button>
              <div>
                <h4 className="m-0 fw-bold d-flex align-items-center gap-2 flex-wrap" style={{ color: '#0d9488' }}>
                  {selectedClass.classCode} 
                  <span className="badge bg-light text-secondary border fs-6">Cohort {selectedClass.cohortCode}</span>
                  <span className={`badge ${MAJOR_BADGES[selectedClass.major] || 'badge-secondary'} fs-6`}>
                    {getMajorDisplayName(selectedClass.major)}
                  </span>
                </h4>
                <div className="d-flex align-items-center gap-2 mt-2">
                  <select className="form-select form-select-sm" value={selectedTermId} onChange={(event) => setSelectedTermId(event.target.value)} aria-label="Class Academic Term">
                    <option value="">Select Academic Term</option>
                    {academicTerms.map((term) => <option key={term.semesterId} value={term.semesterId}>{term.semesterName} {term.academicYear} ({term.termStatus})</option>)}
                  </select>
                  <button className="btn btn-sm btn-outline-primary" type="button" onClick={saveClassTerm}>Assign term</button>
                </div>
              </div>
            </div>

            <div className="d-flex align-items-center gap-2">
              <button 
                type="button"
                className="btn btn-outline-danger btn-sm d-flex align-items-center gap-1"
                onClick={(e) => handleDeleteClass(selectedClass, e)}
              >
                <Trash2 size={15} /> Delete Class
              </button>
              {activeTab === 'students' ? (
                <button 
                  type="button"
                  className="btn btn-sims-primary btn-sm d-flex align-items-center gap-1"
                  onClick={handleOpenAddStudents}
                >
                  <UserPlus size={16} /> Add Students
                </button>
              ) : (
                <button 
                  type="button"
                  className="btn btn-success btn-sm d-flex align-items-center gap-1"
                  onClick={handleOpenAssignCourse}
                >
                  <Plus size={16} /> Assign Course
                </button>
              )}
            </div>
          </div>

          {/* Navigation Tabs */}
          <div className="border-bottom px-3 pt-2 bg-light">
            <ul className="nav nav-tabs border-0">
              <li className="nav-item">
                <button 
                  className={`nav-link fw-semibold ${activeTab === 'students' ? 'active' : 'text-secondary'}`}
                  style={activeTab === 'students' ? { color: '#0d9488', borderBottomColor: '#0d9488' } : {}}
                  onClick={() => setActiveTab('students')}
                >
                  <Users size={16} className="me-2 inline-block" style={activeTab === 'students' ? { color: '#0d9488' } : {}} />
                  Students in Class ({classStudents.length})
                </button>
              </li>
              <li className="nav-item">
                <button 
                  className={`nav-link fw-semibold ${activeTab === 'courses' ? 'active' : 'text-secondary'}`}
                  style={activeTab === 'courses' ? { color: '#0d9488', borderBottomColor: '#0d9488' } : {}}
                  onClick={() => setActiveTab('courses')}
                >
                  <BookOpen size={16} className="me-2 inline-block" style={activeTab === 'courses' ? { color: '#0d9488' } : {}} />
                  Class Courses & Lecturers ({classCourses.length})
                </button>
              </li>
            </ul>
          </div>

          <div className="card-body p-0">
            {loadingDetail ? (
              <div className="text-center py-5 text-muted">Loading class details...</div>
            ) : activeTab === 'students' ? (
              /* TAB 1: Students */
              <div className="table-responsive">
                <table className="table table-hover align-middle mb-0">
                  <thead className="table-light">
                    <tr>
                      <th style={{ width: '60px' }} className="text-center">#</th>
                      <th>Student ID</th>
                      <th>Full Name</th>
                      <th>Email</th>
                      <th>Major</th>
                      <th className="text-end" style={{ width: '180px' }}>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {classStudents.length === 0 ? (
                      <tr>
                        <td colSpan="6" className="text-center py-5 text-muted">
                          This class has no students. Select <b>"+ Add Students"</b> to assign students to this class.
                        </td>
                      </tr>
                    ) : (
                      classStudents.map((cs, idx) => (
                        <tr key={cs.classStudentId}>
                          <td className="text-center text-muted">{idx + 1}</td>
                          <td><span className="badge bg-secondary font-monospace">{cs.studentNumber}</span></td>
                          <td className="fw-semibold">{cs.fullName}</td>
                          <td className="text-muted">{cs.email}</td>
                          <td><span className="badge bg-light text-dark border">{getMajorDisplayName(cs.academicProgram)}</span></td>
                          <td className="text-end">
                            <div className="btn-group btn-group-sm">
                              <button 
                                className="btn btn-outline-secondary"
                                style={{ borderColor: '#99f6e4', color: '#0d9488' }}
                                title="Transfer class"
                                onClick={() => handleOpenTransfer(cs)}
                              >
                                <ArrowRightLeft size={14} /> Transfer
                              </button>
                              <button 
                                className="btn btn-outline-danger"
                                title="Remove from class"
                                onClick={() => handleRemoveStudent(cs)}
                              >
                                <Trash2 size={14} />
                              </button>
                            </div>
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            ) : (
              /* TAB 2: Courses & Lecturers */
              <div className="table-responsive">
                <table className="table table-hover align-middle mb-0">
                  <thead className="table-light">
                    <tr>
                      <th style={{ width: '60px' }} className="text-center">#</th>
                      <th>Course Code</th>
                      <th>Course Name</th>
                      <th>Semester</th>
                      <th>Assigned Lecturer</th>
                      <th>Assigned On</th>
                      <th className="text-end text-nowrap" style={{ width: '100px', whiteSpace: 'nowrap' }}>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {classCourses.length === 0 ? (
                      <tr>
                        <td colSpan="7" className="text-center py-5 text-muted">
                          No courses have been assigned to this class. Select <b>"+ Assign Course"</b> to add one.
                        </td>
                      </tr>
                    ) : (
                      classCourses.map((cc, idx) => (
                        <tr key={cc.classCourseId}>
                          <td className="text-center text-muted">{idx + 1}</td>
                          <td><span className="badge bg-info text-dark font-monospace">{cc.courseCode}</span></td>
                          <td className="fw-semibold">{cc.courseName}</td>
                          <td><span className="badge" style={{ backgroundColor: '#0d9488' }}>{cc.semester}</span></td>
                          <td>
                            {cc.lecturerName ? (
                              <span className="fw-semibold text-dark">
                                <GraduationCap size={15} className="me-1 inline-block text-success" />
                                {cc.lecturerName} ({cc.lecturerCode})
                              </span>
                            ) : (
                              <span className="text-muted fst-italic">Unassigned</span>
                            )}
                          </td>
                          <td className="text-muted small">
                            {new Date(cc.assignedDate).toLocaleDateString('en-US')}
                          </td>
                          <td className="text-end">
                            <button 
                              className="btn btn-outline-danger btn-sm"
                              title="Remove course assignment"
                              onClick={() => handleRemoveClassCourse(cc)}
                            >
                              <Trash2 size={14} />
                            </button>
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Modal 1: Create Cohort */}
      {showCohortModal && (
        <div className="modal show d-block" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content">
              <form onSubmit={handleCreateCohort}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Add Cohort</h5>
                  <button type="button" className="btn-close" onClick={() => setShowCohortModal(false)}></button>
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label className="form-label fw-semibold">Cohort Code (2 digits) <span className="text-danger">*</span></label>
                    <input 
                      type="text" 
                      className="form-control"
                      placeholder="e.g., 03"
                      value={newCohortCode}
                      onChange={(e) => setNewCohortCode(e.target.value)}
                      maxLength={10}
                      required
                    />
                    <small className="text-muted">Classes will use this cohort code automatically (e.g., SE0301).</small>
                  </div>
                  <div className="mb-3">
                    <label className="form-label fw-semibold">Cohort Name (Optional)</label>
                    <input 
                      type="text" 
                      className="form-control"
                      placeholder="e.g., Cohort 03 (2026-2029)"
                      value={newCohortName}
                      onChange={(e) => setNewCohortName(e.target.value)}
                    />
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-secondary" onClick={() => setShowCohortModal(false)}>Cancel</button>
                  <button type="submit" className="btn btn-sims-primary">Create Cohort</button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {/* Modal 2: Add Candidate Students to Class */}
      {showCandidateModal && selectedClass && (
        <div className="modal show d-block" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-lg modal-dialog-centered">
            <div className="modal-content">
              <div className="modal-header">
                <div>
                  <h5 className="modal-title fw-bold">Add Students to Class {selectedClass.classCode}</h5>
                  <div className="text-muted small">
                    Major: <b>{getMajorDisplayName(selectedClass.major)}</b> | Cohort: <b>{selectedClass.cohortCode}</b>
                  </div>
                </div>
                <button type="button" className="btn-close" onClick={() => setShowCandidateModal(false)}></button>
              </div>

              <div className="modal-body">
                <div className="mb-3 d-flex gap-2">
                  <div className="input-group">
                    <span className="input-group-text"><Search size={16} /></span>
                    <input 
                      type="text"
                      className="form-control"
                      placeholder="Search by student ID, name, or email..."
                      value={candidateSearch}
                      onChange={(e) => setCandidateSearch(e.target.value)}
                    />
                  </div>
                </div>

                <div className="d-flex justify-content-between align-items-center mb-2">
                  <span className="small text-muted">
                    Found <b>{filteredCandidates.length}</b> students not yet assigned to a class in Cohort {selectedClass.cohortCode}.
                  </span>
                  {filteredCandidates.length > 0 && (
                    <button 
                      type="button" 
                      className="btn btn-outline-secondary btn-sm"
                      onClick={() => handleSelectAllCandidates(filteredCandidates)}
                    >
                      {selectedCandidateIds.length === filteredCandidates.length ? 'Deselect All' : 'Select All'}
                    </button>
                  )}
                </div>

                <div className="border rounded" style={{ maxHeight: '350px', overflowY: 'auto' }}>
                  {filteredCandidates.length === 0 ? (
                    <div className="text-center py-5 text-muted">
                      No students found in <b>{getMajorDisplayName(selectedClass.major)}</b> without a class in Cohort {selectedClass.cohortCode}.
                    </div>
                  ) : (
                    <table className="table table-hover align-middle mb-0">
                      <thead className="table-light sticky-top">
                        <tr>
                          <th style={{ width: '40px' }}></th>
                          <th>Student ID</th>
                          <th>Full Name</th>
                          <th>Email</th>
                        </tr>
                      </thead>
                      <tbody>
                        {filteredCandidates.map(s => {
                          const isSelected = selectedCandidateIds.includes(s.personId);
                          return (
                            <tr 
                              key={s.personId} 
                              style={{ cursor: 'pointer' }}
                              onClick={() => handleToggleCandidate(s.personId)}
                            >
                              <td>
                                <input 
                                  type="checkbox" 
                                  className="form-check-input"
                                  checked={isSelected}
                                  onChange={() => {}} // handled by row click
                                />
                              </td>
                              <td><span className="badge bg-secondary font-monospace">{s.studentNumber}</span></td>
                              <td className="fw-semibold">{s.fullName}</td>
                              <td className="text-muted">{s.email}</td>
                            </tr>
                          );
                        })}
                      </tbody>
                    </table>
                  )}
                </div>
              </div>

              <div className="modal-footer d-flex justify-content-between">
                <span className="fw-semibold" style={{ color: '#0d9488' }}>
                  Selected: {selectedCandidateIds.length} students
                </span>
                <div className="d-flex gap-2">
                  <button type="button" className="btn btn-secondary" onClick={() => setShowCandidateModal(false)}>
                    Cancel
                  </button>
                  <button 
                    type="button" 
                    className="btn btn-sims-primary"
                    disabled={selectedCandidateIds.length === 0 || submittingCandidate}
                    onClick={handleSubmitAddStudents}
                  >
                    {submittingCandidate ? 'Adding...' : `Add (${selectedCandidateIds.length})`}
                  </button>
                </div>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Modal 3: Transfer Student */}
      {showTransferModal && studentToTransfer && selectedClass && (
        <div className="modal show d-block" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content">
              <div className="modal-header">
                <h5 className="modal-title fw-bold">Transfer Student</h5>
                <button type="button" className="btn-close" onClick={() => setShowTransferModal(false)}></button>
              </div>
              <div className="modal-body">
                <div className="mb-3">
                  <label className="form-label text-muted">Student</label>
                  <div className="fw-bold fs-6">
                    {studentToTransfer.fullName} ({studentToTransfer.studentNumber})
                  </div>
                  <div className="text-muted small">Current Class: {selectedClass.classCode}</div>
                </div>

                <div className="mb-3">
                  <label className="form-label fw-semibold">Select a target class in Cohort {selectedClass.cohortCode} <span className="text-danger">*</span></label>
                  <select 
                    className="form-select"
                    value={targetClassId}
                    onChange={(e) => setTargetClassId(e.target.value)}
                  >
                    <option value="">-- Select a target class --</option>
                    {classes
                      .filter(c => c.classId !== selectedClass.classId && c.major === selectedClass.major)
                      .map(c => (
                        <option key={c.classId} value={c.classId}>
                          {c.classCode} - {getClassDisplayName(c.className)} ({c.studentCount} students)
                        </option>
                      ))}
                  </select>
                  <small className="text-muted">
                    Note: Students can only be transferred to a class in the same major ({getMajorDisplayName(selectedClass.major)}) and cohort {selectedClass.cohortCode}.
                  </small>
                </div>
              </div>
              <div className="modal-footer">
                <button type="button" className="btn btn-secondary" onClick={() => setShowTransferModal(false)}>Cancel</button>
                <button 
                  type="button" 
                  className="btn btn-sims-primary"
                  disabled={!targetClassId || submittingTransfer}
                  onClick={handleSubmitTransfer}
                >
                  {submittingTransfer ? 'Transferring...' : 'Confirm Transfer'}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Modal 4: Assign Course to Class */}
      {showAssignCourseModal && selectedClass && (
        <div className="modal show d-block" style={{ backgroundColor: 'rgba(0,0,0,0.5)' }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content">
              <form onSubmit={handleSubmitAssignCourse}>
                <div className="modal-header">
                  <div>
                    <h5 className="modal-title fw-bold">Assign Course to Class {selectedClass.classCode}</h5>
                    <div className="text-muted small">Major: {getMajorDisplayName(selectedClass.major)}</div>
                  </div>
                  <button type="button" className="btn-close" onClick={() => setShowAssignCourseModal(false)}></button>
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label className="form-label fw-semibold">Course <span className="text-danger">*</span></label>
                    <select 
                      className="form-select"
                      value={assignForm.courseId}
                      onChange={(e) => setAssignForm({ ...assignForm, courseId: e.target.value })}
                      required
                    >
                      <option value="">-- Select a course --</option>
                      {availableCourses.map(c => (
                        <option key={c.courseId} value={c.courseId}>
                          [{c.courseCode}] - {c.courseName}
                        </option>
                      ))}
                    </select>
                    {availableCourses.length === 0 && (
                      <small className="text-danger d-block mt-1">No courses are available for {getMajorDisplayName(selectedClass.major)}.</small>
                    )}
                  </div>

                  <div className="mb-3">
                    <label className="form-label fw-semibold">Semester <span className="text-danger">*</span></label>
                    <select 
                      className="form-select"
                      value={assignForm.semester}
                      onChange={(e) => setAssignForm({ ...assignForm, semester: e.target.value })}
                      required
                    >
                      {availableSemesters.map(sem => (
                        <option key={sem} value={sem}>{sem}</option>
                      ))}
                    </select>
                  </div>

                  <div className="mb-3">
                    <label className="form-label fw-semibold">Assigned Lecturer</label>
                    <select 
                      className="form-select"
                      value={assignForm.lecturerId}
                      onChange={(e) => setAssignForm({ ...assignForm, lecturerId: e.target.value })}
                    >
                      <option value="">-- Select a lecturer (optional) --</option>
                      {availableLecturers.map(l => (
                        <option key={l.personId} value={l.personId}>
                          {l.fullName} ({l.lecturerCode || l.staffNumber || 'Lecturer'}) - {getMajorDisplayName(l.department)}
                        </option>
                      ))}
                    </select>
                    {availableLecturers.length === 0 ? (
                      <small className="text-danger d-block mt-1">No lecturers are available for {getMajorDisplayName(selectedClass.major)}.</small>
                    ) : (
                      <small className="text-muted d-block mt-1">Only lecturers in {getMajorDisplayName(selectedClass.major)} are shown. The selected lecturer can grade this class.</small>
                    )}
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-secondary" onClick={() => setShowAssignCourseModal(false)}>Cancel</button>
                  <button 
                    type="submit" 
                    className="btn btn-sims-primary"
                    disabled={!assignForm.courseId || submittingAssign}
                  >
                    {submittingAssign ? 'Assigning...' : 'Assign Course'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
