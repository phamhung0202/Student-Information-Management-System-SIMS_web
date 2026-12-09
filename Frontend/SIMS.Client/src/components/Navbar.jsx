import React from 'react';
import { useAuth } from '../context/AuthContext';
import { Menu, LogOut, User as UserIcon, Bell } from 'lucide-react';
import { Link } from 'react-router-dom';

const Navbar = ({ onToggleSidebar, pageTitle }) => {
  const { user, logout } = useAuth();

  const getRoleBadgeClass = (role) => {
    switch (role) {
      case 'Admin': return 'badge-role-admin';
      case 'Lecturer': return 'badge-role-lecturer';
      default: return 'badge-role-student';
    }
  };

  const getRoleDisplay = (role) => {
    switch (role) {
      case 'Admin': return 'Administrator';
      case 'Lecturer': return 'Lecturer';
      default: return 'Student';
    }
  };

  return (
    <header className="top-navbar">
      <div className="d-flex align-items-center gap-3">
        <button 
          onClick={onToggleSidebar}
          className="btn btn-sm btn-light border-0 text-secondary p-2 d-flex align-items-center"
          title="Collapse / expand navigation"
        >
          <Menu size={20} />
        </button>
        <h5 className="mb-0 fw-semibold text-dark">{pageTitle || 'Student Information Management System'}</h5>
      </div>

      <div className="d-flex align-items-center gap-3">
        <button className="btn btn-sm btn-light border-0 position-relative p-2 text-secondary" title="Notifications">
          <Bell size={18} />
          <span className="position-absolute top-1 start-100 translate-middle p-1 bg-danger border border-light rounded-circle"></span>
        </button>

        <div className="dropdown">
          <button 
            className="btn btn-light dropdown-toggle d-flex align-items-center gap-2 border px-3 py-1 bg-white"
            type="button" 
            id="profileDropdown" 
            data-bs-toggle="dropdown" 
            aria-expanded="false"
          >
            <div className="bg-primary text-white rounded-circle d-flex align-items-center justify-content-center" style={{ width: 28, height: 28, fontSize: '0.8rem' }}>
              {user?.fullName?.charAt(0) || 'U'}
            </div>
            <div className="text-start d-none d-md-block" style={{ lineHeight: 1.2 }}>
              <div className="fw-semibold small">{user?.fullName || user?.username}</div>
              <span className={`badge ${getRoleBadgeClass(user?.role)}`} style={{ fontSize: '0.65rem' }}>
                {getRoleDisplay(user?.role)}
              </span>
            </div>
          </button>
          <ul className="dropdown-menu dropdown-menu-end shadow border-0 mt-2" aria-labelledby="profileDropdown">
            <li>
              <Link className="dropdown-item d-flex align-items-center gap-2 py-2" to="/profile">
                <UserIcon size={16} /> My profile
              </Link>
            </li>
            <li><hr className="dropdown-divider" /></li>
            <li>
              <button onClick={logout} className="dropdown-item text-danger d-flex align-items-center gap-2 py-2">
                <LogOut size={16} /> Sign out
              </button>
            </li>
          </ul>
        </div>
      </div>
    </header>
  );
};

export default Navbar;
