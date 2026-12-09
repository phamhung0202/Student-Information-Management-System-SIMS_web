import React, { useState, useEffect } from 'react';
import api from '../services/api';
import { useDialog } from '../context/DialogContext';
import { getMajorDisplayName } from '../constants/academic';
import { 
  UserCog, 
  ShieldCheck, 
  GraduationCap, 
  BookOpen, 
  ChevronDown, 
  ChevronUp, 
  Lock, 
  Unlock, 
  Users,
  KeyRound,
  CheckCircle2,
  AlertCircle,
  Eye,
  EyeOff,
  ArrowLeft,
  Search,
  Trash2
} from 'lucide-react';

export const UsersManagement = () => {
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const { alert, confirm } = useDialog();

  // Accordion open/collapse states for 3 groups - all collapsed by default
  const [openGroups, setOpenGroups] = useState({
    Admin: false,
    Lecturer: false,
    Student: false
  });

  // Search terms for Lecturer and Student groups
  const [searchTerms, setSearchTerms] = useState({
    Lecturer: '',
    Student: ''
  });

  useEffect(() => {
    fetchUsers();
  }, []);

  const fetchUsers = async () => {
    try {
      setLoading(true);
      const res = await api.get('/auth/users');
      setUsers(res.data);
    } catch (err) {
      console.error(err);
      await alert(err.response?.data?.message || 'Unable to load user accounts.');
    } finally {
      setLoading(false);
    }
  };

  const toggleGroup = (groupKey) => {
    setOpenGroups((prev) => ({
      ...prev,
      [groupKey]: !prev[groupKey]
    }));
  };

  const handleToggleStatus = async (user) => {
    const actionText = user.isActive ? 'lock' : 'unlock';
    const confirmed = await confirm(
      `Are you sure you want to ${actionText} the account "${user.username}"?`,
      'Confirm Action',
      {
        confirmText: user.isActive ? 'Lock' : 'Unlock',
        variant: user.isActive ? 'danger' : 'primary'
      }
    );

    if (!confirmed) return;

    try {
      await api.patch(`/auth/users/${user.userId}/toggle-status`);
      await fetchUsers();
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while updating the account status.');
    }
  };

  const handleDeleteUser = async (user) => {
    const roleTitle = user.role === 'Student' ? 'student' : (user.role === 'Lecturer' ? 'lecturer' : 'user');
    const confirmed = await confirm(
      `Are you sure you want to delete the ${roleTitle} account "${user.username}" (${user.fullName || 'Not provided'})? This will also delete the associated profile.`,
      'Confirm Account Deletion',
      {
        confirmText: 'Delete Account',
        cancelText: 'Cancel',
        variant: 'danger'
      }
    );

    if (!confirmed) return;

    try {
      await api.delete(`/auth/users/${user.userId}`);
      await fetchUsers();
      await alert('User account deleted successfully!', 'SIMS Notification', 'primary');
    } catch (err) {
      await alert(err.response?.data?.message || 'An error occurred while deleting the user account.');
    }
  };

  // Group accounts
  const adminUsers = users.filter((u) => u.role === 'Admin');
  const lecturerUsers = users.filter((u) => u.role === 'Lecturer');
  const studentUsers = users.filter((u) => u.role === 'Student');

  const groups = [
    {
      key: 'Admin',
      name: 'Administrator',
      icon: <ShieldCheck size={20} className="text-danger" />,
      badgeClass: 'badge-role-admin',
      data: adminUsers,
      description: 'Users with the highest administrative privileges in the system'
    },
    {
      key: 'Lecturer',
      name: 'Lecturer',
      icon: <BookOpen size={20} className="text-primary" />,
      badgeClass: 'badge-role-lecturer',
      data: lecturerUsers,
      description: 'Users who teach courses, manage rosters, and assign grades'
    },
    {
      key: 'Student',
      name: 'Student',
      icon: <GraduationCap size={20} className="text-teal" style={{ color: 'var(--sims-accent)' }} />,
      badgeClass: 'badge-role-student',
      data: studentUsers,
      description: 'Users who view their schedules and academic results'
    }
  ];

  return (
    <div className="users-management-page">
      {/* Header Info */}
      <div className="sims-card p-4 mb-4">
        <div className="d-flex align-items-center justify-content-between flex-wrap gap-3">
          <div>
            <h5 className="fw-bold mb-1 d-flex align-items-center gap-2">
              <UserCog size={24} style={{ color: 'var(--sims-accent)' }} />
              User Account Management
            </h5>
            <p className="text-muted small mb-0">
              Manage sign-in accounts, activation status, and system security by user group
            </p>
          </div>
          <div className="d-flex align-items-center gap-2">
            <span className="badge bg-light text-dark border px-3 py-2 rounded-pill">
              Total Accounts: <strong>{users.length}</strong>
            </span>
          </div>
        </div>
      </div>

      {loading ? (
        <div className="text-center py-5">
          <div className="spinner-border text-teal mb-3" style={{ color: 'var(--sims-accent)' }} role="status"></div>
          <p className="text-muted small">Loading user accounts...</p>
        </div>
      ) : (
        /* Accordion Container */
        <div className="d-flex flex-column gap-3">
          {groups.map((group) => {
            const isOpen = openGroups[group.key];
            return (
              <div 
                key={group.key} 
                className="sims-card overflow-hidden border shadow-sm transition-all"
                style={{ borderColor: isOpen ? 'var(--sims-accent)' : '#e2e8f0' }}
              >
                {/* Accordion Header */}
                <div
                  onClick={() => toggleGroup(group.key)}
                  className={`p-4 d-flex align-items-center justify-content-between cursor-pointer select-none transition-all ${
                    isOpen ? 'bg-light' : 'bg-white'
                  }`}
                  style={{ cursor: 'pointer' }}
                >
                  <div className="d-flex align-items-center gap-3">
                    <div className="p-2 rounded-circle bg-white shadow-xs border">
                      {group.icon}
                    </div>
                    <div>
                      <div className="d-flex align-items-center gap-2">
                        <h6 className="fw-bold mb-0 text-dark fs-6">{group.name}</h6>
                        <span className={`badge ${group.badgeClass} rounded-pill px-2.5`}>
                          {group.data.length} accounts
                        </span>
                      </div>
                      <small className="text-muted d-none d-md-block mt-0.5">
                        {group.description}
                      </small>
                    </div>
                  </div>

                  <div className="d-flex align-items-center gap-3">
                    <span className="text-muted small fw-medium d-none d-sm-inline">
                      {isOpen ? 'Collapse' : 'View Accounts'}
                    </span>
                    <div 
                      className="p-1 rounded-circle bg-white border d-flex align-items-center justify-content-center"
                      style={{ width: 28, height: 28 }}
                    >
                      {isOpen ? <ChevronUp size={16} className="text-teal" /> : <ChevronDown size={16} className="text-muted" />}
                    </div>
                  </div>
                </div>

                {/* Accordion Collapsible Body */}
                {isOpen && (
                  <div className="border-top p-0 bg-white">
                    {/* Search Bar for Lecturer and Student Sections */}
                    {(group.key === 'Lecturer' || group.key === 'Student') && (
                      <div className="p-3 bg-light border-bottom">
                        <div className="row g-2 align-items-center">
                          <div className="col-12 col-md-6 col-lg-5">
                            <div className="input-group input-group-sm">
                              <span className="input-group-text bg-white border-end-0">
                                <Search size={15} className="text-muted" />
                              </span>
                              <input 
                                type="text"
                                className="form-control border-start-0"
                                placeholder={
                                  group.key === 'Lecturer' 
                                    ? "Search by lecturer ID, username, or name..."
                                    : "Search by student ID, username, or name..."
                                }
                                value={searchTerms[group.key]}
                                onChange={(e) => setSearchTerms({ ...searchTerms, [group.key]: e.target.value })}
                              />
                            </div>
                          </div>
                          {searchTerms[group.key] && (
                            <div className="col-auto">
                              <button 
                                className="btn btn-sm btn-link text-muted p-0 text-decoration-none small"
                                onClick={() => setSearchTerms({ ...searchTerms, [group.key]: '' })}
                              >
                                Clear Search
                              </button>
                            </div>
                          )}
                        </div>
                      </div>
                    )}

                    <div className="table-responsive">
                      <table className="sims-table mb-0">
                        <thead className="bg-light">
                          <tr>
                            <th style={{ width: 60 }}>STT</th>
                            {group.key === 'Lecturer' && <th>Lecturer ID</th>}
                            {group.key === 'Student' && <th>Student ID</th>}
                            <th>Username</th>
                            <th>Full Name</th>
                            <th>User Group</th>
                            <th>Status</th>
                            <th className="text-end">Actions</th>
                          </tr>
                        </thead>
                        <tbody>
                          {(() => {
                            const rawList = group.data;
                            const query = (searchTerms[group.key] || '').trim().toLowerCase();
                            const displayList = query 
                              ? rawList.filter(u => 
                                  (u.userCode && u.userCode.toLowerCase().includes(query)) ||
                                  (u.username && u.username.toLowerCase().includes(query)) ||
                                  (u.fullName && u.fullName.toLowerCase().includes(query))
                                )
                              : rawList;

                            if (displayList.length === 0) {
                              const totalCols = (group.key === 'Lecturer' || group.key === 'Student') ? 7 : 6;
                              return (
                                <tr>
                                  <td colSpan={totalCols} className="text-center py-4 text-muted small">
                                    {query ? 'No accounts match your search.' : 'There are no accounts in this group.'}
                                  </td>
                                </tr>
                              );
                            }

                            return displayList.map((u, idx) => (
                              <tr key={u.userId} className="hover-row">
                                <td className="text-muted fw-bold">{idx + 1}</td>
                                {group.key === 'Lecturer' && (
                                  <td>
                                    <strong className="text-primary font-monospace">
                                      {u.userCode || '—'}
                                    </strong>
                                  </td>
                                )}
                                {group.key === 'Student' && (
                                  <td>
                                    <strong className="font-monospace" style={{ color: '#0d9488' }}>
                                      {u.userCode || '—'}
                                    </strong>
                                  </td>
                                )}
                                <td className="fw-bold font-monospace text-dark">
                                  {u.username}
                                </td>
                                <td className="fw-semibold">{u.fullName || '—'}</td>
                                <td>
                                  <span className={`badge ${group.badgeClass}`}>
                                    {group.name}
                                  </span>
                                </td>
                                <td>
                                  <span className={`badge ${
                                    u.isActive 
                                      ? 'bg-success bg-opacity-10 text-success border border-success border-opacity-25' 
                                      : 'bg-danger bg-opacity-10 text-danger border border-danger border-opacity-25'
                                  }`}>
                                    {u.isActive ? 'Active' : 'Locked'}
                                  </span>
                                </td>
                                <td className="text-end">
                                  <div className="d-flex align-items-center justify-content-end gap-1.5">
                                    <button
                                      onClick={() => handleToggleStatus(u)}
                                      className={`btn btn-sm d-inline-flex align-items-center gap-1.5 px-2.5 rounded-pill fw-medium transition-all ${
                                        u.isActive
                                          ? 'btn-outline-danger'
                                          : 'btn-outline-success'
                                      }`}
                                      title={u.isActive ? 'Lock this account' : 'Unlock this account'}
                                    >
                                      {u.isActive ? (
                                        <>
                                          <Lock size={13} /> Lock
                                        </>
                                      ) : (
                                        <>
                                          <Unlock size={13} /> Unlock
                                        </>
                                      )}
                                    </button>

                                    {/* Delete Button for Lecturer and Student */}
                                    {(group.key === 'Lecturer' || group.key === 'Student') && (
                                      <button
                                        onClick={() => handleDeleteUser(u)}
                                        className="btn btn-sm btn-outline-danger d-inline-flex align-items-center gap-1 px-2.5 rounded-pill fw-medium transition-all"
                                        title="Delete this account"
                                      >
                                        <Trash2 size={13} /> Delete
                                      </button>
                                    )}
                                  </div>
                                </td>
                              </tr>
                            ));
                          })()}
                        </tbody>
                      </table>
                    </div>
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
};

export const Profile = () => {
  const [profile, setProfile] = useState(null);
  const [loading, setLoading] = useState(true);
  const [showPasswordSection, setShowPasswordSection] = useState(false);
  const { alert } = useDialog();

  // Change Password Form State
  const [passwordForm, setPasswordForm] = useState({
    currentPassword: '',
    newPassword: '',
    confirmNewPassword: ''
  });
  const [showCurrentPassword, setShowCurrentPassword] = useState(false);
  const [showNewPassword, setShowNewPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [passwordError, setPasswordError] = useState('');
  const [submittingPassword, setSubmittingPassword] = useState(false);

  useEffect(() => {
    const fetchProfile = async () => {
      try {
        setLoading(true);
        const res = await api.get('/auth/me');
        setProfile(res.data);
      } catch (err) {
        console.error(err);
      } finally {
        setLoading(false);
      }
    };
    fetchProfile();
  }, []);

  const getRoleDisplayName = (role) => {
    switch (role) {
      case 'Admin':
        return 'System Administrator';
      case 'Lecturer':
        return 'Lecturer';
      case 'Student':
        return 'Student';
      default:
        return role;
    }
  };

  const getRoleBadgeClass = (role) => {
    switch (role) {
      case 'Admin':
        return 'badge-role-admin';
      case 'Lecturer':
        return 'badge-role-lecturer';
      case 'Student':
        return 'badge-role-student';
      default:
        return 'bg-secondary';
    }
  };

  const handleChangePasswordSubmit = async (e) => {
    e.preventDefault();
    setPasswordError('');

    const { currentPassword, newPassword, confirmNewPassword } = passwordForm;

    if (!currentPassword) {
      setPasswordError('Please enter your current password.');
      return;
    }

    if (!newPassword) {
      setPasswordError('Please enter a new password.');
      return;
    }

    if (newPassword.length < 8) {
      setPasswordError('The new password must be at least 8 characters long.');
      return;
    }

    if (!/[A-Z]/.test(newPassword)) {
      setPasswordError('The new password must contain at least one uppercase letter (A-Z).');
      return;
    }

    if (!/[0-9]/.test(newPassword)) {
      setPasswordError('The new password must contain at least one digit (0-9).');
      return;
    }

    if (!/[^a-zA-Z0-9]/.test(newPassword)) {
      setPasswordError('The new password must contain at least one special character (!@#$%^&*...).');
      return;
    }

    // Unaccented characters check
    if (!/^[a-zA-Z0-9!@#$%^&*()_+\-=\[\]{};':",.<>/?\\|`~]+$/.test(newPassword)) {
      setPasswordError('The new password may contain only unaccented letters, digits, and special characters.');
      return;
    }

    if (newPassword !== confirmNewPassword) {
      setPasswordError('The confirmation password does not match.');
      return;
    }

    setSubmittingPassword(true);
    try {
      await api.post('/auth/change-password', {
        currentPassword,
        newPassword,
        confirmNewPassword
      });

      setPasswordForm({
        currentPassword: '',
        newPassword: '',
        confirmNewPassword: ''
      });
      setShowPasswordSection(false);
      await alert('Password changed successfully! Remember your new password.', 'SIMS Notification', 'primary');
    } catch (err) {
      setPasswordError(err.response?.data?.message || 'An error occurred while changing the password.');
    } finally {
      setSubmittingPassword(false);
    }
  };

  return (
    <div className="profile-page py-3">
      <div className="row justify-content-center">
        <div className="col-12 col-md-9 col-lg-8" style={{ maxWidth: '720px' }}>
          <div 
            className="card border-0 shadow-sm bg-white overflow-hidden" 
            style={{ 
              borderRadius: '20px',
              border: '1px solid #f1f5f9'
            }}
          >
            {loading ? (
              <div className="py-5 text-center">
                <div className="spinner-border text-teal mb-3" style={{ color: 'var(--sims-accent)' }} role="status"></div>
                <p className="text-muted small mb-0">Loading profile...</p>
              </div>
            ) : !showPasswordSection ? (
              /* VIEW 1: Spacious Account Information */
              <div className="p-4 p-sm-5">
                {/* Header & Avatar */}
                <div className="text-center mb-4 pb-2">
                  <div
                    className="bg-primary text-white rounded-circle d-flex align-items-center justify-content-center mx-auto mb-3 shadow-sm"
                    style={{ 
                      width: 84, 
                      height: 84, 
                      fontSize: '2rem', 
                      fontWeight: 700,
                      background: 'linear-gradient(135deg, #0d9488 0%, #0f766e 100%)',
                      boxShadow: '0 8px 20px -4px rgba(13, 148, 136, 0.4)'
                    }}
                  >
                    {profile?.fullName?.charAt(0) || 'U'}
                  </div>
                  <h4 className="fw-bold text-dark mb-1" style={{ letterSpacing: '-0.3px' }}>{profile?.fullName}</h4>
                  <p className="text-muted small mb-0">{profile?.email || 'Email not provided'}</p>
                </div>

                {/* Account Details List with Clean White Card Layout and Strict Flush Right Alignment */}
                <div className="d-flex flex-column gap-3.5 my-4">
                  {/* 1. System Username */}
                  <div className="d-flex align-items-center justify-content-between py-2">
                    <span className="text-secondary fw-semibold" style={{ fontSize: '0.975rem' }}>
                      Username
                    </span>
                    <strong className="text-dark font-monospace text-end" style={{ fontSize: '1.05rem', letterSpacing: '0.3px' }}>
                      {profile?.username}
                    </strong>
                  </div>

                  {/* 2. Account Role */}
                  <div className="d-flex align-items-center justify-content-between py-2">
                    <span className="text-secondary fw-semibold" style={{ fontSize: '0.975rem' }}>
                      Account Role
                    </span>
                    <strong className="text-dark fw-bold text-end" style={{ fontSize: '1rem' }}>
                      {getRoleDisplayName(profile?.role)}
                    </strong>
                  </div>

                  {/* Role-specific database data */}
                  {/* Student */}
                  {profile?.role === 'Student' && (
                    <>
                      {profile?.studentNumber && (
                        <div className="d-flex align-items-center justify-content-between py-2">
                          <span className="text-secondary fw-semibold" style={{ fontSize: '0.975rem' }}>
                            Student ID
                          </span>
                          <strong className="font-monospace text-end" style={{ fontSize: '1.05rem', color: '#0d9488', letterSpacing: '0.5px' }}>
                            {profile.studentNumber}
                          </strong>
                        </div>
                      )}
                      {profile?.academicProgram && (
                        <div className="d-flex align-items-center justify-content-between py-2">
                          <span className="text-secondary fw-semibold" style={{ fontSize: '0.975rem' }}>
                            Academic Program / Major
                          </span>
                          <strong className="text-dark fw-bold text-end" style={{ fontSize: '1rem' }}>
                            {getMajorDisplayName(profile.academicProgram)}
                          </strong>
                        </div>
                      )}
                    </>
                  )}

                  {/* Lecturer */}
                  {profile?.role === 'Lecturer' && (
                    <>
                      {profile?.staffNumber && (
                        <div className="d-flex align-items-center justify-content-between py-2">
                          <span className="text-secondary fw-semibold" style={{ fontSize: '0.975rem' }}>
                            Lecturer ID
                          </span>
                          <strong className="text-primary font-monospace text-end" style={{ fontSize: '1.05rem', letterSpacing: '0.5px' }}>
                            {profile.staffNumber}
                          </strong>
                        </div>
                      )}
                      {profile?.department && (
                        <div className="d-flex align-items-center justify-content-between py-2">
                          <span className="text-secondary fw-semibold" style={{ fontSize: '0.975rem' }}>
                            Department / Major
                          </span>
                          <strong className="text-dark fw-bold text-end" style={{ fontSize: '1rem' }}>
                            {getMajorDisplayName(profile.department)}
                          </strong>
                        </div>
                      )}
                    </>
                  )}

                  {/* Admin */}
                  {profile?.role === 'Admin' && (
                    <>
                      {profile?.adminStaffNumber && (
                        <div className="d-flex align-items-center justify-content-between py-2">
                          <span className="text-secondary fw-semibold" style={{ fontSize: '0.975rem' }}>
                            Staff ID
                          </span>
                          <strong className="text-danger font-monospace text-end" style={{ fontSize: '1.05rem', letterSpacing: '0.5px' }}>
                            {profile.adminStaffNumber}
                          </strong>
                        </div>
                      )}
                    </>
                  )}
                </div>

                {/* Change Password Trigger Button */}
                <div className="d-flex justify-content-end pt-4">
                  <button 
                    type="button" 
                    className="btn btn-outline-teal d-inline-flex align-items-center gap-2 px-4 py-2.5 fw-semibold rounded-3 shadow-sm"
                    style={{ color: '#0d9488', borderColor: '#99f6e4', backgroundColor: 'transparent' }}
                    onClick={() => {
                      setPasswordError('');
                      setShowPasswordSection(true);
                    }}
                  >
                    <KeyRound size={17} />
                    Change Password
                  </button>
                </div>
              </div>
            ) : (
              /* VIEW 2: Clean, Dedicated Change Password View */
              <div className="p-4 p-sm-5">
                {/* Back button & Header */}
                <div className="d-flex align-items-center justify-content-between mb-4 pb-2 border-bottom" style={{ borderColor: '#f1f5f9' }}>
                  <div className="d-flex align-items-center gap-3">
                    <div 
                      className="p-2.5 rounded-3 d-flex align-items-center justify-content-center text-primary"
                      style={{ backgroundColor: 'rgba(13, 148, 136, 0.1)', color: '#0d9488' }}
                    >
                      <KeyRound size={22} style={{ color: '#0d9488' }} />
                    </div>
                    <div>
                      <h5 className="fw-bold text-dark mb-0">Change Password</h5>
                      <small className="text-muted">Update your password to keep your account secure</small>
                    </div>
                  </div>
                  <button 
                    type="button" 
                    className="btn btn-sm btn-light d-flex align-items-center gap-1.5 text-secondary px-3 py-1.5 rounded-pill"
                    onClick={() => {
                      setShowPasswordSection(false);
                      setPasswordError('');
                    }}
                  >
                    <ArrowLeft size={15} />
                    <span className="small fw-semibold">Back</span>
                  </button>
                </div>

                {passwordError && (
                  <div className="alert alert-danger d-flex align-items-center gap-2 py-2.5 px-3 small rounded-3 mb-4 shadow-sm">
                    <AlertCircle size={18} className="flex-shrink-0" />
                    <div>{passwordError}</div>
                  </div>
                )}

                <form onSubmit={handleChangePasswordSubmit} className="d-flex flex-column gap-3">
                  {/* Current Password */}
                  <div>
                    <label className="form-label fw-semibold small text-dark mb-1.5">
                      Current Password <span className="text-danger">*</span>
                    </label>
                    <div className="position-relative">
                      <input 
                        type={showCurrentPassword ? 'text' : 'password'}
                        className="form-control pe-5 py-2.5 focus:ring-teal-500 form-control-teal"
                        placeholder="Enter your current password..."
                        value={passwordForm.currentPassword}
                        onChange={(e) => setPasswordForm({ ...passwordForm, currentPassword: e.target.value })}
                        required
                        style={{ borderRadius: '10px' }}
                      />
                      <button 
                        type="button" 
                        className="btn btn-link position-absolute end-0 top-50 translate-middle-y text-muted text-decoration-none px-3"
                        onClick={() => setShowCurrentPassword(!showCurrentPassword)}
                        tabIndex={-1}
                      >
                        {showCurrentPassword ? <EyeOff size={18} /> : <Eye size={18} />}
                      </button>
                    </div>
                  </div>

                  {/* New Password */}
                  <div>
                    <label className="form-label fw-semibold small text-dark mb-1.5">
                      New Password <span className="text-danger">*</span>
                    </label>
                    <div className="position-relative">
                      <input 
                        type={showNewPassword ? 'text' : 'password'}
                        className="form-control pe-5 py-2.5 focus:ring-teal-500 form-control-teal"
                        placeholder="Enter your new password..."
                        value={passwordForm.newPassword}
                        onChange={(e) => setPasswordForm({ ...passwordForm, newPassword: e.target.value })}
                        required
                        style={{ borderRadius: '10px' }}
                      />
                      <button 
                        type="button" 
                        className="btn btn-link position-absolute end-0 top-50 translate-middle-y text-muted text-decoration-none px-3"
                        onClick={() => setShowNewPassword(!showNewPassword)}
                        tabIndex={-1}
                      >
                        {showNewPassword ? <EyeOff size={18} /> : <Eye size={18} />}
                      </button>
                    </div>
                    <small className="text-muted d-block mt-1.5" style={{ fontSize: '0.8rem' }}>
                      * At least 8 characters, including one uppercase letter, one digit, and one special character. Accented characters are not allowed.
                    </small>
                  </div>

                  {/* Confirm New Password */}
                  <div className="mb-2">
                    <label className="form-label fw-semibold small text-dark mb-1.5">
                      Confirm New Password <span className="text-danger">*</span>
                    </label>
                    <div className="position-relative">
                      <input 
                        type={showConfirmPassword ? 'text' : 'password'}
                        className="form-control pe-5 py-2.5 focus:ring-teal-500 form-control-teal"
                        placeholder="Re-enter your new password..."
                        value={passwordForm.confirmNewPassword}
                        onChange={(e) => setPasswordForm({ ...passwordForm, confirmNewPassword: e.target.value })}
                        required
                        style={{ borderRadius: '10px' }}
                      />
                      <button 
                        type="button" 
                        className="btn btn-link position-absolute end-0 top-50 translate-middle-y text-muted text-decoration-none px-3"
                        onClick={() => setShowConfirmPassword(!showConfirmPassword)}
                        tabIndex={-1}
                      >
                        {showConfirmPassword ? <EyeOff size={18} /> : <Eye size={18} />}
                      </button>
                    </div>
                  </div>

                  {/* Action buttons */}
                  <div className="d-flex justify-content-end gap-2.5 pt-3 border-top" style={{ borderColor: '#f1f5f9' }}>
                    <button 
                      type="button" 
                      className="btn btn-light px-4 py-2 fw-semibold rounded-3"
                      onClick={() => {
                        setShowPasswordSection(false);
                        setPasswordError('');
                      }}
                    >
                      Cancel
                    </button>
                    <button 
                      type="submit" 
                      className="btn btn-teal btn-sims-primary d-inline-flex align-items-center gap-2 px-4 py-2 fw-semibold rounded-3 shadow-sm"
                      style={{ backgroundColor: '#0d9488', borderColor: '#0d9488' }}
                      disabled={submittingPassword}
                    >
                      <CheckCircle2 size={16} />
                      {submittingPassword ? 'Updating...' : 'Update Password'}
                    </button>
                  </div>
                </form>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};